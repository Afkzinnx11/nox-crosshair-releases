using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace NOXCrosshairPro
{
    // Draw the artwork once per size. Transparent child controls reuse this surface.
    internal sealed class EditorWallpaper : IDisposable
    {
        private Bitmap _art;
        private Bitmap _canvas;

        public EditorWallpaper()
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream("NOXCrosshairPro.nox_wallpaper.jpg")
                ?? asm.GetManifestResourceStream("NOXCrosshairPro.nox_wallpaper.png"))
            {
                if (stream == null) return;
                using (var image = Image.FromStream(stream))
                    _art = new Bitmap(image);
            }
        }

        public void Draw(Graphics graphics, Size size, Rectangle clip)
        {
            if (_art == null || size.Width < 1 || size.Height < 1) return;
            if (_canvas == null || _canvas.Size != size)
            {
                if (_canvas != null) _canvas.Dispose();
                _canvas = new Bitmap(size.Width, size.Height);
                using (Graphics g = Graphics.FromImage(_canvas))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.Clear(DarkPalette.BgWindow);

                    float artworkWidth = Math.Min(size.Width, size.Height * 1.12f);
                    float left = (size.Width - artworkWidth) / 2f;
                    var artwork = new RectangleF(left, 0, artworkWidth, size.Height);
                    if (left >= 1)
                    {
                        // Extend the edge columns so the wallpaper fills the whole rectangular panel.
                        g.DrawImage(_art, new RectangleF(0, 0, left + 1, size.Height),
                            new RectangleF(0, 0, 5, _art.Height), GraphicsUnit.Pixel);
                        g.DrawImage(_art, new RectangleF(artwork.Right - 1, 0, left + 1, size.Height),
                            new RectangleF(_art.Width - 5, 0, 5, _art.Height), GraphicsUnit.Pixel);
                    }
                    g.DrawImage(_art, artwork);
                    using (var tint = new SolidBrush(Color.FromArgb(76, 4, 11, 24)))
                        g.FillRectangle(tint, 0, 0, size.Width, size.Height);
                }
            }

            Rectangle visible = Rectangle.Intersect(clip, new Rectangle(Point.Empty, size));
            if (visible.Width > 0 && visible.Height > 0)
                graphics.DrawImage(_canvas, visible, visible, GraphicsUnit.Pixel);
        }

        public void Dispose()
        {
            if (_canvas != null) _canvas.Dispose();
            if (_art != null) _art.Dispose();
        }
    }
}