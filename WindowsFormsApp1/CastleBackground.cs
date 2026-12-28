using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace WindowsFormsApp1
{
    // Ночной готический замок: небо + 3 слоя параллакса + факелы, туман, искры.
    // Слои рисуются один раз в Bitmap, каждый кадр только копируются.
    public sealed class CastleBackground : IDisposable
    {
        private const int W = 800, H = 600; // W — ширина повторяющегося куска слоя

        private Bitmap _sky, _far, _mid, _near;
        private float _scale, _viewWidth;
        private readonly Color _top, _bottom, _farColor, _midColor, _nearColor;
        private readonly List<Point> _torches = new List<Point>();
        private readonly Color _accent;
        private readonly Bitmap _glow;
        private readonly SolidBrush _brush = new SolidBrush(Color.White);
        private readonly SolidBrush _fog;

        public CastleBackground(int level)
        {
            Color top, bottom, far, mid, near;
            if (level == 2) // затопленные стоки
            {
                top = Rgb(6, 16, 20); bottom = Rgb(30, 92, 82); far = Rgb(22, 66, 66);
                mid = Rgb(14, 42, 46); near = Rgb(8, 24, 30); _accent = Rgb(120, 255, 170);
            }
            else if (level == 3) // кровавый закат
            {
                top = Rgb(22, 6, 24); bottom = Rgb(150, 52, 52); far = Rgb(96, 34, 54);
                mid = Rgb(58, 20, 42); near = Rgb(30, 10, 28); _accent = Rgb(255, 120, 60);
            }
            else // лунные крепостные стены
            {
                top = Rgb(10, 8, 30); bottom = Rgb(72, 58, 120); far = Rgb(50, 42, 92);
                mid = Rgb(31, 26, 64); near = Rgb(17, 14, 40); _accent = Rgb(255, 165, 70);
            }

            _fog = new SolidBrush(Color.FromArgb(22, bottom));
            _glow = MakeGlow(_accent);
            _top = top; _bottom = bottom; _farColor = far; _midColor = mid; _nearColor = near;
        }

        // Слои создаются в родном разрешении экрана и пересоздаются только при смене размера окна
        private void Build(float scale, float viewWidth)
        {
            if (_sky != null && Math.Abs(scale - _scale) < 0.001f && Math.Abs(viewWidth - _viewWidth) < 0.5f) return;
            DisposeLayers();
            _scale = scale; _viewWidth = viewWidth;
            _torches.Clear();
            _sky = MakeSky(_top, _bottom);
            _far = MakeFar(_farColor);
            _mid = MakeMid(_midColor);
            _near = MakeNear(_nearColor);
        }

        public void Draw(Graphics g, float cameraX, float time, float viewWidth)
        {
            float scale;
            PointF origin;
            using (var m = g.Transform)
            {
                scale = Math.Max(0.001f, Math.Abs(m.Elements[0]));
                origin = new PointF(m.OffsetX, m.OffsetY);
            }
            Build(scale, viewWidth);

            var state = g.Save();
            DrawLayer(g, _sky, origin, 0f);
            DrawLayer(g, _far, origin, cameraX * 0.10f);
            DrawFog(g, 360, time * 8f);
            DrawLayer(g, _mid, origin, cameraX * 0.25f);
            DrawFog(g, 450, time * 14f);
            DrawLayer(g, _near, origin, cameraX * 0.50f);
            DrawTorches(g, cameraX * 0.50f, time);
            DrawEmbers(g, cameraX, time);
            g.Restore(state);
        }

        // Копирует слой пиксель в пиксель, без растягивания — быстро и чётко
        private void DrawLayer(Graphics g, Bitmap layer, PointF origin, float scroll)
        {
            var state = g.Save();
            g.ResetTransform();
            int off = (int)(scroll * _scale) % layer.Width;
            if (off < 0) off += layer.Width;
            for (int x = -off; x < _viewWidth * _scale; x += layer.Width)
                g.DrawImage(layer, new Rectangle((int)origin.X + x, (int)origin.Y, layer.Width, layer.Height),
                    0, 0, layer.Width, layer.Height, GraphicsUnit.Pixel);
            g.Restore(state);
        }

        private void DrawFog(Graphics g, int y, float drift)
        {
            for (int i = 0; i < 8; i++)
            {
                float x = (i * 230f + drift) % (_viewWidth + 400) - 400;
                g.FillEllipse(_fog, x, y + (i % 3) * 22, 380, 70);
            }
        }

        private void DrawTorches(Graphics g, float scroll, float time)
        {
            float off = scroll % W;
            if (off < 0) off += W;
            foreach (var t in _torches)
            {
                for (int copy = 0; copy < 3; copy++)
                {
                    float x = t.X - off + copy * W;
                    if (x < -80 || x > _viewWidth + 80) continue;

                    float flicker = (float)(Math.Sin(time * 11f + t.X) + Math.Sin(time * 23f + t.X * 3));
                    float r = 55f + flicker * 4f;
                    g.DrawImage(_glow, x - r, t.Y - r, r * 2, r * 2);

                    _brush.Color = _accent;
                    g.FillRectangle(_brush, x - 4, t.Y - 8 - flicker * 2, 8, 12 + flicker * 2);
                    _brush.Color = Color.FromArgb(255, 245, 200);
                    g.FillRectangle(_brush, x - 2, t.Y - 2, 4, 6);
                }
            }
        }

        private void DrawEmbers(Graphics g, float cameraX, float time)
        {
            for (int i = 0; i < 50; i++)
            {
                float speed = 14f + i % 7 * 5f;
                float x = i * 137.5f + (float)Math.Sin(time * 0.8f + i) * 18f - cameraX * 0.35f;
                x = (x % _viewWidth + _viewWidth) % _viewWidth;
                float y = H - (i * 71f + time * speed) % H;
                int size = i % 5 == 0 ? 4 : 2;
                _brush.Color = Color.FromArgb(70 + i % 4 * 45, _accent);
                g.FillRectangle(_brush, x, y, size, size);
            }
        }

        private Bitmap NewLayer(float width)
        {
            return new Bitmap(
                Math.Max(1, (int)Math.Ceiling(width * _scale)),
                Math.Max(1, (int)Math.Ceiling(H * _scale)),
                PixelFormat.Format32bppPArgb);
        }

        private Graphics Canvas(Bitmap bmp)
        {
            var g = Graphics.FromImage(bmp);
            g.ScaleTransform(_scale, _scale);
            return g;
        }

        private static Color Rgb(int r, int g, int b)
        {
            return Color.FromArgb(r, g, b);
        }

        private static Bitmap MakeGlow(Color c)
        {
            var bmp = new Bitmap(128, 128, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(0, 0, 128, 128);
                using (var b = new PathGradientBrush(path))
                {
                    b.CenterColor = Color.FromArgb(120, c);
                    b.SurroundColors = new[] { Color.FromArgb(0, c) };
                    g.FillPath(b, path);
                }
            }
            return bmp;
        }

        private Bitmap MakeSky(Color top, Color bottom)
        {
            var bmp = NewLayer(_viewWidth);
            var rng = new Random(1);
            int width = Math.Max(1, (int)Math.Ceiling(_viewWidth));
            float moonShift = _viewWidth - W;
            using (var g = Canvas(bmp))
            {
                using (var b = new LinearGradientBrush(new Rectangle(0, 0, width, H), top, bottom, 90f))
                    g.FillRectangle(b, 0, 0, width, H);

                for (int i = 0; i < 140; i++)
                {
                    using (var star = new SolidBrush(Color.FromArgb(rng.Next(60, 200), Color.White)))
                        g.FillRectangle(star, rng.Next(width), rng.Next(300), 2, 2);
                }

                // луна с ореолом
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(moonShift, 0);
                using (var halo = new SolidBrush(Color.FromArgb(18, 220, 230, 255)))
                    for (int r = 110; r > 55; r -= 18)
                        g.FillEllipse(halo, 600 - r, 130 - r, r * 2, r * 2);
                using (var moon = new SolidBrush(Rgb(225, 232, 245)))
                    g.FillEllipse(moon, 548, 78, 104, 104);
                using (var crater = new SolidBrush(Rgb(195, 204, 225)))
                {
                    g.FillEllipse(crater, 570, 102, 26, 22);
                    g.FillEllipse(crater, 612, 138, 18, 16);
                    g.FillEllipse(crater, 580, 150, 11, 10);
                }
            }
            return bmp;
        }

        // Дальние башни со шпилями
        private Bitmap MakeFar(Color c)
        {
            var bmp = NewLayer(W);
            var rng = new Random(7);
            using (var g = Canvas(bmp))
            using (var b = new SolidBrush(c))
            {
                for (int x = 20; x < W - 80; x += rng.Next(75, 120))
                {
                    int w = rng.Next(34, 64);
                    int y = rng.Next(210, 340);
                    g.FillRectangle(b, x, y, w, H - y);
                    g.FillPolygon(b, new[] { new Point(x - 8, y), new Point(x + w / 2, y - rng.Next(45, 100)), new Point(x + w + 8, y) });
                }
                g.FillRectangle(b, 0, 420, W, H - 420);
            }
            return bmp;
        }

        // Руины крепостной стены с горящими окнами
        private Bitmap MakeMid(Color c)
        {
            var bmp = NewLayer(W);
            var rng = new Random(21);
            using (var g = Canvas(bmp))
            using (var b = new SolidBrush(c))
            using (var window = new SolidBrush(Color.FromArgb(150, _accent)))
            {
                for (int x = 0; x < W; x += 100)
                {
                    int y = rng.Next(340, 420);
                    g.FillRectangle(b, x, y, 100, H - y);
                    for (int tooth = 0; tooth < 100; tooth += 25)
                        if (rng.Next(4) != 0) // часть зубцов обвалилась
                            g.FillRectangle(b, x + tooth, y - 18, 14, 18);

                    if (rng.Next(3) != 0)
                    {
                        int wx = x + rng.Next(20, 70);
                        g.FillEllipse(window, wx, y + 28, 12, 12);
                        g.FillRectangle(window, wx, y + 34, 12, 20);
                    }
                }
            }
            return bmp;
        }

        // Ближние колонны, арки и цепи
        private Bitmap MakeNear(Color c)
        {
            var bmp = NewLayer(W);
            var rng = new Random(42);
            using (var g = Canvas(bmp))
            using (var b = new SolidBrush(c))
            using (var chain = new Pen(c, 3f))
            using (var arch = new Pen(c, 22f))
            {
                // шаг 400 = ровно две арки на ширину слоя, поэтому стык не виден
                for (int x = 60; x < W; x += 400)
                {
                    g.FillRectangle(b, x, 240, 38, H - 240);
                    g.FillRectangle(b, x - 8, 232, 54, 16);
                    g.FillRectangle(b, x + 220, 300, 38, H - 300);
                    g.FillRectangle(b, x + 212, 292, 54, 16);
                    g.DrawArc(arch, x + 20, 180, 220, 200, 180, 100); // обломанная арка
                    _torches.Add(new Point(x + 19, 330));
                }

                for (int x = 30; x < W - 20; x += rng.Next(90, 160))
                {
                    int len = rng.Next(60, 190);
                    for (int y = 0; y < len; y += 14)
                        g.DrawEllipse(chain, x, y, 8, 16);
                }

                g.FillRectangle(b, 0, 525, W, H - 525);
            }
            return bmp;
        }

        private void DisposeLayers()
        {
            if (_sky == null) return;
            _sky.Dispose(); _far.Dispose(); _mid.Dispose(); _near.Dispose();
            _sky = null;
        }

        public void Dispose()
        {
            DisposeLayers();
            _glow.Dispose(); _brush.Dispose(); _fog.Dispose();
        }
    }
}
