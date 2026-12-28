using System;
using System.Drawing;

namespace WindowsFormsApp1
{
    public static class CastleTileRenderer
    {
        private static readonly Color BrickDark = Color.FromArgb(39, 36, 44);
        private static readonly Color BrickMid = Color.FromArgb(56, 52, 62);
        private static readonly Color BrickLight = Color.FromArgb(74, 70, 82);
        private static readonly Color MortarColor = Color.FromArgb(15, 13, 18);
        private static readonly Color MossTop = Color.FromArgb(76, 138, 108);
        private static readonly Color MossShadow = Color.FromArgb(42, 82, 64);

        private static readonly Color WoodBase = Color.FromArgb(88, 56, 34);
        private static readonly Color WoodLight = Color.FromArgb(118, 78, 48);
        private static readonly Color WoodDark = Color.FromArgb(52, 32, 18);

        public static void DrawBrickRect(Graphics g, RectangleF r, bool topMoss = true)
        {
            if (r.Width <= 1f || r.Height <= 1f) return;

            const float brickW = 44f;
            const float brickH = 22f;

            using (var baseBrush = new SolidBrush(BrickDark))
            using (var midBrush = new SolidBrush(BrickMid))
            using (var lightBrush = new SolidBrush(BrickLight))
            using (var mortarPen = new Pen(MortarColor, 2f))
            using (var hiPen = new Pen(Color.FromArgb(45, 255, 255, 255), 1f))
            {
                g.FillRectangle(baseBrush, r);

                int row = 0;
                for (float y = r.Top; y < r.Bottom; y += brickH)
                {
                    float h = Math.Min(brickH, r.Bottom - y);
                    float offset = (row % 2 == 1) ? -(brickW * 0.5f) : 0f;

                    for (float x = r.Left + offset; x < r.Right; x += brickW)
                    {
                        float bx = Math.Max(r.Left, x);
                        float br = Math.Min(r.Right, x + brickW);
                        float bw = br - bx;
                        if (bw <= 1f) continue;

                        int hash = Math.Abs(((int)(x * 13) ^ (int)(y * 37) ^ (row * 17)) % 5);
                        Brush fill = hash == 0 ? lightBrush : (hash <= 2 ? midBrush : baseBrush);

                        g.FillRectangle(fill, bx, y, bw, h);

                        if (h > 4f)
                            g.DrawLine(hiPen, bx + 1f, y + 1f, br - 1f, y + 1f);

                        g.DrawRectangle(mortarPen, bx, y, bw, h);
                    }
                    row++;
                }
            }

            if (topMoss)
            {
                using (var mossBrush = new SolidBrush(MossTop))
                using (var mossDark = new SolidBrush(MossShadow))
                {
                    g.FillRectangle(mossBrush, r.Left, r.Top, r.Width, 6f);
                    g.FillRectangle(mossDark, r.Left, r.Top + 6f, r.Width, 3f);
                }
            }

            using (var outerPen = new Pen(MortarColor, 2.5f))
                g.DrawRectangle(outerPen, r.X, r.Y, r.Width, r.Height);
        }

        public static void DrawWoodBridge(Graphics g, RectangleF r)
        {
            if (r.Width <= 1f || r.Height <= 1f) return;

            using (var b = new SolidBrush(WoodBase))
                g.FillRectangle(b, r);

            const float plankW = 24f;
            using (var hi = new SolidBrush(WoodLight))
            using (var seam = new Pen(WoodDark, 2f))
            {
                for (float x = r.Left; x < r.Right; x += plankW)
                {
                    float w = Math.Min(plankW, r.Right - x);
                    g.FillRectangle(hi, x + 1f, r.Top + 1f, Math.Max(0f, w - 2f), 5f);
                    g.DrawLine(seam, x, r.Top, x, r.Bottom);
                }
            }

            using (var border = new Pen(MortarColor, 2f))
                g.DrawRectangle(border, r.X, r.Y, r.Width, r.Height);
        }

        public static void DrawSpikes(Graphics g, RectangleF r)
        {
            if (r.Width <= 2f || r.Height <= 2f) return;

            using (var rail = new SolidBrush(Color.FromArgb(95, 102, 118)))
                g.FillRectangle(rail, r.Left, r.Bottom - 5f, r.Width, 5f);

            const float step = 14f;
            for (float x = r.Left; x < r.Right - 1f; x += step)
            {
                float w = Math.Min(step, r.Right - x);
                float mid = x + w * 0.5f;

                var poly = new[]
                {
                    new PointF(x + 1f, r.Bottom - 4f),
                    new PointF(mid, r.Top),
                    new PointF(r.Left + Math.Min(r.Width, x + w) - 1f, r.Bottom - 4f)
                };

                using (var body = new SolidBrush(Color.FromArgb(165, 174, 190)))
                    g.FillPolygon(body, poly);

                var tip = new[]
                {
                    new PointF(x + w * 0.26f, r.Top + r.Height * 0.52f),
                    new PointF(mid, r.Top),
                    new PointF(x + w * 0.74f, r.Top + r.Height * 0.52f)
                };
                using (var crimson = new SolidBrush(Color.FromArgb(215, 48, 66)))
                    g.FillPolygon(crimson, tip);

                using (var edge = new Pen(MortarColor, 1.5f))
                    g.DrawPolygon(edge, poly);
            }
        }

        public static void DrawGlowingOrb(Graphics g, RectangleF r, Color core, float animTime)
        {
            float pulse = 1f + (float)Math.Sin(animTime * 5f + r.X * 0.05f) * 0.08f;
            float cx = r.X + r.Width * 0.5f;
            float cy = r.Y + r.Height * 0.5f;
            float rad = Math.Max(r.Width, r.Height) * 0.5f * pulse;

            using (var aura = new SolidBrush(Color.FromArgb(55, core)))
                g.FillEllipse(aura, cx - rad * 1.45f, cy - rad * 1.45f, rad * 2.9f, rad * 2.9f);

            using (var body = new SolidBrush(core))
                g.FillEllipse(body, cx - rad, cy - rad, rad * 2f, rad * 2f);

            using (var hi = new SolidBrush(Color.FromArgb(170, Color.White)))
                g.FillEllipse(hi, cx - rad * 0.45f, cy - rad * 0.55f, rad * 0.45f, rad * 0.45f);
        }
    }
}
