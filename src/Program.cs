using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace NOXCrosshairPro
{
    internal static class Program
    {
        private static void EnableDpiAwareness()
        {
            try
            {
                if (NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4)))
                {
                    return;
                }
            }
            catch
            {
            }

            try
            {
                NativeMethods.SetProcessDPIAware();
            }
            catch
            {
            }
        }

        private static int RunSelfTest(string[] args)
        {
            string outDir = args.Length >= 2 ? args[1] : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "verify");
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            // 1. Teste de codigo de compartilhamento NOX3-...
            CrosshairProfile srcProf = new CrosshairProfile();
            srcProf.Name = "Teste Competitivo";
            srcProf.PresetIndex = 3;
            srcProf.ColorR = 0; srcProf.ColorG = 240; srcProf.ColorB = 255;
            srcProf.Opacity = 92;
            srcProf.ArmLength = 8;
            srcProf.Thickness = 2;
            srcProf.Gap = 4;
            srcProf.CenterDot = true;
            srcProf.CenterDotSize = 3;
            srcProf.UseCustomDotColor = true;
            srcProf.DotColorR = 255; srcProf.DotColorG = 45; srcProf.DotColorB = 45;
            srcProf.Outline = true;
            srcProf.OutlineColorR = 255; srcProf.OutlineColorG = 255; srcProf.OutlineColorB = 255;
            srcProf.OutlineOpacity = 80;
            srcProf.GlowEnabled = true;
            srcProf.FireExpand = true;
            srcProf.FireExpandPx = 5;

            string code = CrosshairShareCode.Export(srcProf);
            CrosshairProfile decoded;
            string err;
            bool okImport = CrosshairShareCode.TryImport(code, out decoded, out err);
            bool okShort = code.StartsWith("NOX-") && code.Length <= 32;
            bool okMatch = okImport && okShort &&
                           decoded.PresetIndex == srcProf.PresetIndex &&
                           decoded.ColorR == srcProf.ColorR &&
                           decoded.ColorG == srcProf.ColorG &&
                           decoded.ColorB == srcProf.ColorB &&
                           decoded.Opacity == srcProf.Opacity &&
                           decoded.ArmLength == srcProf.ArmLength &&
                           decoded.Thickness == srcProf.Thickness &&
                           decoded.Gap == srcProf.Gap &&
                           decoded.CenterDot == srcProf.CenterDot &&
                           decoded.CenterDotSize == srcProf.CenterDotSize &&
                           decoded.UseCustomDotColor == true &&
                           decoded.DotColorR == srcProf.DotColorR &&
                           decoded.DotColorG == srcProf.DotColorG &&
                           decoded.DotColorB == srcProf.DotColorB &&
                           decoded.Outline == srcProf.Outline &&
                           decoded.OutlineThickness == srcProf.OutlineThickness &&
                           decoded.OutlineOpacity == srcProf.OutlineOpacity &&
                           decoded.OutlineColorR == srcProf.OutlineColorR &&
                           decoded.OutlineColorG == srcProf.OutlineColorG &&
                           decoded.OutlineColorB == srcProf.OutlineColorB &&
                           decoded.GlowEnabled == true &&
                           decoded.AdsMode == srcProf.AdsMode &&
                           decoded.FireExpand == true &&
                           decoded.FireExpandPx == srcProf.FireExpandPx &&
                           decoded.RotationDeg == srcProf.RotationDeg;

            CrosshairProfile badProf;
            string badErr;
            bool okRejectBad = !CrosshairShareCode.TryImport(code.Substring(0, code.Length - 3) + "XYZ", out badProf, out badErr);

            Console.WriteLine("SHARECODE_SAMPLE=" + code);
            Console.WriteLine("TEST_SHARECODE=" + (okMatch && okRejectBad ? "PASS" : "FAIL"));
            if (!okMatch || !okRejectBad) return 2;

            // 2. Teste de renderizacao dos 12 presets (com cor separada do ponto, contorno colorido e glow)
            string syntheticPng = Path.Combine(outDir, "synthetic_custom.png");
            using (Bitmap customBmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(customBmp))
                {
                    g.Clear(Color.Transparent);
                    using (Pen p = new Pen(Color.Cyan, 2f))
                    {
                        g.DrawEllipse(p, 4, 4, 24, 24);
                        g.DrawLine(p, 16, 2, 16, 10);
                        g.DrawLine(p, 16, 22, 16, 30);
                        g.DrawLine(p, 2, 16, 10, 16);
                        g.DrawLine(p, 22, 16, 30, 16);
                    }
                }
                customBmp.Save(syntheticPng, ImageFormat.Png);
            }

            int gridW = 920;
            int gridH = 540;
            using (Bitmap grid = new Bitmap(gridW, gridH, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(grid))
                {
                    g.Clear(DarkPalette.BgWindow);
                    using (Font titleFont = new Font("Segoe UI", 13f, FontStyle.Bold))
                    using (Font cardFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                    using (SolidBrush white = new SolidBrush(Color.White))
                    using (SolidBrush cardBg = new SolidBrush(DarkPalette.BgCard))
                    using (Pen cardBorder = new Pen(DarkPalette.Border, 1f))
                    {
                        g.DrawString(AppBranding.AppName + " v" + AppBranding.Version + " — 12 Presets (Ponto/Contorno/Glow)", titleFont, white, 16, 12);

                        int cols = 4;
                        int cardW = 216;
                        int cardH = 152;
                        int gap = 10;
                        for (int idx = 0; idx < CrosshairCatalog.PresetNames.Length; idx++)
                        {
                            int col = idx % cols;
                            int row = idx / cols;
                            int x0 = 16 + col * (cardW + gap);
                            int y0 = 48 + row * (cardH + gap);

                            g.FillRectangle(cardBg, x0, y0, cardW, cardH);
                            g.DrawRectangle(cardBorder, x0, y0, cardW, cardH);
                            g.DrawString(CrosshairCatalog.PresetNames[idx], cardFont, white, x0 + 8, y0 + 6);

                            CrosshairProfile prof = new CrosshairProfile();
                            prof.PresetIndex = idx;
                            prof.Opacity = 100;
                            prof.RotationDeg = (idx == 8) ? 15 : 0;
                            prof.UseCustomDotColor = (idx % 2 == 0);
                            prof.DotColorR = 255; prof.DotColorG = 45; prof.DotColorB = 45;
                            prof.GlowEnabled = (idx % 3 == 0);
                            if (idx == 6)
                            {
                                prof.OutlineColorR = 255; prof.OutlineColorG = 255; prof.OutlineColorB = 255;
                            }
                            prof.CustomImagePath = syntheticPng;

                            Rectangle prevRect = new Rectangle(x0 + 8, y0 + 28, cardW - 16, cardH - 36);
                            CrosshairRenderer.DrawPreview(g, prevRect, prof, idx % 4, false, 0, false);
                        }
                    }
                }
                grid.Save(Path.Combine(outDir, "presets_grid.png"), ImageFormat.Png);
            }

            // 2b. Comparacao 2x2 dos 4 fundos de preview com a mesma mira
            string[] bgTitles = new string[] { "Noite", "Céu", "Floresta", "Militar" };
            using (Bitmap cmp = new Bitmap(600, 460, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(cmp))
                using (Font tf = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (SolidBrush white = new SolidBrush(Color.White))
                using (Pen border = new Pen(DarkPalette.Border, 1f))
                {
                    g.Clear(DarkPalette.BgWindow);
                    for (int bgIdx = 0; bgIdx < 4; bgIdx++)
                    {
                        int col = bgIdx % 2;
                        int row = bgIdx / 2;
                        int x0 = 16 + col * 288;
                        int y0 = 14 + row * 222;
                        g.DrawString(bgTitles[bgIdx], tf, white, x0, y0);
                        Rectangle r = new Rectangle(x0, y0 + 22, 272, 186);
                        CrosshairRenderer.DrawPreview(g, r, srcProf, bgIdx, false, 0, false);
                        g.DrawRectangle(border, r);
                    }
                }
                cmp.Save(Path.Combine(outDir, "preview_bgs_compare.png"), ImageFormat.Png);
            }

            // 3. Captura visual das 3 abas do EditorForm + ShareCodeDialog
            AppConfig cfg = new AppConfig();
            using (OverlayForm overlay = new OverlayForm(cfg))
            using (ToastForm toast = new ToastForm(cfg))
            using (EditorForm editor = new EditorForm(cfg, overlay, toast))
            {
                editor.ShowInTaskbar = false;
                editor.Show();
                for (int tab = 0; tab < 3; tab++)
                {
                    editor.SelectTabForTest(tab);
                    Application.DoEvents();
                    using (Bitmap edBmp = new Bitmap(editor.Width, editor.Height, PixelFormat.Format32bppArgb))
                    {
                        editor.DrawToBitmap(edBmp, new Rectangle(0, 0, editor.Width, editor.Height));
                        edBmp.Save(Path.Combine(outDir, "editor_tab" + tab.ToString() + ".png"), ImageFormat.Png);
                    }
                }
                editor.Hide();
            }

            using (ShareCodeDialog dlg = new ShareCodeDialog(srcProf))
            {
                dlg.ShowInTaskbar = false;
                dlg.Show();
                dlg.SetImportInputForTest(code);
                Application.DoEvents();
                using (Bitmap shBmp = new Bitmap(dlg.Width, dlg.Height, PixelFormat.Format32bppArgb))
                {
                    dlg.DrawToBitmap(shBmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
                    shBmp.Save(Path.Combine(outDir, "share_dialog.png"), ImageFormat.Png);
                }
                dlg.Hide();
            }

            Console.WriteLine("TEST_RENDER_PRESETS=PASS");
            return 0;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--apply-update")
                return ReleaseUpdater.InstallFromHelper(Application.ExecutablePath, args);

            EnableDpiAwareness();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args != null && args.Length >= 1 && args[0] == "--selftest")
            {
                return RunSelfTest(args);
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, AppBranding.MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    return 0;
                }

                AppConfig config = AppConfig.Load();
                if (config.StartWithWindows && string.Equals(Path.GetFileName(Application.ExecutablePath),
                    ReleaseUpdater.AppFileName, StringComparison.OrdinalIgnoreCase))
                    AppConfig.ApplyStartWithWindows(true);
                using (OverlayForm overlay = new OverlayForm(config))
                using (ToastForm toast = new ToastForm(config))
                using (EditorForm editor = new EditorForm(config, overlay, toast))
                {
                    overlay.Show();
                    if (!config.Visible)
                    {
                        overlay.Hide();
                    }

                    if (config.StartMinimized)
                    {
                        editor.WindowState = FormWindowState.Minimized;
                        editor.ShowInTaskbar = false;
                        editor.Show();
                        editor.Hide();
                        editor.ShowInTaskbar = true;
                        editor.WindowState = FormWindowState.Normal;
                    }
                    else
                    {
                        editor.Show();
                    }

                    editor.StartUpdateChecks();
                    Application.Run();
                    if (editor.InstallUpdateOnExit)
                        ReleaseUpdater.StartPendingInstall(Application.ExecutablePath);
                }
            }
            return 0;
        }
    }
}
