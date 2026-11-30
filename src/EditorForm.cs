using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace NOXCrosshairPro
{
    internal sealed class EditorForm : Form
    {
        private readonly AppConfig _config;
        private readonly OverlayForm _overlay;
        private readonly ToastForm _toast;
        private readonly NotifyIcon _trayIcon;
        private readonly Timer _saveDebounceTimer;
        private readonly EditorWallpaper _wallpaper = new EditorWallpaper();
        private readonly Timer _updateTimer = new Timer();
        private Label _lblUpdateStatus;
        private DarkButton _btnUpdateCheck;
        private DarkButton _btnUpdateFeed;
        private bool _updateBusy;

        public bool InstallUpdateOnExit
        {
            get
            {
                if (!_forceExit || _updateBusy) return false;
                try { return !string.IsNullOrWhiteSpace(ReleaseUpdater.ReadFeed()); }
                catch (Exception) { return false; }
            }
        }

        private Icon _currentTrayIcon;
        private ToolStripMenuItem _miTrayProfiles;
        private bool _forceExit = false;
        private bool _isLoadingUi = false;
        private bool _pendingSave = false;

        private int _previewBgMode = 0; // 0=Noite, 1=Ceu, 2=Floresta, 3=Grade
        private bool _previewZoom3x = false;
        private bool _previewFiring = false;
        private bool _previewAds = false;
        private int _activeTab = 0;

        // Top bar
        private DarkComboBox _cmbProfiles;
        private DarkButton _btnStatusBadge;

        // Left column
        private PictureBox _pbPreview;
        private DarkToggle _tgZoom3x;
        private DarkButton[] _bgButtons;
        private DarkColorSwatch[] _swatchPanels;
        private DarkTextBox _txtHexColor;
        private Label _lblCoordsSummary;

        // Right tabs
        private DarkButton[] _tabButtons;
        private DarkCardPanel[] _tabPanels;

        // Tab 0: Mira & Visual
        private DarkComboBox _cmbPresets;
        private DarkSlider _slArmLength;
        private DarkSlider _slThickness;
        private DarkSlider _slGap;
        private DarkSlider _slOpacity;
        private DarkSlider _slRotation;
        private DarkToggle _tgSmoothAA;
        private DarkToggle _tgGlow;

        private DarkToggle _tgCenterDot;
        private DarkSlider _slDotSize;
        private DarkToggle _tgCustomDotColor;
        private DarkColorSwatch _swDotColor;
        private Label _lblDotHex;
        private DarkButton _btnPickDotColor;

        private DarkToggle _tgOutline;
        private DarkColorSwatch _swOutlineColor;
        private Label _lblOutlineHex;
        private DarkButton _btnOutlineBlack;
        private DarkButton _btnOutlineWhite;
        private DarkButton _btnPickOutlineColor;
        private DarkSlider _slOutlineThick;
        private DarkSlider _slOutlineOpacity;

        private Label _lblCustomPngName;
        private DarkSlider _slCustomPngScale;

        // Tab 1: FPS & Posicao
        private DarkComboBox _cmbAdsMode;
        private DarkToggle _tgFireExpand;
        private DarkSlider _slFireExpandPx;
        private DarkSlider _slOffsetX;
        private DarkSlider _slOffsetY;
        private DarkComboBox _cmbMonitors;

        // Tab 2: Sistema & Atalhos
        private HotkeyButton _hkToggle;
        private HotkeyButton _hkNextProfile;
        private HotkeyButton _hkCycleColor;
        private HotkeyButton _hkOpenEditor;
        private Label _lblHotkeyStatus;
        private DarkToggle _tgExcludeCapture;
        private DarkToggle _tgShowToastHud;
        private DarkToggle _tgStartWindows;
        private DarkToggle _tgStartMinimized;

        public EditorForm(AppConfig config, OverlayForm overlay, ToastForm toast)
        {
            _config = config;
            _overlay = overlay;
            _toast = toast;

            _saveDebounceTimer = new Timer();
            _saveDebounceTimer.Interval = 300;
            _saveDebounceTimer.Tick += delegate
            {
                _saveDebounceTimer.Stop();
                FlushSave();
            };

            _trayIcon = new NotifyIcon();
            BuildEditorUi();
            SetupTrayIcon();
            WireOverlayEvents();

            LoadProfileList();
            LoadActiveProfileToUi();
            LoadGeneralSettingsToUi();
            RefreshPreviewAndTray();
            UpdateHotkeyStatusLabel();
        }

        private void ScheduleSave()
        {
            _pendingSave = true;
            _saveDebounceTimer.Stop();
            _saveDebounceTimer.Start();
        }

        private void SaveNow()
        {
            _saveDebounceTimer.Stop();
            _pendingSave = false;
            _config.Save();
        }

        private void FlushSave()
        {
            if (_pendingSave)
            {
                _pendingSave = false;
                _config.Save();
            }
        }

        private void WireOverlayEvents()
        {
            if (_overlay == null) return;
            _overlay.ToggleRequested += delegate { ToggleVisibility(true); };
            _overlay.NextProfileRequested += delegate { NextProfile(true); };
            _overlay.CycleColorRequested += delegate { CycleQuickColor(true); };
            _overlay.OpenEditorRequested += delegate { ToggleEditorWindow(); };
            _overlay.HotkeysReloaded += delegate { UpdateHotkeyStatusLabel(); };
            _overlay.NudgeRequested += delegate(int dx, int dy)
            {
                CrosshairProfile p = _config.ActiveProfile;
                p.OffsetX = CrosshairProfile.Clamp(p.OffsetX + dx, -200, 200);
                p.OffsetY = CrosshairProfile.Clamp(p.OffsetY + dy, -200, 200);
                ScheduleSave();
                _isLoadingUi = true;
                _slOffsetX.SetSilent(p.OffsetX);
                _slOffsetY.SetSilent(p.OffsetY);
                _isLoadingUi = false;
                UpdateCoordLabel();
                _overlay.RefreshOverlay(false);
                ShowHudToast("Posição ajustada", string.Format("Deslocamento: ({0}, {1}) px", p.OffsetX, p.OffsetY), p.GetColor());
            };
        }

        private void BuildEditorUi()
        {
            DoubleBuffered = true;
            Text = AppBranding.AppName + " v" + AppBranding.Version;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(940, 680);
            BackColor = DarkPalette.BgWindow;
            ForeColor = DarkPalette.TextPrimary;
            Font = new Font("Segoe UI", 9f);
            ShowIcon = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Load += delegate { NativeMethods.EnableImmersiveDarkTitleBar(Handle); };

            // --- TOP HEADER BAR ---
            Panel topBar = new Panel();
            topBar.BackColor = Color.Transparent;
            topBar.Location = new Point(0, 0);
            topBar.Size = new Size(940, 64);
            topBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var shade = new SolidBrush(Color.FromArgb(224, 10, 19, 34)))
                    e.Graphics.FillRectangle(shade, topBar.ClientRectangle);
                using (Pen p = new Pen(DarkPalette.Border, 1f))
                {
                    e.Graphics.DrawLine(p, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
                }
            };
            Controls.Add(topBar);

            Label lblBrand = new Label();
            lblBrand.Text = AppBranding.AppName.ToUpperInvariant();
            lblBrand.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            lblBrand.ForeColor = DarkPalette.Accent;
            lblBrand.Location = new Point(18, 10);
            lblBrand.Size = new Size(250, 24);
            topBar.Controls.Add(lblBrand);

            Label lblSub = new Label();
            lblSub.Text = "Overlay Tático Zero-Injeção  •  v" + AppBranding.Version;
            lblSub.Font = new Font("Segoe UI", 8f);
            lblSub.ForeColor = DarkPalette.TextMuted;
            lblSub.Location = new Point(20, 35);
            lblSub.Size = new Size(250, 18);
            topBar.Controls.Add(lblSub);

            _btnStatusBadge = new DarkButton();
            _btnStatusBadge.Location = new Point(276, 17);
            _btnStatusBadge.Size = new Size(128, 30);
            _btnStatusBadge.Click += delegate { ToggleVisibility(false); };
            topBar.Controls.Add(_btnStatusBadge);

            Label lblProf = new Label();
            lblProf.Text = "Perfil:";
            lblProf.ForeColor = DarkPalette.TextMuted;
            lblProf.Location = new Point(416, 22);
            lblProf.Size = new Size(40, 20);
            topBar.Controls.Add(lblProf);

            _cmbProfiles = new DarkComboBox();
            _cmbProfiles.Location = new Point(458, 18);
            _cmbProfiles.Size = new Size(170, 28);
            _cmbProfiles.SelectedIndexChanged += delegate
            {
                if (_isLoadingUi) return;
                if (_cmbProfiles.SelectedIndex >= 0 && _cmbProfiles.SelectedIndex < _config.Profiles.Count)
                {
                    _config.ActiveProfileIndex = _cmbProfiles.SelectedIndex;
                    SaveNow();
                    LoadActiveProfileToUi();
                    OnProfileChanged(true);
                }
            };
            topBar.Controls.Add(_cmbProfiles);

            DarkButton btnNewProf = CreateMiniButton("+ Novo", 636, 17, 68);
            btnNewProf.Click += OnNewProfileClick;
            topBar.Controls.Add(btnNewProf);

            DarkButton btnDupProf = CreateMiniButton("Duplicar", 710, 17, 72);
            btnDupProf.Click += OnDuplicateProfileClick;
            topBar.Controls.Add(btnDupProf);

            DarkButton btnRenProf = CreateMiniButton("Renomear", 788, 17, 82);
            btnRenProf.Click += OnRenameProfileClick;
            topBar.Controls.Add(btnRenProf);

            DarkButton btnDelProf = CreateMiniButton("X", 876, 17, 46);
            btnDelProf.ButtonStyle = DarkButtonStyle.Danger;
            btnDelProf.Click += OnDeleteProfileClick;
            topBar.Controls.Add(btnDelProf);

            // --- LEFT COLUMN ---
            DarkCardPanel leftCard = CreateCardPanel(16, 78, 298, 586);
            Controls.Add(leftCard);

            Label lblPrevTitle = CreateSectionTitle("PREVIEW AO VIVO", 14, 12, 270);
            leftCard.Controls.Add(lblPrevTitle);

            _pbPreview = new PictureBox();
            _pbPreview.Location = new Point(14, 34);
            _pbPreview.Size = new Size(270, 184);
            _pbPreview.Cursor = Cursors.Cross;
            _pbPreview.Paint += OnPreviewPaint;
            _pbPreview.MouseDown += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left) _previewFiring = true;
                else if (me.Button == MouseButtons.Right) _previewAds = true;
                _pbPreview.Invalidate();
            };
            _pbPreview.MouseUp += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left) _previewFiring = false;
                else if (me.Button == MouseButtons.Right) _previewAds = false;
                _pbPreview.Invalidate();
            };
            _pbPreview.MouseLeave += delegate
            {
                if (_previewFiring || _previewAds)
                {
                    _previewFiring = false;
                    _previewAds = false;
                    _pbPreview.Invalidate();
                }
            };
            leftCard.Controls.Add(_pbPreview);

            Label lblPrevHint = new Label();
            lblPrevHint.Text = "Clique no preview: Esq = Testar Tiro  •  Dir = Testar ADS";
            lblPrevHint.Font = new Font("Segoe UI", 7.5f);
            lblPrevHint.ForeColor = DarkPalette.TextMuted;
            lblPrevHint.Location = new Point(14, 221);
            lblPrevHint.Size = new Size(270, 16);
            leftCard.Controls.Add(lblPrevHint);

            string[] bgNames = new string[] { "Noite", "Céu", "Floresta", "Militar" };
            _bgButtons = new DarkButton[bgNames.Length];
            for (int i = 0; i < bgNames.Length; i++)
            {
                int modeIdx = i;
                DarkButton b = new DarkButton();
                b.Text = bgNames[i];
                b.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
                b.Location = new Point(14 + (i * 68), 242);
                b.Size = new Size(65, 26);
                b.Click += delegate
                {
                    _previewBgMode = modeIdx;
                    UpdateBgButtonStyles();
                    _pbPreview.Invalidate();
                };
                _bgButtons[i] = b;
                leftCard.Controls.Add(b);
            }
            UpdateBgButtonStyles();

            _tgZoom3x = new DarkToggle();
            _tgZoom3x.LabelText = "Zoom 3x (pixel-perfect)";
            _tgZoom3x.BackColor = DarkPalette.BgCard;
            _tgZoom3x.Location = new Point(14, 274);
            _tgZoom3x.Size = new Size(268, 24);
            _tgZoom3x.CheckedChanged += delegate
            {
                _previewZoom3x = _tgZoom3x.Checked;
                _pbPreview.Invalidate();
            };
            leftCard.Controls.Add(_tgZoom3x);

            Label lblColorTitle = CreateSectionTitle("COR PRINCIPAL", 14, 308, 270);
            leftCard.Controls.Add(lblColorTitle);

            _swatchPanels = new DarkColorSwatch[CrosshairCatalog.QuickPalette.Length];
            for (int i = 0; i < CrosshairCatalog.QuickPalette.Length; i++)
            {
                int col = i % 4;
                int row = i / 4;
                Color c = CrosshairCatalog.QuickPalette[i];
                DarkColorSwatch sw = new DarkColorSwatch();
                sw.SwatchColor = c;
                sw.Location = new Point(14 + col * 68, 330 + row * 32);
                sw.Size = new Size(64, 25);
                sw.Click += delegate
                {
                    _config.ActiveProfile.SetColor(c);
                    SaveNow();
                    _txtHexColor.Text = _config.ActiveProfile.GetHexColor();
                    UpdateSwatchSelection();
                    OnProfileChanged(true);
                };
                _swatchPanels[i] = sw;
                leftCard.Controls.Add(sw);
            }

            Label lblHex = new Label();
            lblHex.Text = "Hex:";
            lblHex.ForeColor = DarkPalette.TextMuted;
            lblHex.Location = new Point(14, 403);
            lblHex.Size = new Size(32, 20);
            leftCard.Controls.Add(lblHex);

            _txtHexColor = new DarkTextBox();
            _txtHexColor.TextFont = new Font("Consolas", 9.5f, FontStyle.Bold);
            _txtHexColor.Location = new Point(48, 398);
            _txtHexColor.Size = new Size(96, 28);
            _txtHexColor.KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Enter)
                {
                    ApplyHexFromBox();
                    ke.SuppressKeyPress = true;
                }
            };
            _txtHexColor.Leave += delegate { ApplyHexFromBox(); };
            leftCard.Controls.Add(_txtHexColor);

            DarkButton btnPickColor = new DarkButton();
            btnPickColor.Text = "Cor Livre...";
            btnPickColor.Location = new Point(152, 397);
            btnPickColor.Size = new Size(132, 30);
            btnPickColor.Click += delegate
            {
                Color picked;
                if (PickColorDialog(_config.ActiveProfile.GetColor(), out picked))
                {
                    _config.ActiveProfile.SetColor(picked);
                    SaveNow();
                    _txtHexColor.Text = _config.ActiveProfile.GetHexColor();
                    UpdateSwatchSelection();
                    OnProfileChanged(true);
                }
            };
            leftCard.Controls.Add(btnPickColor);

            _lblCoordsSummary = new Label();
            _lblCoordsSummary.Text = "Deslocamento: (0, 0) px";
            _lblCoordsSummary.ForeColor = DarkPalette.TextMuted;
            _lblCoordsSummary.Location = new Point(14, 436);
            _lblCoordsSummary.Size = new Size(270, 18);
            leftCard.Controls.Add(_lblCoordsSummary);

            DarkButton btnResetCenter = new DarkButton();
            btnResetCenter.Text = "Centralizar Mira (0, 0)";
            btnResetCenter.Location = new Point(14, 458);
            btnResetCenter.Size = new Size(270, 30);
            btnResetCenter.Click += delegate
            {
                _config.ActiveProfile.OffsetX = 0;
                _config.ActiveProfile.OffsetY = 0;
                SaveNow();
                _isLoadingUi = true;
                _slOffsetX.SetSilent(0);
                _slOffsetY.SetSilent(0);
                _isLoadingUi = false;
                UpdateCoordLabel();
                if (_overlay != null) _overlay.RefreshOverlay(false);
            };
            leftCard.Controls.Add(btnResetCenter);

            DarkButton btnShareCode = new DarkButton();
            btnShareCode.Text = "Compartilhar / Importar Código";
            btnShareCode.ButtonStyle = DarkButtonStyle.OutlineAccent;
            btnShareCode.Location = new Point(14, 496);
            btnShareCode.Size = new Size(270, 34);
            btnShareCode.Click += OnOpenShareDialogClick;
            leftCard.Controls.Add(btnShareCode);

            DarkButton btnHideToTray = new DarkButton();
            btnHideToTray.Text = "Minimizar para a Bandeja";
            btnHideToTray.ButtonStyle = DarkButtonStyle.Primary;
            btnHideToTray.Location = new Point(14, 538);
            btnHideToTray.Size = new Size(270, 34);
            btnHideToTray.Click += delegate { Hide(); };
            leftCard.Controls.Add(btnHideToTray);

            // --- RIGHT COLUMN: TABS + CONTENT ---
            string[] tabTitles = new string[] { "Mira & Visual", "FPS & Posição", "Sistema & Atalhos" };
            _tabButtons = new DarkButton[tabTitles.Length];
            _tabPanels = new DarkCardPanel[tabTitles.Length];

            for (int i = 0; i < tabTitles.Length; i++)
            {
                int tabIdx = i;
                DarkButton tb = new DarkButton();
                tb.Text = tabTitles[i];
                tb.Location = new Point(328 + i * 201, 78);
                tb.Size = new Size(194, 34);
                tb.Click += delegate { SelectTab(tabIdx); };
                _tabButtons[i] = tb;
                Controls.Add(tb);

                DarkCardPanel tp = CreateCardPanel(328, 120, 596, 544);
                tp.Visible = (i == 0);
                _tabPanels[i] = tp;
                Controls.Add(tp);
            }

            BuildTabVisual(_tabPanels[0]);
            BuildTabFpsPosition(_tabPanels[1]);
            BuildTabSystemHotkeys(_tabPanels[2]);
            UseWallpaperBehindControls(this);
            SelectTab(0);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            if (_wallpaper != null) _wallpaper.Draw(e.Graphics, ClientSize, e.ClipRectangle);
        }

        private static void UseWallpaperBehindControls(Control container)
        {
            foreach (Control child in container.Controls)
            {
                if (child is DarkSlider || child is DarkToggle || child is DarkButton ||
                    child is HotkeyButton || child is DarkComboBox)
                    child.BackColor = Color.Transparent;
                else if (child is Panel)
                    UseWallpaperBehindControls(child);
            }
        }

        private void BuildTabVisual(Panel p)
        {
            p.Controls.Add(CreateSectionTitle("ESTILO / PRESET", 16, 12, 250));

            _cmbPresets = new DarkComboBox();
            _cmbPresets.Location = new Point(16, 32);
            _cmbPresets.Size = new Size(564, 28);
            for (int i = 0; i < CrosshairCatalog.PresetNames.Length; i++)
            {
                _cmbPresets.AddItem(CrosshairCatalog.PresetNames[i]);
            }
            _cmbPresets.SelectedIndexChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.ActiveProfile.PresetIndex = _cmbPresets.SelectedIndex;
                SaveNow();
                OnProfileChanged(true);
            };
            p.Controls.Add(_cmbPresets);

            _slArmLength = AddLabeledSlider(p, "Tamanho dos braços", 16, 70, 2, 30, " px", delegate(int v) { _config.ActiveProfile.ArmLength = v; });
            _slThickness = AddLabeledSlider(p, "Espessura da linha", 308, 70, 1, 6, " px", delegate(int v) { _config.ActiveProfile.Thickness = v; });

            _slGap = AddLabeledSlider(p, "Abertura central (Gap)", 16, 118, 0, 20, " px", delegate(int v) { _config.ActiveProfile.Gap = v; });
            _slOpacity = AddLabeledSlider(p, "Opacidade / Transparência", 308, 118, 15, 100, "%", delegate(int v) { _config.ActiveProfile.Opacity = v; });

            _slRotation = AddLabeledSlider(p, "Rotação", 16, 166, 0, 45, "°", delegate(int v) { _config.ActiveProfile.RotationDeg = v; });

            _tgSmoothAA = new DarkToggle();
            _tgSmoothAA.LabelText = "Suavização Anti-Aliasing";
            _tgSmoothAA.BackColor = DarkPalette.BgCard;
            _tgSmoothAA.Location = new Point(308, 166);
            _tgSmoothAA.Size = new Size(268, 22);
            _tgSmoothAA.CheckedChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.ActiveProfile.SmoothAA = _tgSmoothAA.Checked;
                SaveNow();
                OnProfileChanged(true);
            };
            p.Controls.Add(_tgSmoothAA);

            _tgGlow = new DarkToggle();
            _tgGlow.LabelText = "Efeito Brilho Neon (Glow)";
            _tgGlow.BackColor = DarkPalette.BgCard;
            _tgGlow.Location = new Point(308, 192);
            _tgGlow.Size = new Size(268, 22);
            _tgGlow.CheckedChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.ActiveProfile.GlowEnabled = _tgGlow.Checked;
                SaveNow();
                OnProfileChanged(true);
            };
            p.Controls.Add(_tgGlow);

            p.Controls.Add(CreateSeparator(16, 222, 564));

            // --- PONTO CENTRAL + COR INDEPENDENTE ---
            _tgCenterDot = new DarkToggle();
            _tgCenterDot.LabelText = "Ponto Central";
            _tgCenterDot.BackColor = DarkPalette.BgCard;
            _tgCenterDot.Location = new Point(16, 234);
            _tgCenterDot.Size = new Size(180, 24);
            _tgCenterDot.CheckedChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.ActiveProfile.CenterDot = _tgCenterDot.Checked;
                SaveNow();
                UpdateDotColorControlsState();
                OnProfileChanged(true);
            };
            p.Controls.Add(_tgCenterDot);

            _slDotSize = AddLabeledSlider(p, "Tamanho do Ponto", 308, 228, 1, 8, " px", delegate(int v) { _config.ActiveProfile.CenterDotSize = v; });

            _tgCustomDotColor = new DarkToggle();
            _tgCustomDotColor.LabelText = "Cor separada do Ponto";
            _tgCustomDotColor.BackColor = DarkPalette.BgCard;
            _tgCustomDotColor.Location = new Point(16, 268);
            _tgCustomDotColor.Size = new Size(195, 24);
            _tgCustomDotColor.CheckedChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.ActiveProfile.UseCustomDotColor = _tgCustomDotColor.Checked;
                SaveNow();
                UpdateDotColorControlsState();
                OnProfileChanged(true);
            };
            p.Controls.Add(_tgCustomDotColor);

            _swDotColor = new DarkColorSwatch();
            _swDotColor.Location = new Point(220, 267);
            _swDotColor.Size = new Size(42, 24);
            _swDotColor.Click += delegate { PickCustomDotColor(); };
            p.Controls.Add(_swDotColor);

            _lblDotHex = new Label();
            _lblDotHex.Font = new Font("Consolas", 8.5f, FontStyle.Bold);
            _lblDotHex.ForeColor = DarkPalette.TextMuted;
            _lblDotHex.Location = new Point(268, 272);
            _lblDotHex.Size = new Size(64, 18);
            p.Controls.Add(_lblDotHex);

            _btnPickDotColor = new DarkButton();
            _btnPickDotColor.Text = "Alterar Cor...";
            _btnPickDotColor.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _btnPickDotColor.Location = new Point(338, 266);
            _btnPickDotColor.Size = new Size(102, 26);
            _btnPickDotColor.Click += delegate { PickCustomDotColor(); };
            p.Controls.Add(_btnPickDotColor);

            p.Controls.Add(CreateSeparator(16, 304, 564));

            // --- CONTORNO + COR CONFIGURAVEL ---
            _tgOutline = new DarkToggle();
            _tgOutline.LabelText = "Contorno";
            _tgOutline.BackColor = DarkPalette.BgCard;
            _tgOutline.Location = new Point(16, 314);
            _tgOutline.Size = new Size(132, 24);
            _tgOutline.CheckedChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.ActiveProfile.Outline = _tgOutline.Checked;
                SaveNow();
                UpdateOutlineControlsState();
                OnProfileChanged(true);
            };
            p.Controls.Add(_tgOutline);

            Label lblOutCol = new Label();
            lblOutCol.Text = "Cor:";
            lblOutCol.ForeColor = DarkPalette.TextMuted;
            lblOutCol.Location = new Point(166, 318);
            lblOutCol.Size = new Size(32, 18);
            p.Controls.Add(lblOutCol);

            _swOutlineColor = new DarkColorSwatch();
            _swOutlineColor.Location = new Point(202, 313);
            _swOutlineColor.Size = new Size(42, 24);
            _swOutlineColor.Click += delegate { PickOutlineColor(); };
            p.Controls.Add(_swOutlineColor);

            _lblOutlineHex = new Label();
            _lblOutlineHex.Font = new Font("Consolas", 8.5f, FontStyle.Bold);
            _lblOutlineHex.ForeColor = DarkPalette.TextMuted;
            _lblOutlineHex.Location = new Point(250, 318);
            _lblOutlineHex.Size = new Size(64, 18);
            p.Controls.Add(_lblOutlineHex);

            _btnOutlineBlack = new DarkButton();
            _btnOutlineBlack.Text = "Preto";
            _btnOutlineBlack.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _btnOutlineBlack.Location = new Point(320, 312);
            _btnOutlineBlack.Size = new Size(64, 26);
            _btnOutlineBlack.Click += delegate { ApplyOutlineColor(Color.Black); };
            p.Controls.Add(_btnOutlineBlack);

            _btnOutlineWhite = new DarkButton();
            _btnOutlineWhite.Text = "Branco";
            _btnOutlineWhite.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _btnOutlineWhite.Location = new Point(390, 312);
            _btnOutlineWhite.Size = new Size(68, 26);
            _btnOutlineWhite.Click += delegate { ApplyOutlineColor(Color.White); };
            p.Controls.Add(_btnOutlineWhite);

            _btnPickOutlineColor = new DarkButton();
            _btnPickOutlineColor.Text = "Cor Livre...";
            _btnPickOutlineColor.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _btnPickOutlineColor.Location = new Point(464, 312);
            _btnPickOutlineColor.Size = new Size(116, 26);
            _btnPickOutlineColor.Click += delegate { PickOutlineColor(); };
            p.Controls.Add(_btnPickOutlineColor);

            _slOutlineThick = AddLabeledSlider(p, "Espessura do Contorno", 16, 346, 1, 3, " px", delegate(int v) { _config.ActiveProfile.OutlineThickness = v; });
            _slOutlineOpacity = AddLabeledSlider(p, "Opacidade do Contorno", 308, 346, 20, 100, "%", delegate(int v) { _config.ActiveProfile.OutlineOpacity = v; });

            p.Controls.Add(CreateSeparator(16, 404, 564));

            // --- PNG PERSONALIZADA ---
            p.Controls.Add(CreateSectionTitle("MIRA PNG PERSONALIZADA (PRESET 12)", 16, 414, 360));

            DarkButton btnPickPng = new DarkButton();
            btnPickPng.Text = "Escolher Imagem PNG...";
            btnPickPng.Location = new Point(16, 436);
            btnPickPng.Size = new Size(176, 30);
            btnPickPng.Click += delegate
            {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Filter = "Imagens (*.png;*.webp;*.bmp)|*.png;*.bmp;*.jpg;*.jpeg|Todos (*.*)|*.*";
                    ofd.Title = "Selecionar imagem de mira personalizada";
                    if (ofd.ShowDialog(this) == DialogResult.OK)
                    {
                        _config.ActiveProfile.CustomImagePath = ofd.FileName;
                        _config.ActiveProfile.PresetIndex = 11;
                        SaveNow();
                        CrosshairRenderer.ClearImageCache();
                        LoadActiveProfileToUi();
                        OnProfileChanged(true);
                    }
                }
            };
            p.Controls.Add(btnPickPng);

            _lblCustomPngName = new Label();
            _lblCustomPngName.Text = "Nenhuma imagem selecionada";
            _lblCustomPngName.ForeColor = DarkPalette.TextMuted;
            _lblCustomPngName.Location = new Point(202, 442);
            _lblCustomPngName.Size = new Size(376, 20);
            p.Controls.Add(_lblCustomPngName);

            _slCustomPngScale = AddLabeledSlider(p, "Escala da Imagem PNG", 16, 476, 10, 200, "%", delegate(int v) { _config.ActiveProfile.CustomImageScale = v; });

            Label lblScrollHint = new Label();
            lblScrollHint.Text = "Dica: role a rodinha do mouse sobre qualquer slider para ajuste fino de 1 em 1.";
            lblScrollHint.ForeColor = DarkPalette.TextMuted;
            lblScrollHint.Font = new Font("Segoe UI", 8f);
            lblScrollHint.Location = new Point(308, 490);
            lblScrollHint.Size = new Size(272, 34);
            p.Controls.Add(lblScrollHint);
        }

        private void BuildTabFpsPosition(Panel p)
        {
            p.Controls.Add(CreateSectionTitle("MODO ADS INTELIGENTE (BOTÃO DIREITO DO MOUSE)", 16, 16, 520));

            _cmbAdsMode = new DarkComboBox();
            _cmbAdsMode.Location = new Point(16, 40);
            _cmbAdsMode.Size = new Size(564, 28);
            for (int i = 0; i < CrosshairCatalog.AdsModes.Length; i++)
            {
                _cmbAdsMode.AddItem(CrosshairCatalog.AdsModes[i]);
            }
            _cmbAdsMode.SelectedIndexChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.ActiveProfile.AdsMode = _cmbAdsMode.SelectedIndex;
                SaveNow();
                if (_overlay != null) _overlay.ResetReactiveState();
            };
            p.Controls.Add(_cmbAdsMode);

            p.Controls.Add(CreateSectionTitle("MIRA REATIVA AO ATIRAR (BOTÃO ESQUERDO)", 16, 86, 520));

            _tgFireExpand = new DarkToggle();
            _tgFireExpand.LabelText = "Expandir abertura ao disparar";
            _tgFireExpand.BackColor = DarkPalette.BgCard;
            _tgFireExpand.Location = new Point(16, 118);
            _tgFireExpand.Size = new Size(264, 26);
            _tgFireExpand.CheckedChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.ActiveProfile.FireExpand = _tgFireExpand.Checked;
                SaveNow();
                if (_overlay != null) _overlay.UpdateReactiveTimerState();
            };
            p.Controls.Add(_tgFireExpand);

            _slFireExpandPx = AddLabeledSlider(p, "Força da expansão", 308, 108, 1, 12, " px", delegate(int v) { _config.ActiveProfile.FireExpandPx = v; });

            p.Controls.Add(CreateSeparator(16, 166, 564));

            p.Controls.Add(CreateSectionTitle("AJUSTE FINO DE POSIÇÃO E MONITOR", 16, 182, 520));

            _slOffsetX = AddLabeledSlider(p, "Deslocamento Horizontal (X)", 16, 210, -200, 200, " px", delegate(int v)
            {
                _config.ActiveProfile.OffsetX = v;
                UpdateCoordLabel();
            });
            AddNudgePair(p, 308, 226, delegate { NudgeFromEditor(-1, 0); }, delegate { NudgeFromEditor(1, 0); });

            _slOffsetY = AddLabeledSlider(p, "Deslocamento Vertical (Y)", 16, 266, -200, 200, " px", delegate(int v)
            {
                _config.ActiveProfile.OffsetY = v;
                UpdateCoordLabel();
            });
            AddNudgePair(p, 308, 282, delegate { NudgeFromEditor(0, -1); }, delegate { NudgeFromEditor(0, 1); });

            Label lblMon = new Label();
            lblMon.Text = "Monitor de Exibição:";
            lblMon.ForeColor = DarkPalette.TextMuted;
            lblMon.Location = new Point(16, 330);
            lblMon.Size = new Size(200, 20);
            p.Controls.Add(lblMon);

            _cmbMonitors = new DarkComboBox();
            _cmbMonitors.Location = new Point(16, 354);
            _cmbMonitors.Size = new Size(564, 28);
            Screen[] screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                Screen sc = screens[i];
                string primaryTag = sc.Primary ? " [Principal]" : "";
                _cmbMonitors.AddItem(string.Format("Monitor {0}{1} — {2}x{3}", i + 1, primaryTag, sc.Bounds.Width, sc.Bounds.Height));
            }
            _cmbMonitors.SelectedIndexChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.MonitorIndex = _cmbMonitors.SelectedIndex;
                SaveNow();
                if (_overlay != null) _overlay.RefreshOverlay(false);
            };
            p.Controls.Add(_cmbMonitors);

            p.Controls.Add(CreateSeparator(16, 404, 564));

            Panel tipsBox = new Panel();
            tipsBox.BackColor = DarkPalette.BgInput;
            tipsBox.Location = new Point(16, 420);
            tipsBox.Size = new Size(564, 102);
            tipsBox.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen bp = new Pen(DarkPalette.Border, 1f))
                {
                    e.Graphics.DrawRectangle(bp, 0, 0, tipsBox.Width - 1, tipsBox.Height - 1);
                }
            };
            p.Controls.Add(tipsBox);

            Label lblTip = new Label();
            lblTip.Text =
                "• Use Janela sem Bordas (Borderless) nos jogos para o overlay ficar sempre visível.\r\n" +
                "• ADS e Disparo dinâmico pausam automaticamente enquanto você edita nesta janela.\r\n" +
                "• Ajuste rápido dentro do jogo: Ctrl + Alt + Setas move a mira 1 px por vez.";
            lblTip.ForeColor = DarkPalette.TextMuted;
            lblTip.Location = new Point(14, 14);
            lblTip.Size = new Size(536, 76);
            tipsBox.Controls.Add(lblTip);
        }

        private void BuildTabSystemHotkeys(Panel p)
        {
            p.Controls.Add(CreateSectionTitle("ATALHOS GLOBAIS (CLIQUE PARA ALTERAR • ESC DESATIVA)", 16, 16, 560));

            _hkToggle = AddHotkeyRow(p, "Mostrar / Ocultar Mira:", 16, 42, delegate(Keys k) { _config.HotkeyToggle = k; SaveAndReloadHotkeys(); });
            _hkNextProfile = AddHotkeyRow(p, "Trocar Perfil:", 308, 42, delegate(Keys k) { _config.HotkeyNextProfile = k; SaveAndReloadHotkeys(); });

            _hkCycleColor = AddHotkeyRow(p, "Alternar Cor Rápida:", 16, 84, delegate(Keys k) { _config.HotkeyCycleColor = k; SaveAndReloadHotkeys(); });
            _hkOpenEditor = AddHotkeyRow(p, "Abrir / Fechar Painel:", 308, 84, delegate(Keys k) { _config.HotkeyOpenEditor = k; SaveAndReloadHotkeys(); });

            _lblHotkeyStatus = new Label();
            _lblHotkeyStatus.Font = new Font("Segoe UI", 8.25f);
            _lblHotkeyStatus.ForeColor = DarkPalette.Accent;
            _lblHotkeyStatus.Location = new Point(16, 124);
            _lblHotkeyStatus.Size = new Size(564, 20);
            p.Controls.Add(_lblHotkeyStatus);

            p.Controls.Add(CreateSeparator(16, 152, 564));

            p.Controls.Add(CreateSectionTitle("PRIVACIDADE, HUD E INICIALIZAÇÃO", 16, 166, 440));

            _tgExcludeCapture = new DarkToggle();
            _tgExcludeCapture.LabelText = "Ocultar mira de gravações / OBS / Discord (Anti-Stream)";
            _tgExcludeCapture.BackColor = DarkPalette.BgCard;
            _tgExcludeCapture.Location = new Point(16, 194);
            _tgExcludeCapture.Size = new Size(540, 26);
            _tgExcludeCapture.CheckedChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.ExcludeFromCapture = _tgExcludeCapture.Checked;
                SaveNow();
                if (_overlay != null) _overlay.ApplyDisplayAffinity();
                if (_toast != null) _toast.ApplyDisplayAffinity();
            };
            p.Controls.Add(_tgExcludeCapture);

            _tgShowToastHud = new DarkToggle();
            _tgShowToastHud.LabelText = "Mostrar aviso discreto (HUD) ao trocar perfil / cor / posição por atalho";
            _tgShowToastHud.BackColor = DarkPalette.BgCard;
            _tgShowToastHud.Location = new Point(16, 226);
            _tgShowToastHud.Size = new Size(550, 26);
            _tgShowToastHud.CheckedChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.ShowToastHud = _tgShowToastHud.Checked;
                SaveNow();
            };
            p.Controls.Add(_tgShowToastHud);

            _tgStartWindows = new DarkToggle();
            _tgStartWindows.LabelText = "Iniciar automaticamente com o Windows";
            _tgStartWindows.BackColor = DarkPalette.BgCard;
            _tgStartWindows.Location = new Point(16, 258);
            _tgStartWindows.Size = new Size(440, 26);
            _tgStartWindows.CheckedChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.StartWithWindows = _tgStartWindows.Checked;
                SaveNow();
                AppConfig.ApplyStartWithWindows(_config.StartWithWindows);
            };
            p.Controls.Add(_tgStartWindows);

            _tgStartMinimized = new DarkToggle();
            _tgStartMinimized.LabelText = "Iniciar minimizado na bandeja do sistema";
            _tgStartMinimized.BackColor = DarkPalette.BgCard;
            _tgStartMinimized.Location = new Point(16, 290);
            _tgStartMinimized.Size = new Size(440, 26);
            _tgStartMinimized.CheckedChanged += delegate
            {
                if (_isLoadingUi) return;
                _config.StartMinimized = _tgStartMinimized.Checked;
                SaveNow();
            };
            p.Controls.Add(_tgStartMinimized);

            p.Controls.Add(CreateSeparator(16, 332, 564));

            // Informações da versão e canal de atualizações.
            Panel infoCard = new Panel();
            infoCard.BackColor = DarkPalette.BgInput;
            infoCard.Location = new Point(16, 350);
            infoCard.Size = new Size(564, 172);
            infoCard.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen bp = new Pen(DarkPalette.Border, 1f))
                {
                    e.Graphics.DrawRectangle(bp, 0, 0, infoCard.Width - 1, infoCard.Height - 1);
                }
            };
            p.Controls.Add(infoCard);

            Label lblInfoTitle = new Label();
            lblInfoTitle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblInfoTitle.ForeColor = DarkPalette.Accent;
            lblInfoTitle.Text = AppBranding.AppName + " v" + AppBranding.Version + " — Edição Completa";
            lblInfoTitle.Location = new Point(14, 14);
            lblInfoTitle.Size = new Size(536, 22);
            infoCard.Controls.Add(lblInfoTitle);


            Label lblCfgPath = new Label();
            lblCfgPath.ForeColor = DarkPalette.TextMuted;
            lblCfgPath.Font = new Font("Consolas", 8f);
            lblCfgPath.Text = "Configuração: " + AppConfig.GetWritableConfigPath();
            lblCfgPath.Location = new Point(14, 40);
            lblCfgPath.Size = new Size(536, 28);
            lblCfgPath.AutoEllipsis = true;
            infoCard.Controls.Add(lblCfgPath);
            BuildUpdateControls(infoCard);

            DarkButton btnOpenFolder = new DarkButton();
            btnOpenFolder.Text = "Abrir Pasta Config";
            btnOpenFolder.Location = new Point(14, 134);
            btnOpenFolder.Size = new Size(156, 32);
            btnOpenFolder.Click += delegate
            {
                try
                {
                    string dir = Path.GetDirectoryName(AppConfig.GetWritableConfigPath());
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    {
                        Process.Start("explorer.exe", dir);
                    }
                }
                catch
                {
                }
            };
            infoCard.Controls.Add(btnOpenFolder);

            DarkButton btnRestoreDefaults = new DarkButton();
            btnRestoreDefaults.Text = "Restaurar Padrões";
            btnRestoreDefaults.Location = new Point(180, 134);
            btnRestoreDefaults.Size = new Size(156, 32);
            btnRestoreDefaults.Click += OnRestoreDefaultsClick;
            infoCard.Controls.Add(btnRestoreDefaults);

            DarkButton btnExitApp = new DarkButton();
            btnExitApp.Text = "Encerrar Programa";
            btnExitApp.ButtonStyle = DarkButtonStyle.Danger;
            btnExitApp.Location = new Point(404, 134);
            btnExitApp.Size = new Size(146, 32);
            btnExitApp.Click += delegate { ExitApplication(); };
            infoCard.Controls.Add(btnExitApp);
        }

        private void BuildUpdateControls(Panel panel)
        {
            _lblUpdateStatus = new Label
            {
                ForeColor = DarkPalette.TextMuted,
                Text = "Canal de atualização ainda não configurado.",
                Location = new Point(14, 69),
                Size = new Size(536, 24),
                AutoEllipsis = true
            };
            panel.Controls.Add(_lblUpdateStatus);

            _btnUpdateFeed = CreateMiniButton("Configurar canal", 14, 97, 156);
            _btnUpdateFeed.Click += delegate { ConfigureUpdateFeed(); };
            panel.Controls.Add(_btnUpdateFeed);

            _btnUpdateCheck = CreateMiniButton("Verificar atualizações", 180, 97, 172);
            _btnUpdateCheck.Click += delegate { CheckForUpdates(true); };
            panel.Controls.Add(_btnUpdateCheck);
        }

        public void StartUpdateChecks()
        {
            _updateTimer.Interval = 2500;
            _updateTimer.Tick += delegate
            {
                _updateTimer.Interval = (int)TimeSpan.FromHours(6).TotalMilliseconds;
                CheckForUpdates(false);
            };
            _updateTimer.Start();
        }

        private void ConfigureUpdateFeed()
        {
            _updateTimer.Stop();
            try
            {
                string value = PromptInput("Canal de atualização", "URL HTTPS do canal (em branco desativa)", ReleaseUpdater.ReadFeed());
                if (value == null) return;

                if (value.Length == 0)
                {
                    File.Delete(ReleaseUpdater.FeedPath);
                    _lblUpdateStatus.Text = "Atualizações automáticas desativadas.";
                    return;
                }

                Uri uri = ReleaseUpdater.HttpsUri(value);
                if (uri.AbsoluteUri.Length > 2000) throw new InvalidDataException("O endereço do canal é longo demais.");
                File.WriteAllText(ReleaseUpdater.FeedPath, uri.AbsoluteUri, new System.Text.UTF8Encoding(false));
                CheckForUpdates(true);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Canal de atualização", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                _updateTimer.Start();
            }
        }

        private void CheckForUpdates(bool manual)
        {
            if (_updateBusy) return;
            _updateBusy = true;
            _btnUpdateCheck.Enabled = false;
            _btnUpdateFeed.Enabled = false;
            _lblUpdateStatus.Text = "Verificando atualizações…";

            var worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                string target = Application.ExecutablePath;
                string warning = ReleaseUpdater.InstallError(target);
                string status = ReleaseUpdater.Check(target, ReleaseUpdater.ReadFeed());
                e.Result = string.IsNullOrEmpty(warning) ? status :
                    "A última instalação falhou. Feche o programa para tentar de novo.";
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                worker.Dispose();
                if (IsDisposed || Disposing) return;
                _updateBusy = false;
                _btnUpdateCheck.Enabled = true;
                _btnUpdateFeed.Enabled = true;
                _lblUpdateStatus.Text = e.Error == null ? (string)e.Result : "Falha ao verificar atualizações. Tente novamente.";
                if (manual && e.Error != null)
                    MessageBox.Show(this, e.Error.Message, "Atualizações", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };
            worker.RunWorkerAsync();
        }

        private DarkCardPanel CreateCardPanel(int x, int y, int w, int h)
        {
            DarkCardPanel pnl = new DarkCardPanel { ShowWallpaper = true, BackColor = Color.Transparent };
            pnl.Location = new Point(x, y);
            pnl.Size = new Size(w, h);
            return pnl;
        }

        private Label CreateSectionTitle(string text, int x, int y, int w)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            lbl.ForeColor = DarkPalette.TextMuted;
            lbl.Location = new Point(x, y);
            lbl.Size = new Size(w, 18);
            return lbl;
        }

        private Panel CreateSeparator(int x, int y, int w)
        {
            Panel sep = new Panel();
            sep.BackColor = DarkPalette.Border;
            sep.Location = new Point(x, y);
            sep.Size = new Size(w, 1);
            return sep;
        }

        private DarkButton CreateMiniButton(string text, int x, int y, int w)
        {
            DarkButton b = new DarkButton();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, 30);
            b.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            return b;
        }

        private DarkSlider AddLabeledSlider(Panel parent, string label, int x, int y, int min, int max, string suffix, Action<int> applyValue)
        {
            Label lbl = new Label();
            lbl.Text = label;
            lbl.ForeColor = DarkPalette.TextPrimary;
            lbl.Location = new Point(x, y);
            lbl.Size = new Size(260, 18);
            parent.Controls.Add(lbl);

            DarkSlider sl = new DarkSlider();
            sl.BackColor = DarkPalette.BgCard;
            sl.Minimum = min;
            sl.Maximum = max;
            sl.Suffix = suffix;
            sl.Location = new Point(x, y + 18);
            sl.Size = new Size(272, 26);
            sl.ValueChanged += delegate
            {
                if (_isLoadingUi) return;
                applyValue(sl.Value);
                ScheduleSave();
                OnProfileChanged(true);
            };
            parent.Controls.Add(sl);
            return sl;
        }

        private void AddNudgePair(Panel parent, int x, int y, Action onMinus, Action onPlus)
        {
            DarkButton bMin = new DarkButton();
            bMin.Text = "-1 px";
            bMin.Location = new Point(x, y);
            bMin.Size = new Size(64, 26);
            bMin.Click += delegate { onMinus(); };
            parent.Controls.Add(bMin);

            DarkButton bPlus = new DarkButton();
            bPlus.Text = "+1 px";
            bPlus.Location = new Point(x + 72, y);
            bPlus.Size = new Size(64, 26);
            bPlus.Click += delegate { onPlus(); };
            parent.Controls.Add(bPlus);
        }

        private HotkeyButton AddHotkeyRow(Panel parent, string label, int x, int y, Action<Keys> onChanged)
        {
            Label lbl = new Label();
            lbl.Text = label;
            lbl.ForeColor = DarkPalette.TextPrimary;
            lbl.Location = new Point(x, y + 5);
            lbl.Size = new Size(150, 20);
            parent.Controls.Add(lbl);

            HotkeyButton hb = new HotkeyButton();
            hb.Location = new Point(x + 154, y);
            hb.Size = new Size(118, 28);
            hb.HotkeyChanged += delegate { onChanged(hb.Hotkey); };
            parent.Controls.Add(hb);
            return hb;
        }

        public void SelectTabForTest(int index)
        {
            SelectTab(index);
        }

        private void SelectTab(int index)
        {
            _activeTab = index;
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                _tabButtons[i].ButtonStyle = (i == _activeTab) ? DarkButtonStyle.Primary : DarkButtonStyle.Secondary;
                _tabPanels[i].Visible = (i == _activeTab);
            }
        }

        private void UpdateBgButtonStyles()
        {
            for (int i = 0; i < _bgButtons.Length; i++)
            {
                _bgButtons[i].ButtonStyle = (i == _previewBgMode) ? DarkButtonStyle.Primary : DarkButtonStyle.Secondary;
            }
        }

        private void SetupTrayIcon()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new DarkMenuRenderer();
            menu.BackColor = DarkPalette.BgPanel;
            menu.ForeColor = DarkPalette.TextPrimary;

            ToolStripMenuItem miOpen = new ToolStripMenuItem("Abrir Painel de Controle");
            miOpen.Click += delegate { ShowEditor(); };
            menu.Items.Add(miOpen);

            ToolStripMenuItem miToggle = new ToolStripMenuItem("Mostrar / Ocultar Mira");
            miToggle.Click += delegate { ToggleVisibility(false); };
            menu.Items.Add(miToggle);

            _miTrayProfiles = new ToolStripMenuItem("Trocar Perfil");
            menu.Items.Add(_miTrayProfiles);

            ToolStripMenuItem miCopyCode = new ToolStripMenuItem("Copiar Código da Mira Atual");
            miCopyCode.Click += delegate
            {
                string code = CrosshairShareCode.Export(_config.ActiveProfile);
                if (!string.IsNullOrEmpty(code))
                {
                    Clipboard.SetText(code);
                    ShowHudToast("Código copiado", _config.ActiveProfile.Name + " pronto para colar", _config.ActiveProfile.GetColor());
                }
            };
            menu.Items.Add(miCopyCode);

            menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem miExit = new ToolStripMenuItem("Sair do " + AppBranding.AppName);
            miExit.Click += delegate { ExitApplication(); };
            menu.Items.Add(miExit);

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += delegate { ToggleEditorWindow(); };
            _trayIcon.Visible = true;
            RebuildTrayProfilesMenu();
        }

        private void RebuildTrayProfilesMenu()
        {
            if (_miTrayProfiles == null) return;
            _miTrayProfiles.DropDownItems.Clear();
            for (int i = 0; i < _config.Profiles.Count; i++)
            {
                int idx = i;
                ToolStripMenuItem item = new ToolStripMenuItem(_config.Profiles[i].Name);
                item.Checked = (i == _config.ActiveProfileIndex);
                item.Click += delegate
                {
                    _config.ActiveProfileIndex = idx;
                    SaveNow();
                    LoadProfileList();
                    LoadActiveProfileToUi();
                    OnProfileChanged(true);
                };
                _miTrayProfiles.DropDownItems.Add(item);
            }
        }

        private void LoadProfileList()
        {
            _isLoadingUi = true;
            _cmbProfiles.ClearItems();
            for (int i = 0; i < _config.Profiles.Count; i++)
            {
                _cmbProfiles.AddItem(_config.Profiles[i].Name);
            }
            if (_config.ActiveProfileIndex >= 0 && _config.ActiveProfileIndex < _cmbProfiles.ItemCount)
            {
                _cmbProfiles.SetSelectedIndexSilent(_config.ActiveProfileIndex);
            }
            _isLoadingUi = false;
            RebuildTrayProfilesMenu();
        }

        private void LoadActiveProfileToUi()
        {
            _isLoadingUi = true;
            CrosshairProfile p = _config.ActiveProfile;
            p.ClampAll();

            _cmbPresets.SetSelectedIndexSilent(p.PresetIndex);
            _slArmLength.SetSilent(p.ArmLength);
            _slThickness.SetSilent(p.Thickness);
            _slGap.SetSilent(p.Gap);
            _slOpacity.SetSilent(p.Opacity);
            _slRotation.SetSilent(p.RotationDeg);
            _tgSmoothAA.SetSilent(p.SmoothAA);
            _tgGlow.SetSilent(p.GlowEnabled);

            _tgCenterDot.SetSilent(p.CenterDot);
            _slDotSize.SetSilent(p.CenterDotSize);
            _tgCustomDotColor.SetSilent(p.UseCustomDotColor);
            _swDotColor.SwatchColor = p.GetDotColor();
            _lblDotHex.Text = p.GetDotHexColor();

            _tgOutline.SetSilent(p.Outline);
            _swOutlineColor.SwatchColor = p.GetOutlineColor();
            _lblOutlineHex.Text = p.GetOutlineHexColor();
            _slOutlineThick.SetSilent(p.OutlineThickness);
            _slOutlineOpacity.SetSilent(p.OutlineOpacity);

            _lblCustomPngName.Text = string.IsNullOrEmpty(p.CustomImagePath)
                ? "Nenhuma imagem selecionada"
                : Path.GetFileName(p.CustomImagePath);
            _slCustomPngScale.SetSilent(p.CustomImageScale);

            _cmbAdsMode.SetSelectedIndexSilent(p.AdsMode);
            _tgFireExpand.SetSilent(p.FireExpand);
            _slFireExpandPx.SetSilent(p.FireExpandPx);
            _slOffsetX.SetSilent(p.OffsetX);
            _slOffsetY.SetSilent(p.OffsetY);

            _txtHexColor.Text = p.GetHexColor();
            UpdateSwatchSelection();
            UpdateDotColorControlsState();
            UpdateOutlineControlsState();
            UpdateCoordLabel();
            UpdateStatusBadge();

            _isLoadingUi = false;
        }

        private void LoadGeneralSettingsToUi()
        {
            _isLoadingUi = true;
            if (_config.MonitorIndex >= 0 && _config.MonitorIndex < _cmbMonitors.ItemCount)
            {
                _cmbMonitors.SetSelectedIndexSilent(_config.MonitorIndex);
            }
            _hkToggle.Hotkey = _config.HotkeyToggle;
            _hkNextProfile.Hotkey = _config.HotkeyNextProfile;
            _hkCycleColor.Hotkey = _config.HotkeyCycleColor;
            _hkOpenEditor.Hotkey = _config.HotkeyOpenEditor;

            _tgExcludeCapture.SetSilent(_config.ExcludeFromCapture);
            _tgShowToastHud.SetSilent(_config.ShowToastHud);
            _tgStartWindows.SetSilent(_config.StartWithWindows);
            _tgStartMinimized.SetSilent(_config.StartMinimized);
            _isLoadingUi = false;
        }

        private void UpdateSwatchSelection()
        {
            if (_swatchPanels == null) return;
            Color cur = _config.ActiveProfile.GetColor();
            for (int i = 0; i < _swatchPanels.Length; i++)
            {
                Color sw = _swatchPanels[i].SwatchColor;
                _swatchPanels[i].Selected = (sw.R == cur.R && sw.G == cur.G && sw.B == cur.B);
            }
        }

        private void UpdateDotColorControlsState()
        {
            CrosshairProfile p = _config.ActiveProfile;
            bool hasDotUi = p.CenterDot || p.PresetIndex == 3 || p.PresetIndex == 4;
            _slDotSize.Enabled = hasDotUi;
            _tgCustomDotColor.Enabled = hasDotUi;
            bool customEnabled = hasDotUi && p.UseCustomDotColor;
            _swDotColor.Enabled = customEnabled;
            _btnPickDotColor.Enabled = customEnabled;
            _lblDotHex.ForeColor = customEnabled ? DarkPalette.TextPrimary : DarkPalette.TextMuted;
        }

        private void UpdateOutlineControlsState()
        {
            bool on = _config.ActiveProfile.Outline;
            _swOutlineColor.Enabled = on;
            _btnOutlineBlack.Enabled = on;
            _btnOutlineWhite.Enabled = on;
            _btnPickOutlineColor.Enabled = on;
            _slOutlineThick.Enabled = on;
            _slOutlineOpacity.Enabled = on;
            _lblOutlineHex.ForeColor = on ? DarkPalette.TextPrimary : DarkPalette.TextMuted;
        }

        private void UpdateStatusBadge()
        {
            if (_config.Visible)
            {
                _btnStatusBadge.Text = "● MIRA ATIVA";
                _btnStatusBadge.ButtonStyle = DarkButtonStyle.Primary;
            }
            else
            {
                _btnStatusBadge.Text = "○ MIRA OCULTA";
                _btnStatusBadge.ButtonStyle = DarkButtonStyle.Danger;
            }
        }

        private void UpdateCoordLabel()
        {
            CrosshairProfile p = _config.ActiveProfile;
            _lblCoordsSummary.Text = string.Format("Deslocamento: ({0}, {1}) px", p.OffsetX, p.OffsetY);
        }

        private void UpdateHotkeyStatusLabel()
        {
            if (_lblHotkeyStatus == null) return;
            if (_overlay == null || _overlay.FailedHotkeys == null || _overlay.FailedHotkeys.Count == 0)
            {
                _lblHotkeyStatus.ForeColor = DarkPalette.Accent;
                _lblHotkeyStatus.Text = "✓ Todos os atalhos globais registrados  •  Ajuste de 1 px in-game: Ctrl + Alt + Setas";
            }
            else
            {
                _lblHotkeyStatus.ForeColor = DarkPalette.Warning;
                _lblHotkeyStatus.Text = "⚠ Em uso por outro app: " + string.Join(", ", _overlay.FailedHotkeys.ToArray());
            }
        }

        private bool PickColorDialog(Color initial, out Color selected)
        {
            using (ColorDialog cd = new ColorDialog())
            {
                cd.FullOpen = true;
                cd.Color = initial;
                if (cd.ShowDialog(this) == DialogResult.OK)
                {
                    selected = cd.Color;
                    return true;
                }
            }
            selected = initial;
            return false;
        }

        private void PickCustomDotColor()
        {
            Color picked;
            if (PickColorDialog(_config.ActiveProfile.GetDotColor(), out picked))
            {
                _config.ActiveProfile.SetDotColor(picked);
                _config.ActiveProfile.UseCustomDotColor = true;
                _tgCustomDotColor.SetSilent(true);
                SaveNow();
                _swDotColor.SwatchColor = picked;
                _lblDotHex.Text = _config.ActiveProfile.GetDotHexColor();
                UpdateDotColorControlsState();
                OnProfileChanged(true);
            }
        }

        private void PickOutlineColor()
        {
            Color picked;
            if (PickColorDialog(_config.ActiveProfile.GetOutlineColor(), out picked))
            {
                ApplyOutlineColor(picked);
            }
        }

        private void ApplyOutlineColor(Color c)
        {
            _config.ActiveProfile.SetOutlineColor(c);
            _config.ActiveProfile.Outline = true;
            _tgOutline.SetSilent(true);
            SaveNow();
            _swOutlineColor.SwatchColor = c;
            _lblOutlineHex.Text = _config.ActiveProfile.GetOutlineHexColor();
            UpdateOutlineControlsState();
            OnProfileChanged(true);
        }

        private void ApplyHexFromBox()
        {
            string raw = (_txtHexColor.Text ?? "").Trim().TrimStart('#');
            if (raw.Length == 6)
            {
                int r, g, b;
                if (int.TryParse(raw.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out r) &&
                    int.TryParse(raw.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out g) &&
                    int.TryParse(raw.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b))
                {
                    _config.ActiveProfile.SetColor(Color.FromArgb(r, g, b));
                    SaveNow();
                    UpdateSwatchSelection();
                    OnProfileChanged(true);
                    return;
                }
            }
            _txtHexColor.Text = _config.ActiveProfile.GetHexColor();
        }

        private void NudgeFromEditor(int dx, int dy)
        {
            CrosshairProfile p = _config.ActiveProfile;
            p.OffsetX = CrosshairProfile.Clamp(p.OffsetX + dx, -200, 200);
            p.OffsetY = CrosshairProfile.Clamp(p.OffsetY + dy, -200, 200);
            ScheduleSave();
            _isLoadingUi = true;
            _slOffsetX.SetSilent(p.OffsetX);
            _slOffsetY.SetSilent(p.OffsetY);
            _isLoadingUi = false;
            UpdateCoordLabel();
            if (_overlay != null) _overlay.RefreshOverlay(false);
        }

        private void OnProfileChanged(bool rebuildBitmap)
        {
            RefreshPreviewAndTray();
            if (_overlay != null) _overlay.RefreshOverlay(rebuildBitmap);
        }

        private void RefreshPreviewAndTray()
        {
            if (_pbPreview != null) _pbPreview.Invalidate();
            UpdateTrayIconAndTooltip();
        }

        private void UpdateTrayIconAndTooltip()
        {
            if (_trayIcon == null) return;
            CrosshairProfile p = _config.ActiveProfile;
            string status = _config.Visible ? "Ativa" : "Oculta";
            string tip = string.Format("{0}: {1} ({2})", AppBranding.ShortName, p.Name, status);
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _trayIcon.Text = tip;

            using (Bitmap bmp = new Bitmap(16, 16, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    CrosshairProfile mini = p.Clone("mini");
                    mini.ArmLength = 5;
                    mini.Thickness = 1;
                    mini.Gap = 2;
                    mini.Opacity = 100;
                    mini.RotationDeg = 0;
                    mini.GlowEnabled = false;
                    if (mini.PresetIndex == 11) mini.PresetIndex = 0;
                    CrosshairRenderer.DrawCrosshair(g, 8f, 8f, mini, 0, false, false);
                }

                IntPtr hIcon = bmp.GetHicon();
                Icon newIcon = (Icon)Icon.FromHandle(hIcon).Clone();
                NativeMethods.DestroyIcon(hIcon);

                Icon oldIcon = _currentTrayIcon;
                _currentTrayIcon = newIcon;
                _trayIcon.Icon = newIcon;
                if (oldIcon != null) oldIcon.Dispose();
            }
        }

        private void OnPreviewPaint(object sender, PaintEventArgs e)
        {
            CrosshairProfile p = _config.ActiveProfile;
            int extraGap = (_previewFiring && p.FireExpand) ? p.FireExpandPx : 0;
            bool adsMicro = (_previewAds && p.AdsMode == 3);
            bool adsHide = (_previewAds && (p.AdsMode == 1 || p.AdsMode == 2));

            Rectangle bounds = new Rectangle(0, 0, _pbPreview.Width, _pbPreview.Height);
            if (adsHide)
            {
                CrosshairProfile hiddenClone = p.Clone("hidden");
                hiddenClone.Opacity = 15;
                CrosshairRenderer.DrawPreview(e.Graphics, bounds, hiddenClone, _previewBgMode, _previewZoom3x, extraGap, false);
                using (Font f = new Font("Segoe UI", 8.25f, FontStyle.Bold))
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(200, DarkPalette.Warning)))
                {
                    e.Graphics.DrawString("ADS ativo: mira oculta no jogo", f, tb, 10, bounds.Height - 24);
                }
            }
            else
            {
                CrosshairRenderer.DrawPreview(e.Graphics, bounds, p, _previewBgMode, _previewZoom3x, extraGap, adsMicro);
            }

            using (Pen borderPen = new Pen(DarkPalette.Border, 1f))
            {
                e.Graphics.DrawRectangle(borderPen, 0, 0, _pbPreview.Width - 1, _pbPreview.Height - 1);
            }
        }

        private void ShowHudToast(string title, string detail, Color accent)
        {
            if (_toast != null && _config.ShowToastHud)
            {
                _toast.ShowToast(title, detail, accent);
            }
        }

        private void ToggleVisibility(bool fromHotkey)
        {
            _config.Visible = !_config.Visible;
            SaveNow();
            UpdateStatusBadge();
            UpdateTrayIconAndTooltip();
            if (_overlay != null) _overlay.RefreshOverlay(true);
            if (fromHotkey)
            {
                ShowHudToast(
                    _config.Visible ? "Mira Ativada" : "Mira Oculta",
                    "Perfil: " + _config.ActiveProfile.Name,
                    _config.Visible ? DarkPalette.Accent : DarkPalette.Danger);
            }
        }

        private void NextProfile(bool fromHotkey)
        {
            if (_config.Profiles.Count <= 1) return;
            _config.ActiveProfileIndex = (_config.ActiveProfileIndex + 1) % _config.Profiles.Count;
            SaveNow();
            LoadProfileList();
            LoadActiveProfileToUi();
            OnProfileChanged(true);
            if (fromHotkey)
            {
                CrosshairProfile p = _config.ActiveProfile;
                ShowHudToast("Perfil: " + p.Name, CrosshairCatalog.PresetNames[p.PresetIndex], p.GetColor());
            }
        }

        private void CycleQuickColor(bool fromHotkey)
        {
            CrosshairProfile p = _config.ActiveProfile;
            Color current = p.GetColor();
            int nextIdx = 0;
            for (int i = 0; i < CrosshairCatalog.QuickPalette.Length; i++)
            {
                Color c = CrosshairCatalog.QuickPalette[i];
                if (c.R == current.R && c.G == current.G && c.B == current.B)
                {
                    nextIdx = (i + 1) % CrosshairCatalog.QuickPalette.Length;
                    break;
                }
            }
            p.SetColor(CrosshairCatalog.QuickPalette[nextIdx]);
            SaveNow();
            _txtHexColor.Text = p.GetHexColor();
            UpdateSwatchSelection();
            OnProfileChanged(true);
            if (fromHotkey)
            {
                ShowHudToast("Cor alterada: " + p.GetHexColor(), "Perfil: " + p.Name, p.GetColor());
            }
        }

        private void SaveAndReloadHotkeys()
        {
            SaveNow();
            if (_overlay != null) _overlay.ReloadHotkeys();
            UpdateHotkeyStatusLabel();
        }

        private void OnOpenShareDialogClick(object sender, EventArgs e)
        {
            FlushSave();
            using (ShareCodeDialog dlg = new ShareCodeDialog(_config.ActiveProfile))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.ImportedProfile != null)
                {
                    CrosshairProfile imported = dlg.ImportedProfile;
                    if (dlg.ApplyToCurrentProfile)
                    {
                        string keepName = _config.ActiveProfile.Name;
                        imported.Name = keepName;
                        _config.Profiles[_config.ActiveProfileIndex] = imported;
                    }
                    else
                    {
                        _config.Profiles.Add(imported);
                        _config.ActiveProfileIndex = _config.Profiles.Count - 1;
                    }
                    SaveNow();
                    LoadProfileList();
                    LoadActiveProfileToUi();
                    OnProfileChanged(true);
                    ShowHudToast("Mira importada!", imported.Name, imported.GetColor());
                }
            }
        }

        private void OnRestoreDefaultsClick(object sender, EventArgs e)
        {
            DialogResult res = MessageBox.Show(
                this,
                "Isso vai restaurar os 4 perfis padrão (DayZ Tático, CS2 / Valorant, Sniper Dot e Holo CQB). Deseja continuar?",
                AppBranding.AppName,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (res != DialogResult.Yes) return;

            _config.Profiles = AppConfig.CreateDefaultProfiles();
            _config.ActiveProfileIndex = 0;
            SaveNow();
            LoadProfileList();
            LoadActiveProfileToUi();
            OnProfileChanged(true);
        }

        private void OnNewProfileClick(object sender, EventArgs e)
        {
            string name = PromptInput("Novo Perfil", "Nome do novo perfil:", "Perfil " + (_config.Profiles.Count + 1));
            if (string.IsNullOrEmpty(name)) return;
            CrosshairProfile np = new CrosshairProfile();
            np.Name = name;
            _config.Profiles.Add(np);
            _config.ActiveProfileIndex = _config.Profiles.Count - 1;
            SaveNow();
            LoadProfileList();
            LoadActiveProfileToUi();
            OnProfileChanged(true);
        }

        private void OnDuplicateProfileClick(object sender, EventArgs e)
        {
            CrosshairProfile curr = _config.ActiveProfile;
            string name = PromptInput("Duplicar Perfil", "Nome da cópia:", curr.Name + " (Cópia)");
            if (string.IsNullOrEmpty(name)) return;
            CrosshairProfile copy = curr.Clone(name);
            _config.Profiles.Add(copy);
            _config.ActiveProfileIndex = _config.Profiles.Count - 1;
            SaveNow();
            LoadProfileList();
            LoadActiveProfileToUi();
            OnProfileChanged(true);
        }

        private void OnRenameProfileClick(object sender, EventArgs e)
        {
            CrosshairProfile curr = _config.ActiveProfile;
            string name = PromptInput("Renomear Perfil", "Novo nome do perfil:", curr.Name);
            if (string.IsNullOrEmpty(name)) return;
            curr.Name = name;
            SaveNow();
            LoadProfileList();
            UpdateTrayIconAndTooltip();
        }

        private void OnDeleteProfileClick(object sender, EventArgs e)
        {
            if (_config.Profiles.Count <= 1)
            {
                MessageBox.Show(this, "Você precisa manter pelo menos 1 perfil.", AppBranding.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _config.Profiles.RemoveAt(_config.ActiveProfileIndex);
            if (_config.ActiveProfileIndex >= _config.Profiles.Count)
            {
                _config.ActiveProfileIndex = _config.Profiles.Count - 1;
            }
            SaveNow();
            LoadProfileList();
            LoadActiveProfileToUi();
            OnProfileChanged(true);
        }

        private string PromptInput(string title, string prompt, string defaultVal)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = title;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(340, 134);
                dlg.BackColor = DarkPalette.BgWindow;
                dlg.ForeColor = DarkPalette.TextPrimary;
                dlg.Load += delegate { NativeMethods.EnableImmersiveDarkTitleBar(dlg.Handle); };

                Label lbl = new Label();
                lbl.Text = prompt;
                lbl.Location = new Point(14, 14);
                lbl.Size = new Size(310, 20);
                dlg.Controls.Add(lbl);

                DarkTextBox tb = new DarkTextBox();
                tb.Text = defaultVal;
                tb.Location = new Point(14, 40);
                tb.Size = new Size(310, 28);
                dlg.Controls.Add(tb);

                DarkButton ok = new DarkButton();
                ok.Text = "Confirmar";
                ok.ButtonStyle = DarkButtonStyle.Primary;
                ok.Location = new Point(14, 84);
                ok.Size = new Size(150, 32);
                ok.Click += delegate { dlg.DialogResult = DialogResult.OK; dlg.Close(); };
                dlg.Controls.Add(ok);

                DarkButton cancel = new DarkButton();
                cancel.Text = "Cancelar";
                cancel.Location = new Point(174, 84);
                cancel.Size = new Size(150, 32);
                cancel.Click += delegate { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };
                dlg.Controls.Add(cancel);

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    return (tb.Text ?? "").Trim();
                }
                return null;
            }
        }

        public void ShowEditor()
        {
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        private void ToggleEditorWindow()
        {
            if (Visible) Hide();
            else ShowEditor();
        }

        private void ExitApplication()
        {
            _forceExit = true;
            FlushSave();
            if (_trayIcon != null) _trayIcon.Visible = false;
            if (_toast != null && !_toast.IsDisposed) _toast.Close();
            if (_overlay != null && !_overlay.IsDisposed) _overlay.Close();
            Close();
            Application.Exit();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_forceExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                FlushSave();
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                FlushSave();
                _updateTimer.Dispose();
                if (_saveDebounceTimer != null)
                {
                    _saveDebounceTimer.Stop();
                    _saveDebounceTimer.Dispose();
                }
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
                if (_currentTrayIcon != null)
                {
                    _currentTrayIcon.Dispose();
                    _currentTrayIcon = null;
                }
            }
            base.Dispose(disposing);
            if (disposing) _wallpaper.Dispose();
        }
    }
}
