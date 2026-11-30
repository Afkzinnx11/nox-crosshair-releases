using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace NOXCrosshairPro
{
    internal sealed class ToastForm : Form
    {
        private readonly AppConfig _config;
        private readonly Timer _animTimer;
        private string _title = "";
        private string _subtitle = "";
        private Color _accent = DarkPalette.Accent;
        private int _holdTicks = 0;
        private int _alpha = 255;
        private Bitmap _cachedBitmap;

        public ToastForm(AppConfig config)
        {
            _config = config;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(340, 52);

            _animTimer = new Timer();
            _animTimer.Interval = 30;
            _animTimer.Tick += OnAnimTick;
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

        public void ShowToast(string title, string subtitle, Color accentColor)
        {
            if (!_config.ShowToastHud || IsDisposed) return;

            _title = title ?? "";
            _subtitle = subtitle ?? "";
            _accent = accentColor;
            _holdTicks = 45; // ~1.35s visivel
            _alpha = 255;

            if (!IsHandleCreated)
            {
                CreateHandle();
            }

            ApplyDisplayAffinity();
            RebuildBitmap();

            if (!Visible) Show();
            UpdateLayered((byte)_alpha);

            _animTimer.Stop();
            _animTimer.Start();
        }

        private void RebuildBitmap()
        {
            if (_cachedBitmap != null)
            {
                _cachedBitmap.Dispose();
                _cachedBitmap = null;
            }

            int w = 320;
            int h = string.IsNullOrEmpty(_subtitle) ? 40 : 52;

            using (Bitmap meas = new Bitmap(1, 1))
            using (Graphics mg = Graphics.FromImage(meas))
            using (Font tf = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (Font sf = new Font("Segoe UI", 8.25f, FontStyle.Regular))
            {
                int w1 = (int)Math.Ceiling(mg.MeasureString(_title, tf).Width) + 52;
                int w2 = string.IsNullOrEmpty(_subtitle) ? 0 : (int)Math.Ceiling(mg.MeasureString(_subtitle, sf).Width) + 52;
                w = Math.Max(220, Math.Min(420, Math.Max(w1, w2)));
            }

            ClientSize = new Size(w, h);
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Rectangle rect = new Rectangle(1, 1, w - 3, h - 3);
                using (GraphicsPath path = DarkPalette.RoundedRect(rect, 8))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(234, 15, 20, 27)))
                using (Pen border = new Pen(Color.FromArgb(180, DarkPalette.BorderHover), 1f))
                {
                    g.FillPath(bg, path);
                    g.DrawPath(border, path);
                }

                // Indicador colorido lateral
                using (SolidBrush bar = new SolidBrush(_accent))
                {
                    g.FillRectangle(bar, 10, 10, 4, h - 20);
                }

                using (Font tf = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                using (SolidBrush tb = new SolidBrush(DarkPalette.TextPrimary))
                {
                    int textY = string.IsNullOrEmpty(_subtitle) ? 10 : 7;
                    g.DrawString(_title, tf, tb, new PointF(22, textY));
                }

                if (!string.IsNullOrEmpty(_subtitle))
                {
                    using (Font sf = new Font("Segoe UI", 8.25f, FontStyle.Regular))
                    using (SolidBrush sb = new SolidBrush(DarkPalette.TextMuted))
                    {
                        g.DrawString(_subtitle, sf, sb, new PointF(22, 27));
                    }
                }
            }

            _cachedBitmap = bmp;
        }

        private Point ComputeToastPosition(int w)
        {
            Screen[] screens = Screen.AllScreens;
            int idx = _config.MonitorIndex;
            if (screens == null || screens.Length == 0)
            {
                return new Point(40, 40);
            }
            if (idx < 0 || idx >= screens.Length) idx = 0;
            Rectangle b = screens[idx].Bounds;
            return new Point(b.Left + (b.Width - w) / 2, b.Top + 28);
        }

        private void UpdateLayered(byte globalAlpha)
        {
            if (_cachedBitmap == null || !IsHandleCreated || IsDisposed) return;

            Point pos = ComputeToastPosition(_cachedBitmap.Width);
            if (Location != pos) Location = pos;

            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            IntPtr memDc = NativeMethods.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;

            try
            {
                hBitmap = _cachedBitmap.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

                NativeMethods.SIZE size = new NativeMethods.SIZE(_cachedBitmap.Width, _cachedBitmap.Height);
                NativeMethods.POINT pointSource = new NativeMethods.POINT(0, 0);
                NativeMethods.POINT topPos = new NativeMethods.POINT(pos.X, pos.Y);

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

            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                pos.X, pos.Y,
                _cachedBitmap.Width, _cachedBitmap.Height,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW
            );
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            if (_holdTicks > 0)
            {
                _holdTicks--;
                return;
            }

            _alpha -= 24;
            if (_alpha <= 0)
            {
                _alpha = 0;
                _animTimer.Stop();
                if (Visible) Hide();
                return;
            }

            UpdateLayered((byte)_alpha);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_animTimer != null)
                {
                    _animTimer.Stop();
                    _animTimer.Dispose();
                }
                if (_cachedBitmap != null)
                {
                    _cachedBitmap.Dispose();
                    _cachedBitmap = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
