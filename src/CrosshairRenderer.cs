using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace NOXCrosshairPro
{
    internal static class CrosshairRenderer
    {
        public const int OverlayCanvasSize = 256;
        private static readonly object ImageCacheLock = new object();
        private static readonly Dictionary<string, Bitmap> CustomImageCache = new Dictionary<string, Bitmap>();
        private static readonly object PreviewBgLock = new object();
        private static readonly Bitmap[] PreviewBgCache = new Bitmap[4];
        private static bool _previewBgLoaded = false;

        private static readonly string[] PreviewBgResourceNames = new string[]
        {
            "NOXCrosshairPro.preview_night.jpg",
            "NOXCrosshairPro.preview_sky.jpg",
            "NOXCrosshairPro.preview_forest.jpg",
            "NOXCrosshairPro.preview_urban.jpg"
        };

        private static Bitmap GetPreviewBackgroundImage(int bgMode)
        {
            if (bgMode < 0 || bgMode >= PreviewBgCache.Length) return null;

            lock (PreviewBgLock)
            {
                if (!_previewBgLoaded)
                {
                    _previewBgLoaded = true;
                    Assembly asm = Assembly.GetExecutingAssembly();
                    for (int i = 0; i < PreviewBgResourceNames.Length; i++)
                    {
                        try
                        {
                            using (Stream s = asm.GetManifestResourceStream(PreviewBgResourceNames[i]))
                            {
                                if (s != null)
                                {
                                    using (Image raw = Image.FromStream(s))
                                    {
                                        Bitmap copy = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppPArgb);
                                        using (Graphics g = Graphics.FromImage(copy))
                                        {
                                            g.DrawImage(raw, 0, 0, raw.Width, raw.Height);
                                        }
                                        PreviewBgCache[i] = copy;
                                    }
                                }
                            }
                        }
                        catch
                        {
                        }
                    }
                }
                return PreviewBgCache[bgMode];
            }
        }

        public static void ClearImageCache()
        {
            lock (ImageCacheLock)
            {
                foreach (KeyValuePair<string, Bitmap> kv in CustomImageCache)
                {
                    if (kv.Value != null) kv.Value.Dispose();
                }
                CustomImageCache.Clear();
            }
        }

        private static Bitmap LoadCachedImage(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return null;
            }

            lock (ImageCacheLock)
            {
                Bitmap cached;
                if (CustomImageCache.TryGetValue(path, out cached))
                {
                    return cached;
                }

                try
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    using (MemoryStream ms = new MemoryStream(bytes))
                    using (Image raw = Image.FromStream(ms))
                    {
                        Bitmap copy = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppPArgb);
                        using (Graphics g = Graphics.FromImage(copy))
                        {
                            g.DrawImage(raw, 0, 0, raw.Width, raw.Height);
                        }
                        CustomImageCache[path] = copy;
                        return copy;
                    }
                }
                catch
                {
                    return null;
                }
            }
        }

        public static Bitmap RenderOverlayBitmap(CrosshairProfile profile, int extraGap, bool adsMicroDotOverride)
        {
            Bitmap bmp = new Bitmap(OverlayCanvasSize, OverlayCanvasSize, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                float center = OverlayCanvasSize * 0.5f;
                DrawCrosshair(g, center, center, profile, extraGap, adsMicroDotOverride, false);
            }
            return bmp;
        }

        public static void DrawPreview(Graphics targetG, Rectangle bounds, CrosshairProfile profile, int bgMode, bool zoom3x, int extraGap, bool adsMicroDotOverride)
        {
            DrawPreviewBackground(targetG, bounds, bgMode);

            if (zoom3x)
            {
                int srcSize = 68;
                using (Bitmap sample = new Bitmap(srcSize, srcSize, PixelFormat.Format32bppPArgb))
                {
                    using (Graphics sg = Graphics.FromImage(sample))
                    {
                        sg.Clear(Color.Transparent);
                        DrawCrosshair(sg, srcSize * 0.5f, srcSize * 0.5f, profile, extraGap, adsMicroDotOverride, true);
                    }
                    int drawSize = srcSize * 3;
                    int dx = bounds.X + (bounds.Width - drawSize) / 2;
                    int dy = bounds.Y + (bounds.Height - drawSize) / 2;

                    GraphicsState st = targetG.Save();
                    targetG.SetClip(bounds);
                    targetG.InterpolationMode = InterpolationMode.NearestNeighbor;
                    targetG.PixelOffsetMode = PixelOffsetMode.Half;
                    targetG.DrawImage(sample, new Rectangle(dx, dy, drawSize, drawSize));
                    targetG.Restore(st);
                }
            }
            else
            {
                GraphicsState st = targetG.Save();
                targetG.SetClip(bounds);
                float cx = bounds.X + bounds.Width * 0.5f;
                float cy = bounds.Y + bounds.Height * 0.5f;
                DrawCrosshair(targetG, cx, cy, profile, extraGap, adsMicroDotOverride, true);
                targetG.Restore(st);
            }
        }

        private static void DrawPreviewBackground(Graphics g, Rectangle bounds, int bgMode)
        {
            Bitmap bgPhoto = GetPreviewBackgroundImage(bgMode);
            if (bgPhoto != null)
            {
                GraphicsState st = g.Save();
                g.SetClip(bounds);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                double scale = Math.Max((double)bounds.Width / bgPhoto.Width, (double)bounds.Height / bgPhoto.Height);
                int srcW = Math.Max(1, (int)Math.Round(bounds.Width / scale));
                int srcH = Math.Max(1, (int)Math.Round(bounds.Height / scale));
                int srcX = Math.Max(0, (bgPhoto.Width - srcW) / 2);
                int srcY = Math.Max(0, (bgPhoto.Height - srcH) / 2);

                g.DrawImage(bgPhoto, bounds, new Rectangle(srcX, srcY, srcW, srcH), GraphicsUnit.Pixel);
                g.Restore(st);
            }
            else if (bgMode == 0) // Noite fallback
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(bounds, Color.FromArgb(14, 18, 24), Color.FromArgb(24, 30, 40), 90f))
                {
                    g.FillRectangle(bg, bounds);
                }
            }
            else if (bgMode == 1) // Ceu claro fallback
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(bounds, Color.FromArgb(165, 195, 224), Color.FromArgb(222, 232, 240), 90f))
                {
                    g.FillRectangle(bg, bounds);
                }
            }
            else if (bgMode == 2) // Floresta DayZ fallback
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(bounds, Color.FromArgb(35, 52, 32), Color.FromArgb(62, 82, 50), 90f))
                {
                    g.FillRectangle(bg, bounds);
                }
                using (SolidBrush treeBrush = new SolidBrush(Color.FromArgb(45, 22, 32, 20)))
                {
                    g.FillRectangle(treeBrush, bounds.X + 20, bounds.Y, 26, bounds.Height);
                    g.FillRectangle(treeBrush, bounds.X + bounds.Width - 55, bounds.Y, 32, bounds.Height);
                }
            }
            else // Grade Xadrez
            {
                int tile = 14;
                using (SolidBrush b1 = new SolidBrush(Color.FromArgb(34, 40, 48)))
                using (SolidBrush b2 = new SolidBrush(Color.FromArgb(48, 56, 66)))
                {
                    g.FillRectangle(b1, bounds);
                    for (int y = bounds.Y; y < bounds.Bottom; y += tile)
                    {
                        for (int x = bounds.X; x < bounds.Right; x += tile)
                        {
                            if ((((x - bounds.X) / tile) + ((y - bounds.Y) / tile)) % 2 == 0)
                            {
                                int w = Math.Min(tile, bounds.Right - x);
                                int h = Math.Min(tile, bounds.Bottom - y);
                                g.FillRectangle(b2, x, y, w, h);
                            }
                        }
                    }
                }
            }

            // Linha guia central discreta para conferencia de alinhamento
            Color guideCol = (bgMode == 1) ? Color.FromArgb(65, 0, 0, 0) : Color.FromArgb(48, 255, 255, 255);
            using (Pen guidePen = new Pen(guideCol, 1f))
            {
                int cx = bounds.X + bounds.Width / 2;
                int cy = bounds.Y + bounds.Height / 2;
                g.DrawLine(guidePen, cx, bounds.Y + 6, cx, bounds.Y + 18);
                g.DrawLine(guidePen, cx, bounds.Bottom - 18, cx, bounds.Bottom - 6);
                g.DrawLine(guidePen, bounds.X + 6, cy, bounds.X + 18, cy);
                g.DrawLine(guidePen, bounds.Right - 18, cy, bounds.Right - 6, cy);
            }
        }

        public static void DrawCrosshair(Graphics g, float cx, float cy, CrosshairProfile profile, int extraGap, bool adsMicroDotOverride, bool bakeProfileOpacity)
        {
            if (profile == null) return;

            int alphaFactor = bakeProfileOpacity ? (int)Math.Round(255.0 * CrosshairProfile.Clamp(profile.Opacity, 15, 100) / 100.0) : 255;

            if (adsMicroDotOverride)
            {
                Color dotCol = profile.GetEffectiveDotColor();
                Color cDot = Color.FromArgb(alphaFactor, dotCol);
                if (profile.GlowEnabled)
                {
                    int glowA = Math.Max(8, (int)Math.Round(alphaFactor * 0.16));
                    using (SolidBrush gb = new SolidBrush(Color.FromArgb(glowA, dotCol)))
                    {
                        g.FillRectangle(gb, (int)Math.Round(cx) - 3, (int)Math.Round(cy) - 3, 6, 6);
                    }
                }
                if (profile.Outline)
                {
                    int outA = (int)Math.Round(alphaFactor * (CrosshairProfile.Clamp(profile.OutlineOpacity, 20, 100) / 100.0));
                    using (SolidBrush ob = new SolidBrush(Color.FromArgb(outA, profile.GetOutlineColor())))
                    {
                        g.FillRectangle(ob, (int)Math.Round(cx) - 2, (int)Math.Round(cy) - 2, 4, 4);
                    }
                }
                using (SolidBrush cb = new SolidBrush(cDot))
                {
                    g.FillRectangle(cb, (int)Math.Round(cx) - 1, (int)Math.Round(cy) - 1, 2, 2);
                }
                return;
            }

            if (profile.PresetIndex == 11)
            {
                DrawCustomPngPreset(g, cx, cy, profile, alphaFactor);
                return;
            }

            GraphicsState outerState = g.Save();
            bool hasRotation = (profile.RotationDeg != 0);
            bool useAA = profile.SmoothAA || hasRotation;

            if (hasRotation)
            {
                g.TranslateTransform(cx, cy);
                g.RotateTransform(profile.RotationDeg);
                g.TranslateTransform(-cx, -cy);
            }

            Color mainBaseColor = profile.GetColor();
            Color dotBaseColor = profile.GetEffectiveDotColor();
            bool hasDot = profile.CenterDot || profile.PresetIndex == 3 || profile.PresetIndex == 4;

            // 1. Efeito Glow Neon opcional (suave ao redor dos bracos e ponto)
            if (profile.GlowEnabled)
            {
                SmoothingMode savedSm = g.SmoothingMode;
                PixelOffsetMode savedPo = g.PixelOffsetMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                int glowOuterA = Math.Max(6, (int)Math.Round(alphaFactor * 0.09));
                int glowInnerA = Math.Max(10, (int)Math.Round(alphaFactor * 0.16));

                using (SolidBrush glowArmOuter = new SolidBrush(Color.FromArgb(glowOuterA, mainBaseColor)))
                using (SolidBrush glowDotOuter = new SolidBrush(Color.FromArgb(glowOuterA, dotBaseColor)))
                {
                    DrawRadialPass(g, glowArmOuter, glowDotOuter, cx, cy, profile, extraGap, 2, hasDot);
                }

                using (SolidBrush glowArmInner = new SolidBrush(Color.FromArgb(glowInnerA, mainBaseColor)))
                using (SolidBrush glowDotInner = new SolidBrush(Color.FromArgb(glowInnerA, dotBaseColor)))
                {
                    DrawRadialPass(g, glowArmInner, glowDotInner, cx, cy, profile, extraGap, 1, hasDot);
                }

                g.SmoothingMode = savedSm;
                g.PixelOffsetMode = savedPo;
            }

            g.SmoothingMode = useAA ? SmoothingMode.AntiAlias : SmoothingMode.None;
            g.PixelOffsetMode = useAA ? PixelOffsetMode.HighQuality : PixelOffsetMode.None;

            // 2. Contorno configuravel (cor e espessura)
            if (profile.Outline)
            {
                int outAlpha = (int)Math.Round(alphaFactor * (CrosshairProfile.Clamp(profile.OutlineOpacity, 20, 100) / 100.0));
                int outThick = CrosshairProfile.Clamp(profile.OutlineThickness, 1, 3);
                using (SolidBrush outlineBrush = new SolidBrush(Color.FromArgb(outAlpha, profile.GetOutlineColor())))
                {
                    for (int ox = -outThick; ox <= outThick; ox++)
                    {
                        for (int oy = -outThick; oy <= outThick; oy++)
                        {
                            if (ox == 0 && oy == 0) continue;
                            if (Math.Abs(ox) + Math.Abs(oy) > outThick + 1) continue;
                            DrawVectorShape(g, outlineBrush, cx + ox, cy + oy, profile, extraGap, true, hasDot);
                        }
                    }
                }
            }

            CompositingMode prevComp = g.CompositingMode;
            if (!useAA && !bakeProfileOpacity && !profile.GlowEnabled)
            {
                // Substitui o pixel de contorno perfeitamente sem escurecer a borda da cor principal
                g.CompositingMode = CompositingMode.SourceCopy;
            }

            // 3. Bracos principais
            if (profile.PresetIndex != 4)
            {
                using (SolidBrush mainBrush = new SolidBrush(Color.FromArgb(alphaFactor, mainBaseColor)))
                {
                    DrawVectorShape(g, mainBrush, cx, cy, profile, extraGap, true, false);
                }
            }

            // 4. Ponto central (com cor independente se ativada)
            if (hasDot)
            {
                using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(alphaFactor, dotBaseColor)))
                {
                    DrawVectorShape(g, dotBrush, cx, cy, profile, extraGap, false, true);
                }
            }

            g.CompositingMode = prevComp;
            g.Restore(outerState);
        }

        private static void DrawRadialPass(Graphics g, Brush armBrush, Brush dotBrush, float cx, float cy, CrosshairProfile profile, int extraGap, int radiusPx, bool hasDot)
        {
            int[] dxs = new int[] { -radiusPx, 0, radiusPx, 0, -radiusPx, radiusPx, -radiusPx, radiusPx };
            int[] dys = new int[] { 0, -radiusPx, 0, radiusPx, -radiusPx, -radiusPx, radiusPx, radiusPx };

            for (int i = 0; i < dxs.Length; i++)
            {
                if (profile.PresetIndex != 4)
                {
                    DrawVectorShape(g, armBrush, cx + dxs[i], cy + dys[i], profile, extraGap, true, false);
                }
                if (hasDot)
                {
                    DrawVectorShape(g, dotBrush, cx + dxs[i], cy + dys[i], profile, extraGap, false, true);
                }
            }
        }

        private static void DrawCustomPngPreset(Graphics g, float cx, float cy, CrosshairProfile profile, int alphaFactor)
        {
            Bitmap customBmp = LoadCachedImage(profile.CustomImagePath);
            if (customBmp == null)
            {
                using (Pen p = new Pen(Color.FromArgb(alphaFactor, profile.GetColor()), 1.5f))
                {
                    g.DrawEllipse(p, cx - 10, cy - 10, 20, 20);
                    g.DrawLine(p, cx - 5, cy, cx + 5, cy);
                    g.DrawLine(p, cx, cy - 5, cx, cy + 5);
                }
                return;
            }

            float scale = CrosshairProfile.Clamp(profile.CustomImageScale, 10, 200) / 100.0f;
            float maxBase = 96.0f;
            float fit = Math.Min(1.0f, maxBase / Math.Max(customBmp.Width, customBmp.Height));
            float w = Math.Max(4.0f, customBmp.Width * fit * scale);
            float h = Math.Max(4.0f, customBmp.Height * fit * scale);

            GraphicsState st = g.Save();
            if (profile.RotationDeg != 0)
            {
                g.TranslateTransform(cx, cy);
                g.RotateTransform(profile.RotationDeg);
                g.TranslateTransform(-cx, -cy);
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF dest = new RectangleF(cx - w * 0.5f, cy - h * 0.5f, w, h);
            if (alphaFactor < 255)
            {
                ColorMatrix cm = new ColorMatrix();
                cm.Matrix33 = alphaFactor / 255.0f;
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    g.DrawImage(customBmp, new PointF[] {
                        new PointF(dest.Left, dest.Top),
                        new PointF(dest.Right, dest.Top),
                        new PointF(dest.Left, dest.Bottom)
                    }, new RectangleF(0, 0, customBmp.Width, customBmp.Height), GraphicsUnit.Pixel, ia);
                }
            }
            else
            {
                g.DrawImage(customBmp, dest);
            }
            g.Restore(st);
        }

        private static void DrawVectorShape(Graphics g, Brush brush, float cx, float cy, CrosshairProfile p, int extraGap, bool drawArms, bool drawDot)
        {
            int t = CrosshairProfile.Clamp(p.Thickness, 1, 6);
            int arm = CrosshairProfile.Clamp(p.ArmLength, 2, 30);
            int gap = CrosshairProfile.Clamp(p.Gap, 0, 20) + extraGap;
            int dotSize = CrosshairProfile.Clamp(p.CenterDotSize, 1, 8);

            int ix = (int)Math.Round(cx);
            int iy = (int)Math.Round(cy);
            int halfTi = t / 2;

            switch (p.PresetIndex)
            {
                case 0: // 1. Cruz Fechada Fina
                {
                    if (drawArms)
                    {
                        int len = arm * 2 + t;
                        g.FillRectangle(brush, ix - halfTi, iy - arm - halfTi, t, len);
                        g.FillRectangle(brush, ix - arm - halfTi, iy - halfTi, len, t);
                    }
                    if (drawDot)
                    {
                        g.FillRectangle(brush, ix - (dotSize / 2), iy - (dotSize / 2), dotSize, dotSize);
                    }
                    break;
                }
                case 1: // 2. Micro Cruz Fechada
                {
                    if (drawArms)
                    {
                        int microArm = Math.Max(2, (int)Math.Round(arm * 0.6));
                        int len = microArm * 2 + t;
                        g.FillRectangle(brush, ix - halfTi, iy - microArm - halfTi, t, len);
                        g.FillRectangle(brush, ix - microArm - halfTi, iy - halfTi, len, t);
                    }
                    if (drawDot)
                    {
                        g.FillRectangle(brush, ix - (dotSize / 2), iy - (dotSize / 2), dotSize, dotSize);
                    }
                    break;
                }
                case 2: // 3. Cruz Aberta (CS / FPS)
                {
                    DrawArms(g, brush, ix, iy, arm, Math.Max(1, gap), t, true, drawArms, drawDot, dotSize);
                    break;
                }
                case 3: // 4. Cruz Aberta + Ponto
                {
                    DrawArms(g, brush, ix, iy, arm, Math.Max(2, gap), t, true, drawArms, drawDot, dotSize);
                    break;
                }
                case 4: // 5. Ponto Fino (Dot)
                {
                    if (drawDot)
                    {
                        int ds = Math.Max(2, dotSize + (t - 1));
                        g.FillRectangle(brush, ix - (ds / 2), iy - (ds / 2), ds, ds);
                    }
                    break;
                }
                case 5: // 6. Mira em T (Pro FPS)
                {
                    DrawArms(g, brush, ix, iy, arm, Math.Max(1, gap), t, false, drawArms, drawDot, dotSize);
                    break;
                }
                case 6: // 7. Circulo + Ponto (Holo)
                {
                    if (drawArms)
                    {
                        int radius = Math.Max(4, arm + gap + 2);
                        using (Pen pen = new Pen(brush, t))
                        {
                            g.DrawEllipse(pen, cx - radius, cy - radius, radius * 2.0f, radius * 2.0f);
                        }
                    }
                    if (drawDot)
                    {
                        g.FillRectangle(brush, ix - (dotSize / 2), iy - (dotSize / 2), dotSize, dotSize);
                    }
                    break;
                }
                case 7: // 8. Chevron Tatico (^)
                {
                    int leg = Math.Max(3, arm + (gap / 2));
                    if (drawArms)
                    {
                        using (Pen pen = new Pen(brush, t))
                        {
                            pen.StartCap = LineCap.Square;
                            pen.EndCap = LineCap.Square;
                            g.DrawLine(pen, cx - leg, cy + leg, cx, cy);
                            g.DrawLine(pen, cx, cy, cx + leg, cy + leg);
                        }
                    }
                    if (drawDot)
                    {
                        g.FillRectangle(brush, ix - (dotSize / 2), iy + Math.Max(2, leg / 2), dotSize, dotSize);
                    }
                    break;
                }
                case 8: // 9. X Diagonal Tatico
                {
                    if (drawArms)
                    {
                        int gDiag = Math.Max(1, gap);
                        int endDiag = gDiag + arm;
                        using (Pen pen = new Pen(brush, t))
                        {
                            g.DrawLine(pen, cx - endDiag, cy - endDiag, cx - gDiag, cy - gDiag);
                            g.DrawLine(pen, cx + gDiag, cy - gDiag, cx + endDiag, cy - endDiag);
                            g.DrawLine(pen, cx - endDiag, cy + endDiag, cx - gDiag, cy + gDiag);
                            g.DrawLine(pen, cx + gDiag, cy + gDiag, cx + endDiag, cy + endDiag);
                        }
                    }
                    if (drawDot)
                    {
                        g.FillRectangle(brush, ix - (dotSize / 2), iy - (dotSize / 2), dotSize, dotSize);
                    }
                    break;
                }
                case 9: // 10. Sniper Stadia (Long Range)
                {
                    int gSnip = Math.Max(2, gap);
                    int longArm = arm + 8;
                    DrawArms(g, brush, ix, iy, longArm, gSnip, t, true, drawArms, drawDot, dotSize);
                    if (drawArms)
                    {
                        int tickW1 = Math.Max(2, t + 2);
                        int tickW2 = Math.Max(2, t + 1);
                        g.FillRectangle(brush, ix - tickW1, iy + gSnip + (longArm / 3), tickW1 * 2 + 1, Math.Max(1, t));
                        g.FillRectangle(brush, ix - tickW2, iy + gSnip + ((longArm * 2) / 3), tickW2 * 2 + 1, Math.Max(1, t));
                    }
                    break;
                }
                case 10: // 11. Colchetes Taticos [ . ]
                {
                    if (drawArms)
                    {
                        int w = Math.Max(4, gap + arm / 2 + 3);
                        int h = Math.Max(6, arm + 4);
                        int lip = Math.Max(3, arm / 2);
                        g.FillRectangle(brush, ix - w, iy - h, t, h * 2 + t);
                        g.FillRectangle(brush, ix - w, iy - h, lip, t);
                        g.FillRectangle(brush, ix - w, iy + h, lip, t);
                        g.FillRectangle(brush, ix + w - t + 1, iy - h, t, h * 2 + t);
                        g.FillRectangle(brush, ix + w - lip + 1, iy - h, lip, t);
                        g.FillRectangle(brush, ix + w - lip + 1, iy + h, lip, t);
                    }
                    if (drawDot)
                    {
                        g.FillRectangle(brush, ix - (dotSize / 2), iy - (dotSize / 2), dotSize, dotSize);
                    }
                    break;
                }
            }
        }

        private static void DrawArms(Graphics g, Brush brush, int cx, int cy, int arm, int gap, int thickness, bool includeTop, bool drawArms, bool drawDot, int dotSize)
        {
            if (drawDot)
            {
                g.FillRectangle(brush, cx - (dotSize / 2), cy - (dotSize / 2), dotSize, dotSize);
            }

            if (!drawArms) return;

            int half = thickness / 2;
            int minOffset = half;
            int maxOffset = thickness - 1 - half;

            g.FillRectangle(brush, cx - minOffset - gap - arm, cy - half, arm, thickness);
            g.FillRectangle(brush, cx + maxOffset + 1 + gap, cy - half, arm, thickness);
            g.FillRectangle(brush, cx - half, cy + maxOffset + 1 + gap, thickness, arm);
            if (includeTop)
            {
                g.FillRectangle(brush, cx - half, cy - minOffset - gap - arm, thickness, arm);
            }
        }
    }
}
