using System;
using System.Drawing;
using System.Windows.Forms;

namespace NOXCrosshairPro
{
    internal sealed class ShareCodeDialog : Form
    {
        private readonly CrosshairProfile _currentProfile;
        private readonly DarkTextBox _txtExport;
        private readonly DarkButton _btnCopy;
        private readonly DarkTextBox _txtImport;
        private readonly PictureBox _pbImportPreview;
        private readonly Label _lblImportStatus;
        private readonly DarkButton _btnCreateNew;
        private readonly DarkButton _btnApplyCurrent;
        private readonly Timer _copyFeedbackTimer;

        private CrosshairProfile _parsedProfile;

        public CrosshairProfile ImportedProfile
        {
            get { return _parsedProfile; }
        }

        public bool ApplyToCurrentProfile { get; private set; }

        public ShareCodeDialog(CrosshairProfile currentProfile)
        {
            _currentProfile = currentProfile;

            Text = "Compartilhar & Importar Mira — " + AppBranding.AppName;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 444);
            BackColor = DarkPalette.BgWindow;
            ForeColor = DarkPalette.TextPrimary;
            Font = new Font("Segoe UI", 9f);
            Load += delegate { NativeMethods.EnableImmersiveDarkTitleBar(Handle); };

            _copyFeedbackTimer = new Timer();
            _copyFeedbackTimer.Interval = 2000;
            _copyFeedbackTimer.Tick += delegate
            {
                _copyFeedbackTimer.Stop();
                _btnCopy.Text = "Copiar Código";
            };

            // Card Exportar
            DarkCardPanel exportCard = new DarkCardPanel();
            exportCard.Location = new Point(16, 16);
            exportCard.Size = new Size(528, 126);
            Controls.Add(exportCard);

            Label lblExpTitle = new Label();
            lblExpTitle.Text = "COMPARTILHAR MIRA ATUAL (" + (_currentProfile != null ? _currentProfile.Name : "Perfil") + ")";
            lblExpTitle.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            lblExpTitle.ForeColor = DarkPalette.TextMuted;
            lblExpTitle.Location = new Point(16, 14);
            lblExpTitle.Size = new Size(490, 18);
            exportCard.Controls.Add(lblExpTitle);

            Label lblExpHint = new Label();
            lblExpHint.Text = "Envie este código no Discord ou WhatsApp para compartilhar sua mira:";
            lblExpHint.ForeColor = DarkPalette.TextPrimary;
            lblExpHint.Location = new Point(16, 36);
            lblExpHint.Size = new Size(496, 20);
            exportCard.Controls.Add(lblExpHint);

            _txtExport = new DarkTextBox();
            _txtExport.Location = new Point(16, 66);
            _txtExport.Size = new Size(368, 32);
            _txtExport.TextFont = new Font("Consolas", 9.5f, FontStyle.Bold);
            _txtExport.ReadOnly = true;
            _txtExport.TabStop = false;
            _txtExport.Text = CrosshairShareCode.Export(_currentProfile);
            exportCard.Controls.Add(_txtExport);

            _btnCopy = new DarkButton();
            _btnCopy.Text = "Copiar Código";
            _btnCopy.ButtonStyle = DarkButtonStyle.Primary;
            _btnCopy.Location = new Point(394, 65);
            _btnCopy.Size = new Size(118, 34);
            _btnCopy.Click += delegate
            {
                if (!string.IsNullOrEmpty(_txtExport.Text))
                {
                    Clipboard.SetText(_txtExport.Text);
                    _txtExport.SelectAllText();
                    _btnCopy.Text = "✓ Copiado!";
                    _copyFeedbackTimer.Stop();
                    _copyFeedbackTimer.Start();
                }
            };
            exportCard.Controls.Add(_btnCopy);

            Load += delegate { ActiveControl = _btnCopy; };

            // Card Importar
            DarkCardPanel importCard = new DarkCardPanel();
            importCard.Location = new Point(16, 156);
            importCard.Size = new Size(528, 224);
            Controls.Add(importCard);

            Label lblImpTitle = new Label();
            lblImpTitle.Text = "IMPORTAR MIRA POR CÓDIGO";
            lblImpTitle.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            lblImpTitle.ForeColor = DarkPalette.TextMuted;
            lblImpTitle.Location = new Point(16, 14);
            lblImpTitle.Size = new Size(490, 18);
            importCard.Controls.Add(lblImpTitle);

            _txtImport = new DarkTextBox();
            _txtImport.Location = new Point(16, 40);
            _txtImport.Size = new Size(402, 32);
            _txtImport.TextFont = new Font("Consolas", 9.5f, FontStyle.Regular);
            _txtImport.TextChanged += delegate { ValidateImportCode(); };
            importCard.Controls.Add(_txtImport);

            DarkButton btnPaste = new DarkButton();
            btnPaste.Text = "Colar";
            btnPaste.Location = new Point(428, 39);
            btnPaste.Size = new Size(84, 34);
            btnPaste.Click += delegate
            {
                try
                {
                    if (Clipboard.ContainsText())
                    {
                        _txtImport.Text = Clipboard.GetText().Trim();
                    }
                }
                catch
                {
                }
            };
            importCard.Controls.Add(btnPaste);

            _pbImportPreview = new PictureBox();
            _pbImportPreview.Location = new Point(16, 86);
            _pbImportPreview.Size = new Size(138, 118);
            _pbImportPreview.Paint += OnImportPreviewPaint;
            importCard.Controls.Add(_pbImportPreview);

            _lblImportStatus = new Label();
            _lblImportStatus.Text = "Cole um código NOX-... acima para visualizar o preview antes de importar.";
            _lblImportStatus.ForeColor = DarkPalette.TextMuted;
            _lblImportStatus.Location = new Point(168, 92);
            _lblImportStatus.Size = new Size(344, 58);
            importCard.Controls.Add(_lblImportStatus);

            _btnCreateNew = new DarkButton();
            _btnCreateNew.Text = "Criar Novo Perfil";
            _btnCreateNew.ButtonStyle = DarkButtonStyle.Primary;
            _btnCreateNew.Location = new Point(168, 166);
            _btnCreateNew.Size = new Size(166, 36);
            _btnCreateNew.Enabled = false;
            _btnCreateNew.Click += delegate
            {
                if (_parsedProfile == null) return;
                ApplyToCurrentProfile = false;
                DialogResult = DialogResult.OK;
                Close();
            };
            importCard.Controls.Add(_btnCreateNew);

            _btnApplyCurrent = new DarkButton();
            _btnApplyCurrent.Text = "Aplicar no Atual";
            _btnApplyCurrent.Location = new Point(346, 166);
            _btnApplyCurrent.Size = new Size(166, 36);
            _btnApplyCurrent.Enabled = false;
            _btnApplyCurrent.Click += delegate
            {
                if (_parsedProfile == null) return;
                ApplyToCurrentProfile = true;
                DialogResult = DialogResult.OK;
                Close();
            };
            importCard.Controls.Add(_btnApplyCurrent);

            DarkButton btnClose = new DarkButton();
            btnClose.Text = "Fechar";
            btnClose.Location = new Point(424, 394);
            btnClose.Size = new Size(120, 34);
            btnClose.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnClose);
        }

        public void SetImportInputForTest(string code)
        {
            _txtImport.Text = code ?? "";
            ValidateImportCode();
        }

        private void ValidateImportCode()
        {
            string raw = _txtImport.Text;
            if (string.IsNullOrEmpty((raw ?? "").Trim()))
            {
                _parsedProfile = null;
                _lblImportStatus.ForeColor = DarkPalette.TextMuted;
                _lblImportStatus.Text = "Cole um código NOX-... acima para visualizar o preview antes de importar.";
                _btnCreateNew.Enabled = false;
                _btnApplyCurrent.Enabled = false;
                _pbImportPreview.Invalidate();
                return;
            }

            CrosshairProfile prof;
            string err;
            if (CrosshairShareCode.TryImport(raw, out prof, out err))
            {
                _parsedProfile = prof;
                _lblImportStatus.ForeColor = DarkPalette.Accent;
                _lblImportStatus.Text = string.Format(
                    "✓ Mira válida!\r\nEstilo: {0}\r\nCor: {1}  |  Opacidade: {2}%",
                    CrosshairCatalog.PresetNames[prof.PresetIndex],
                    prof.GetHexColor(),
                    prof.Opacity);
                _btnCreateNew.Enabled = true;
                _btnApplyCurrent.Enabled = true;
            }
            else
            {
                _parsedProfile = null;
                _lblImportStatus.ForeColor = DarkPalette.DangerHover;
                _lblImportStatus.Text = "✗ " + err;
                _btnCreateNew.Enabled = false;
                _btnApplyCurrent.Enabled = false;
            }
            _pbImportPreview.Invalidate();
        }

        private void OnImportPreviewPaint(object sender, PaintEventArgs e)
        {
            Rectangle rect = new Rectangle(0, 0, _pbImportPreview.Width, _pbImportPreview.Height);
            if (_parsedProfile != null)
            {
                CrosshairRenderer.DrawPreview(e.Graphics, rect, _parsedProfile, 0, false, 0, false);
            }
            else
            {
                e.Graphics.Clear(DarkPalette.BgInput);
                using (Font f = new Font("Segoe UI", 8.25f))
                using (SolidBrush tb = new SolidBrush(DarkPalette.TextMuted))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    e.Graphics.DrawString("Sem preview", f, tb, rect, sf);
                }
            }

            using (Pen border = new Pen(DarkPalette.Border, 1f))
            {
                e.Graphics.DrawRectangle(border, 0, 0, _pbImportPreview.Width - 1, _pbImportPreview.Height - 1);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _copyFeedbackTimer != null)
            {
                _copyFeedbackTimer.Stop();
                _copyFeedbackTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
