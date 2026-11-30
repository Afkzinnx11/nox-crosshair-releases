using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NOXCrosshairPro
{
    internal sealed class OverlayForm : Form
    {
        private const int HOTKEY_TOGGLE = 101;
        private const int HOTKEY_NEXT_PROFILE = 102;
        private const int HOTKEY_CYCLE_COLOR = 103;
        private const int HOTKEY_OPEN_EDITOR = 104;
        private const int HOTKEY_LEFT = 105;
        private const int HOTKEY_RIGHT = 106;
        private const int HOTKEY_UP = 107;
        private const int HOTKEY_DOWN = 108;

        private readonly AppConfig _config;
        private readonly Timer _topMostTimer;
        private readonly Timer _reactiveTimer;
        private readonly uint _ownProcessId;

        private Rectangle _lastScreenBounds;
        private bool _prevRButtonDown = false;
        private bool _adsToggledHidden = false;
        private float _fireExpandCurrent = 0f;
        private int _fireHoldTicks = 0;

        private bool _lastEffectiveHidden = false;
        private bool _lastAdsMicroDot = false;
        private int _lastExtraGap = 0;
        private bool _forceRepaint = true;
        private List<string> _failedHotkeys = new List<string>();

        public event EventHandler ToggleRequested;
        public event EventHandler NextProfileRequested;
        public event EventHandler CycleColorRequested;
        public event EventHandler OpenEditorRequested;
        public event Action<int, int> NudgeRequested;
        public event EventHandler HotkeysReloaded;

        public OverlayForm(AppConfig config)
        {
            _config = config;
            _ownProcessId = (uint)Process.GetCurrentProcess().Id;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(CrosshairRenderer.OverlayCanvasSize, CrosshairRenderer.OverlayCanvasSize);

            _topMostTimer = new Timer();
            _topMostTimer.Interval = 1000;
            _topMostTimer.Tick += OnTopMostTimerTick;

            _reactiveTimer = new Timer();
            _reactiveTimer.Interval = 16;
            _reactiveTimer.Tick += OnReactiveTimerTick;

            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        }

        public List<string> FailedHotkeys
        {
            get { return _failedHotkeys; }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                            | NativeMethods.WS_EX_TRANSPARENT
                            | NativeMethods.WS_EX_TOPMOST
                            | NativeMethods.WS_EX_TOOLWINDOW
                            | NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ReloadHotkeys();
            ApplyDisplayAffinity();
            RefreshOverlay(true);
            _topMostTimer.Start();
            UpdateReactiveTimerState();
        }

        public List<string> ReloadHotkeys()
        {
            List<string> failed = new List<string>();
            if (!IsHandleCreated)
            {
                _failedHotkeys = failed;
                return failed;
            }

            UnregisterAllHotkeys();

            if (_config.HotkeyToggle != Keys.None &&
                !TryRegisterHotkey(HOTKEY_TOGGLE, NativeMethods.MOD_NOREPEAT, (uint)_config.HotkeyToggle))
            {
                failed.Add("Mostrar/Ocultar (" + _config.HotkeyToggle.ToString() + ")");
            }
            if (_config.HotkeyNextProfile != Keys.None &&
                !TryRegisterHotkey(HOTKEY_NEXT_PROFILE, NativeMethods.MOD_NOREPEAT, (uint)_config.HotkeyNextProfile))
            {
                failed.Add("Trocar Perfil (" + _config.HotkeyNextProfile.ToString() + ")");
            }
            if (_config.HotkeyCycleColor != Keys.None &&
                !TryRegisterHotkey(HOTKEY_CYCLE_COLOR, NativeMethods.MOD_NOREPEAT, (uint)_config.HotkeyCycleColor))
            {
                failed.Add("Alternar Cor (" + _config.HotkeyCycleColor.ToString() + ")");
            }
            if (_config.HotkeyOpenEditor != Keys.None &&
                !TryRegisterHotkey(HOTKEY_OPEN_EDITOR, NativeMethods.MOD_NOREPEAT, (uint)_config.HotkeyOpenEditor))
            {
                failed.Add("Abrir Painel (" + _config.HotkeyOpenEditor.ToString() + ")");
            }

            uint ctrlAlt = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT;
            TryRegisterHotkey(HOTKEY_LEFT, ctrlAlt, (uint)Keys.Left);
            TryRegisterHotkey(HOTKEY_RIGHT, ctrlAlt, (uint)Keys.Right);
            TryRegisterHotkey(HOTKEY_UP, ctrlAlt, (uint)Keys.Up);
            TryRegisterHotkey(HOTKEY_DOWN, ctrlAlt, (uint)Keys.Down);

            _failedHotkeys = failed;
            if (HotkeysReloaded != null) HotkeysReloaded(this, EventArgs.Empty);
            return failed;
        }

        private bool TryRegisterHotkey(int id, uint modifiers, uint vk)
        {
            try
            {
                return NativeMethods.RegisterHotKey(Handle, id, modifiers, vk);
            }
            catch
            {
                return false;
            }
        }

        private void UnregisterAllHotkeys()
        {
            if (!IsHandleCreated) return;
            for (int id = HOTKEY_TOGGLE; id <= HOTKEY_DOWN; id++)
            {
                try { NativeMethods.UnregisterHotKey(Handle, id); } catch { }
            }
        }

        public void ApplyDisplayAffinity()
        {
            if (!IsHandleCreated) return;
            try
            {
                uint aff = _config.ExcludeFromCapture ? NativeMethods.WDA_EXCLUDEFROMCAPTURE : NativeMethods.WDA_NONE;
                NativeMethods.SetWindowDisplayAffinity(Handle, aff);
            }
            catch
            {
            }
        }

        public void ResetReactiveState()
        {
            _adsToggledHidden = false;
            _prevRButtonDown = false;
            _fireExpandCurrent = 0f;
            _fireHoldTicks = 0;
            UpdateReactiveTimerState();
            RefreshOverlay(true);
        }

        public void UpdateReactiveTimerState()
        {
            CrosshairProfile p = _config.ActiveProfile;
            bool needsPolling = _config.Visible && (p.AdsMode != 0 || p.FireExpand);
            if (needsPolling && !_reactiveTimer.Enabled)
            {
                _reactiveTimer.Start();
            }
            else if (!needsPolling && _reactiveTimer.Enabled)
            {
                _reactiveTimer.Stop();
                _adsToggledHidden = false;
                _fireExpandCurrent = 0f;
            }
        }

        public void RefreshOverlay(bool forceBitmap)
        {
            if (!IsHandleCreated || IsDisposed) return;

            UpdateReactiveTimerState();

            if (!_config.Visible)
            {
                if (Visible) Hide();
                return;
            }

            CrosshairProfile p = _config.ActiveProfile;
            bool hiddenByAds = _lastEffectiveHidden && p.AdsMode != 0;
            if (hiddenByAds)
            {
                if (Visible) Hide();
                return;
            }

            if (!Visible) Show();

            Point pos = ComputeCenterPosition();
            if (Location != pos) Location = pos;

            if (forceBitmap || _forceRepaint)
            {
                _forceRepaint = false;
                byte alpha = (byte)Math.Round(255.0 * CrosshairProfile.Clamp(p.Opacity, 15, 100) / 100.0);
                using (Bitmap bmp = CrosshairRenderer.RenderOverlayBitmap(p, _lastExtraGap, _lastAdsMicroDot))
                {
                    ApplyLayeredBitmap(bmp, pos, alpha);
                }
            }

            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                pos.X, pos.Y,
                CrosshairRenderer.OverlayCanvasSize, CrosshairRenderer.OverlayCanvasSize,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW
            );
        }

        private Point ComputeCenterPosition()
        {
            Screen[] screens = Screen.AllScreens;
            int idx = _config.MonitorIndex;
            if (screens == null || screens.Length == 0)
            {
                return new Point(0, 0);
            }
            if (idx < 0 || idx >= screens.Length) idx = 0;
            Rectangle bounds = screens[idx].Bounds;
            _lastScreenBounds = bounds;
            CrosshairProfile p = _config.ActiveProfile;
            int half = CrosshairRenderer.OverlayCanvasSize / 2;
            int x = bounds.Left + (bounds.Width / 2) - half + p.OffsetX;
            int y = bounds.Top + (bounds.Height / 2) - half + p.OffsetY;
            return new Point(x, y);
        }

        private void ApplyLayeredBitmap(Bitmap bitmap, Point screenPos, byte globalAlpha)
        {
            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            IntPtr memDc = NativeMethods.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;

            try
            {
                hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

                NativeMethods.SIZE size = new NativeMethods.SIZE(bitmap.Width, bitmap.Height);
                NativeMethods.POINT pointSource = new NativeMethods.POINT(0, 0);
                NativeMethods.POINT topPos = new NativeMethods.POINT(screenPos.X, screenPos.Y);

                NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                blend.BlendOp = NativeMethods.AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = globalAlpha;
                blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                NativeMethods.UpdateLayeredWindow(
                    Handle,
                    screenDc,
                    ref topPos,
                    ref size,
                    memDc,
                    ref pointSource,
                    0,
                    ref blend,
                    NativeMethods.ULW_ALPHA
                );
            }
            finally
            {
                if (oldBitmap != IntPtr.Zero) NativeMethods.SelectObject(memDc, oldBitmap);
                if (hBitmap != IntPtr.Zero) NativeMethods.DeleteObject(hBitmap);
                NativeMethods.DeleteDC(memDc);
                NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private bool IsOwnProcessForeground()
        {
            try
            {
                IntPtr fg = NativeMethods.GetForegroundWindow();
                if (fg == IntPtr.Zero) return false;
                uint pid;
                NativeMethods.GetWindowThreadProcessId(fg, out pid);
                return pid == _ownProcessId;
            }
            catch
            {
                return false;
            }
        }

        private void OnReactiveTimerTick(object sender, EventArgs e)
        {
            if (!_config.Visible) return;

            CrosshairProfile p = _config.ActiveProfile;
            bool suppressOwnUi = IsOwnProcessForeground();

            bool rDown = !suppressOwnUi && ((NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON) & 0x8000) != 0);
            bool lDown = !suppressOwnUi && ((NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0);

            bool effectiveHidden = false;
            bool adsMicroDot = false;

            if (p.AdsMode == 1)
            {
                effectiveHidden = rDown;
            }
            else if (p.AdsMode == 2)
            {
                if (rDown && !_prevRButtonDown)
                {
                    _adsToggledHidden = !_adsToggledHidden;
                }
                effectiveHidden = _adsToggledHidden;
            }
            else if (p.AdsMode == 3)
            {
                adsMicroDot = rDown;
            }
            _prevRButtonDown = rDown;

            if (p.FireExpand)
            {
                if (lDown)
                {
                    float stepUp = Math.Max(1.5f, p.FireExpandPx * 0.55f);
                    _fireExpandCurrent = Math.Min(p.FireExpandPx, _fireExpandCurrent + stepUp);
                    _fireHoldTicks = 3;
                }
                else if (_fireHoldTicks > 0)
                {
                    _fireHoldTicks--;
                }
                else if (_fireExpandCurrent > 0f)
                {
                    _fireExpandCurrent = Math.Max(0f, _fireExpandCurrent - 0.85f);
                }
            }
            else
            {
                _fireExpandCurrent = 0f;
            }

            int targetGap = (int)Math.Round(_fireExpandCurrent);

            if (effectiveHidden != _lastEffectiveHidden ||
                adsMicroDot != _lastAdsMicroDot ||
                targetGap != _lastExtraGap)
            {
                bool needsBmp = (adsMicroDot != _lastAdsMicroDot) || (targetGap != _lastExtraGap) || (!effectiveHidden && _lastEffectiveHidden);
                _lastEffectiveHidden = effectiveHidden;
                _lastAdsMicroDot = adsMicroDot;
                _lastExtraGap = targetGap;
                RefreshOverlay(needsBmp);
            }
        }

        private void OnTopMostTimerTick(object sender, EventArgs e)
        {
            if (!_config.Visible || !IsHandleCreated) return;
            Screen[] screens = Screen.AllScreens;
            int idx = _config.MonitorIndex;
            if (idx < 0 || idx >= screens.Length) idx = 0;
            Rectangle currentBounds = screens[idx].Bounds;
            if (currentBounds != _lastScreenBounds)
            {
                RefreshOverlay(false);
            }
            else if (Visible)
            {
                NativeMethods.SetWindowPos(
                    Handle,
                    NativeMethods.HWND_TOPMOST,
                    0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE
                );
            }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (IsHandleCreated && !IsDisposed)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    RefreshOverlay(false);
                });
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_TOGGLE && ToggleRequested != null) ToggleRequested(this, EventArgs.Empty);
                else if (id == HOTKEY_NEXT_PROFILE && NextProfileRequested != null) NextProfileRequested(this, EventArgs.Empty);
                else if (id == HOTKEY_CYCLE_COLOR && CycleColorRequested != null) CycleColorRequested(this, EventArgs.Empty);
                else if (id == HOTKEY_OPEN_EDITOR && OpenEditorRequested != null) OpenEditorRequested(this, EventArgs.Empty);
                else if (id == HOTKEY_LEFT && NudgeRequested != null) NudgeRequested(-1, 0);
                else if (id == HOTKEY_RIGHT && NudgeRequested != null) NudgeRequested(1, 0);
                else if (id == HOTKEY_UP && NudgeRequested != null) NudgeRequested(0, -1);
                else if (id == HOTKEY_DOWN && NudgeRequested != null) NudgeRequested(0, 1);
            }
            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
                if (_reactiveTimer != null) { _reactiveTimer.Stop(); _reactiveTimer.Dispose(); }
                if (_topMostTimer != null) { _topMostTimer.Stop(); _topMostTimer.Dispose(); }
                UnregisterAllHotkeys();
            }
            base.Dispose(disposing);
        }
    }
}
