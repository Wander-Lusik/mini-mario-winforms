using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace WindowsFormsApp1
{
    public static class HeroRenderer
    {
        public static float Size = 1.4f;

        private const int D = 2;
        private const int W = 112 * D, H = 96 * D;
        private const int FootX = 56 * D, FootY = 88 * D;

        private static readonly Bitmap Canvas = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        private static readonly int[] Source = new int[W * H];
        private static readonly int[] Result = new int[W * H];

        public static void Draw(Graphics g, float x, float y, int facing, float vx, float vy,
                                bool onGround, bool dashing, bool wallSlide, float time, Color accent)
        {
            bool running = onGround && Math.Abs(vx) > 0.2f;
            int bob = running ? -(int)Math.Round(Math.Abs(Math.Cos(time * 12f)) * 2) : (onGround ? (int)Math.Round(Math.Sin(time * 2.4f) * 0.7) : 0);
            int lean = dashing ? 9 : (running ? 4 : 0);

            using (var c = Graphics.FromImage(Canvas))
            {
                c.Clear(Color.Transparent);
                c.SmoothingMode = SmoothingMode.None;
                c.PixelOffsetMode = PixelOffsetMode.Half;
                c.TranslateTransform(FootX, FootY);
                c.ScaleTransform(D, D);
                Paint(c, vx, vy, onGround, running, dashing, wallSlide, time, bob, lean);
            }
            Shade(accent);
            using (var c = Graphics.FromImage(Canvas))
            {
                c.PixelOffsetMode = PixelOffsetMode.Half;
                c.TranslateTransform(FootX + lean * D, FootY + bob * D);
                c.ScaleTransform(D, D);
                Eyes(c, time);
            }

            var state = g.Save();
            float screen;
            using (var m = g.Transform) screen = Math.Abs(m.Elements[0]);
            float k = Size / D;
            g.InterpolationMode = screen * k >= 1f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            float w = W * k, h = H * k;
            float left = x + 17f - (facing < 0 ? W - FootX : FootX) * k;
            float top = y + 42f - FootY * k;

            if (dashing)
                using (var attr = new ImageAttributes())
                    for (int i = 3; i >= 1; i--)
                    {
                        attr.SetColorMatrix(new ColorMatrix { Matrix33 = 0.45f - i * 0.11f });
                        Blit(g, left - facing * i * 20, top, w, h, facing, attr);
                    }
            Blit(g, left, top, w, h, facing, null);
            g.Restore(state);
        }

        private static void Blit(Graphics g, float left, float top, float w, float h, int facing, ImageAttributes attr)
        {
            var state = g.Save();
            g.TranslateTransform(facing < 0 ? left + w : left, top);
            g.ScaleTransform(facing < 0 ? -w / W : w / W, h / H);
            g.DrawImage(Canvas, new Rectangle(0, 0, W, H), 0, 0, W, H, GraphicsUnit.Pixel, attr);
            g.Restore(state);
        }

        private static void Paint(Graphics g, float vx, float vy, bool onGround, bool running, bool dashing,
                                  bool wallSlide, float time, int bob, int lean)
        {
            float phase = time * 12f;
            float speed = dashing ? 1.4f : Math.Min(1f, Math.Abs(vx) / 5f);
            float fall = onGround ? 0f : Math.Max(-1f, Math.Min(1f, vy / 10f));

            var root = g.Save();
            g.TranslateTransform(lean, bob);
            int f = (int)(speed * 17), l = (int)(fall * 13);
            int a = (int)Math.Round(Math.Sin(time * 9) * (1 + speed * 2)), b = (int)Math.Round(Math.Sin(time * 9 - 1.8) * (1 + speed * 2));
            Fill(g, 0x2A1C38, -7, -52, 0, -51, -5, -34, -9 - f / 2, -17 - l / 2 + b, -11 - f / 2, -23 - l / 2, -15 - f, -13 - l + a, -16 - f, -24 - l, -21 - f, -20 - l + b, -15 - f / 2, -37 - l / 2);
            Fill(g, 0x3C2850, -7, -50, -4, -49, -10 - f / 2, -30 - l / 2, -16 - f, -21 - l + b, -12 - f / 2, -34 - l / 2);
            for (int i = 0; i < 3; i++)
            {
                Thin(g, 0x1C1228, -6 - i, -47 + i * 3, -10 - f * 0.5f - i, -33 - l * 0.4f + i * 3, -13 - f * 0.8f - i, -22 - l * 0.8f + i * 3 + a * 0.5f);
                Thin(g, 0x52386A, -6.5f - i, -46 + i * 3, -10.5f - f * 0.5f - i, -32 - l * 0.4f + i * 3, -13.5f - f * 0.8f - i, -21 - l * 0.8f + i * 3 + a * 0.5f);
            }
            Thin(g, 0x8A5CB8, -15 - f, -13 - l + a, -16 - f, -24 - l, -21 - f, -20 - l + b);
            Fill(g, 0x7A1830, -3, -55, 1, -53, -10 - f, -46 - l + a, -17 - f, -45 - l + b, -13 - f, -49 - l + a);

            Line(g, 0x3A3448, 3, -14, -26, -5, -48);
            Line(g, 0x8A84A0, 1, -14, -27, -6, -48);
            Line(g, 0xC89A48, 2, -13, -29, -11, -28);
            Line(g, 0x8E2036, 2, -5, -53, -10, -64);
            Line(g, 0xD8AA54, 3, -7, -51, -2, -53);
            Rect(g, 0xF0C870, -11, -66, 2, 2);
            for (int i = 0; i < 5; i++) Thin(g, 0x1A0A10, -9.5f + i, -62.5f + i * 2.1f, -7.8f + i, -64 + i * 2.1f);
            Thin(g, 0xD0CCE0, -13.5f, -28, -5.5f, -47);
            Thin(g, 0xC89A48, -11, -34, -8.5f, -33);
            Thin(g, 0xC89A48, -8.5f, -41, -6, -40);
            g.Restore(root);

            float swing = running ? (float)Math.Sin(phase) : 0f;
            var arm = g.Save();
            g.TranslateTransform(lean, bob);
            Bone(g, 0x2A2238, 5, -6, -50, -10 - swing * 4, -40);
            Bone(g, 0x33261F, 4, -10 - swing * 4, -40, -8 - swing * 8, -29);
            Rect(g, 0x2E2630, (int)(-10 - swing * 8), -30, 4, 4);
            g.Restore(arm);

            for (int i = 0; i < 2; i++)
            {
                bool back = i == 0;
                float hip = back ? -3 : 3, foot, lift = 0, knee;
                if (!onGround)
                {
                    foot = back ? -11 : 9;
                    lift = back ? (fall < 0 ? 11 : 4) : (fall < 0 ? 15 : 6);
                    knee = back ? -4 : 12;
                }
                else if (running)
                {
                    float p = phase + (back ? (float)Math.PI : 0f);
                    foot = (float)Math.Sin(p) * 14;
                    lift = Math.Max(0f, (float)Math.Cos(p)) * 9;
                    knee = (hip + foot) / 2 + 3 + lift * 0.4f;
                }
                else
                {
                    foot = back ? -8 : 8;
                    knee = back ? -6 : 7;
                }
                Leg(g, back, hip + lean * 0.4f, -33 + bob, knee + lean * 0.3f, -18 - lift * 0.6f, foot, -lift);
            }

            g.TranslateTransform(lean, bob);

            Fill(g, 0x3E2A4E, -10, -53, 8, -53, 10, -47, 6, -40, 5, -32, -6, -32, -7, -41, -11, -47);
            Fill(g, 0x2A1C38, -10, -52, -5, -52, -4, -33, -6, -32, -7, -41, -11, -47);
            Fill(g, 0xB9B4C4, -5, -50, 8, -50, 9, -47, -5, -46);
            Fill(g, 0x9A94AC, -5, -45, 8, -46, 7, -43, -4, -42);
            Fill(g, 0x7E7894, -4, -41, 6, -42, 6, -39, -3, -38);
            Rect(g, 0xE4E0EC, 1, -50, 6, 1);
            Rect(g, 0xCFCADA, 1, -45, 5, 1);
            for (int i = 0; i < 3; i++)
            {
                Thin(g, 0x55506C, -4 + i, -48.5f + i * 4, 1, -47.5f + i * 4, 6, -49 + i * 4);
                Px(g, 0xF4F0FA, 3 + i * 0.5f, -49 + i * 4, 3, 0.5f);
            }
            Thin(g, 0x1E1228, 6, -40, 3, -36, 4, -33);
            Thin(g, 0x6A4884, -9, -46, -6, -40, -6, -34);
            for (int i = 0; i < 3; i++)
            {
                Px(g, 0x2A1A38, -2, -38 + i * 1.8f, 6, 0.5f);
                Px(g, 0x684680, -1, -37.5f + i * 1.8f, 2, 0.5f);
                Px(g, 0x684680, 2, -37.5f + i * 1.8f, 2, 0.5f);
            }
            Line(g, 0x4A3024, 2, -7, -51, 6, -35);
            for (int i = 0; i < 6; i++) Px(g, 0xB88A58, -5.5f + i * 2, -49.5f + i * 2.45f, 0.5f, 0.5f);
            for (int i = 0; i < 3; i++)
            {
                Px(g, 0x1A1018, -3.5f + i * 2.8f, -48 + i * 3.4f, 1.5f, 4);
                Px(g, 0xD8E0F0, -3 + i * 2.8f, -47 + i * 3.4f, 0.5f, 3);
                Px(g, 0xE8BC60, -3.5f + i * 2.8f, -49 + i * 3.4f, 1.5f, 1);
            }
            Rect(g, 0xD8AA54, -1, -44, 2, 2);

            int sway = (int)Math.Round(Math.Sin(time * 7) * (1 + speed * 2));
            Fill(g, 0x8E1C34, -1, -33, 5, -33, 6 - f / 4 + sway, -19, 3 - f / 4 + sway, -22, 1 - f / 4 + sway, -18);
            Fill(g, 0x5C1028, -1, -32, 1, -32, 1 - f / 4 + sway, -20, -1 - f / 4 + sway, -19);
            Rect(g, 0x5A3A28, -7, -35, 13, 3);
            Rect(g, 0x8A5C3A, -7, -35, 13, 1);
            Rect(g, 0xE8BC60, 1, -35, 3, 3);
            Rect(g, 0x6E4830, -8, -33, 4, 5);
            Rect(g, 0xD8AA54, -7, -31, 1, 1);
            Px(g, 0x2A1810, 2, -34, 1, 1);
            for (int i = 0; i < 4; i++) Px(g, 0xE8BC60, -5.5f + i * 1.6f, -33.5f, 0.5f, 0.5f);
            Px(g, 0x3A2418, -8, -30.5f, 4, 0.5f);
            Thin(g, 0xC4324C, 1, -31, 1.5f - f / 8f + sway * 0.5f, -26, 1 - f / 4f + sway, -20);
            Thin(g, 0x4A0A1C, 3.5f, -31, 4 - f / 8f + sway * 0.5f, -25, 3.5f - f / 4f + sway, -22);
            Thin(g, 0xD8AA54, 5.5f - f / 4f + sway, -20.5f, 3 - f / 4f + sway, -23, 1 - f / 4f + sway, -19.5f);

            Fill(g, 0x656078, -13, -51, -10, -55, -4, -55, -3, -50, -10, -47);
            Fill(g, 0x9B96B0, -11, -53, -9, -55, -5, -54, -6, -52);
            Rect(g, 0xD8AA54, -8, -51, 2, 2);
            Fill(g, 0x8E1C34, -5, -57, 6, -57, 8, -53, 2, -50, -6, -53);
            Line(g, 0xC0354C, 1, -3, -55, 6, -54);
            Thin(g, 0x55081C, -4, -53.5f, 1, -52, 6.5f, -53.5f);
            Thin(g, 0x55081C, -2, -56.5f, 2, -55.5f, 5, -56.5f);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 3; i++)
                {
                    float sx = -12 + i * 2.8f + row * 0.7f, sy = -53 + row * 1.7f + i * -0.4f;
                    Thin(g, 0x3A3650, sx, sy, sx + 1.2f, sy + 1.2f, sx + 2.4f, sy);
                    Px(g, 0xC8C4DC, sx + 0.8f, sy, 0.5f, 0.5f);
                }

            Fill(g, 0x432C5A, -7, -55, -8, -64, -5, -69, -1, -71, -4, -73, 3, -72, 8, -68, 10, -62, 8, -56, 2, -54);
            Fill(g, 0x2C1C3C, -7, -55, -8, -64, -5, -69, -4, -62, -2, -55);
            Line(g, 0x71508E, 1, -5, -68, 2, -72);
            Thin(g, 0x1C1028, -6, -57, -6, -63, -3, -68, 2, -70);
            Thin(g, 0x6C4A8A, -5, -57, -5, -63, -2, -67);
            Thin(g, 0x1C1028, -4, -55.5f, -3, -60, -4, -64);
            Fill(g, 0x0A060E, -2, -66, 3, -68, 8, -64, 8, -57, 2, -56, -2, -60);
            Thin(g, 0x9A70C0, -2.5f, -60, -2.5f, -66, 3, -69, 8.5f, -64.5f, 9, -57);
            for (int i = 0; i < 4; i++) Px(g, 0xE8BC60, -1.5f + i * 2.5f, -68 + i * i * 0.3f, 0.5f, 0.5f);
            Fill(g, 0x2A0C1C, -1, -59, 3, -60, 8, -59, 6, -56, 1, -56);
            Thin(g, 0x6A1830, 0, -58, 3, -58.5f, 7, -58);

            float ex = -9, ey = -40, hx = -5 + swing * 11, hy = -29 - Math.Abs(swing) * 3;
            if (running) ex = -9 + swing * 6;
            if (wallSlide) { ex = 5; ey = -52; hx = 14; hy = -60; }
            else if (dashing) { ex = -1; ey = -40; hx = 10; hy = -41; }
            else if (!onGround) { ex = -13; ey = -44 + fall * 3; hx = -10; hy = -33 + fall * 8; }
            else if (!running) { hx = -9; hy = -28; ex = -11; }

            Line(g, 0xC9D4E8, 2, (int)hx, (int)hy + 3, (int)hx + 9, (int)hy + 11);
            Line(g, 0xFFFFFF, 1, (int)hx + 1, (int)hy + 3, (int)hx + 8, (int)hy + 9);
            Line(g, 0xD8AA54, 2, (int)hx - 2, (int)hy + 5, (int)hx + 3, (int)hy + 1);

            Bone(g, 0x4C3660, 5, -8, -50, ex, ey);
            Bone(g, 0x6E4830, 4, ex, ey, hx, hy);
            Bone(g, 0x9A6A44, 1, ex + 1, ey, hx + 1, hy - 2);
            Thin(g, 0x24162E, -9, -48, (ex - 8) / 2 + 1, (ey - 50) / 2, ex + 1.5f, ey - 2);
            for (int i = 1; i <= 3; i++)
            {
                float t = i / 4f, px = ex + (hx - ex) * t, py = ey + (hy - ey) * t;
                Thin(g, 0x2A1810, px - 2, py - 0.5f, px + 2, py + 0.5f);
                Px(g, 0xE8BC60, px, py - 0.5f, 0.5f, 0.5f);
            }
            Rect(g, 0x50404C, (int)hx - 2, (int)hy - 1, 5, 5);
            Rect(g, 0x786070, (int)hx - 1, (int)hy - 1, 3, 1);
            for (int i = 0; i < 3; i++) Px(g, 0x1A1018, (int)hx, (int)hy + i, 3, 0.5f);
        }

        private static void Leg(Graphics g, bool back, float hx, float hy, float kx, float ky, float fx, float fy)
        {
            int cloth = back ? 0x271A34 : 0x402A52, light = back ? 0x33223F : 0x57396C;
            int boot = back ? 0x30221E : 0x58392A, wrap = back ? 0x4A3428 : 0x8E623F;
            float ax = fx, ay = fy - 4;
            float mx = kx + (ax - kx) * 0.45f, my = ky + (ay - ky) * 0.45f;

            Bone(g, cloth, 8, hx, hy, kx, ky);
            Bone(g, cloth, 7, kx, ky, mx, my);
            Bone(g, light, 2, hx + 2, hy + 1, kx + 2, ky);
            Thin(g, 0x1A1024, hx - 2, hy + 3, kx - 1, ky - 2, kx + 3, ky + 1);
            Thin(g, 0x1A1024, kx - 3, ky + 2, mx, my - 2);
            Thin(g, back ? 0x3A2848 : 0x6E4C88, kx - 2, ky - 1, kx + 2.5f, ky - 2);
            Bone(g, boot, 4, mx, my, ax, ay);
            for (int i = 1; i <= 2; i++)
            {
                float t = i / 3f, x = mx + (ax - mx) * t, y = my + (ay - my) * t;
                Rect(g, wrap, (int)x - 2, (int)y, 5, 1);
            }
            Fill(g, boot, (int)fx - 3, (int)fy - 5, (int)fx + 2, (int)fy - 5, (int)fx + 7, (int)fy - 2, (int)fx + 7, (int)fy, (int)fx - 3, (int)fy);
            Rect(g, wrap, (int)fx - 2, (int)fy - 4, 4, 1);
            Px(g, 0x140C0A, fx - 3, fy - 1, 10, 0.5f);
            Px(g, 0xE0B060, fx + 0.5f, fy - 4, 1, 1);
            Thin(g, 0x20140E, fx + 2, fy - 4.5f, fx + 4, fy - 2);
            for (int i = 0; i < 3; i++) Thin(g, 0x20140E, mx - 2.5f + (ax - mx) * i / 3f, my + 1 + (ay - my) * i / 3f, mx + 2.5f + (ax - mx) * i / 3f, my + 2.5f + (ay - my) * i / 3f);
        }

        private static void Shade(Color accent)
        {
            var rect = new Rectangle(0, 0, W, H);
            BitmapData data = Canvas.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            Marshal.Copy(data.Scan0, Source, 0, Source.Length);
            int ink = unchecked((int)0xFF0B0712);
            var rim = Color.FromArgb((accent.R + 60) / 2, (accent.G + 220) / 2, (accent.B + 230) / 2);

            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x, c = Source[i];
                    bool left = x > 0 && Solid(i - 1), right = x < W - 1 && Solid(i + 1);
                    bool up = y > 0 && Solid(i - W), down = y < H - 1 && Solid(i + W);

                    if (!Solid(i)) { Result[i] = (left || right || up || down) ? ink : 0; continue; }

                    int r = (c >> 16) & 255, gr = (c >> 8) & 255, b = c & 255;
                    bool right2 = x < W - 3 && Solid(i + 3), left2 = x > 2 && Solid(i - 3), down2 = y < H - 3 && Solid(i + 3 * W);
                    int light = 100;
                    if (!right) { r = (r + rim.R) / 2; gr = (gr + rim.G) / 2; b = (b + rim.B) / 2; }
                    else if (!right2 || !up) light = 128;
                    else if (!left || !down) light = 52;
                    else if (!left2 || !down2) light = ((x + y) & 1) == 0 ? 68 : 84;
                    else if (((x * 7 + y * 13) % 17) == 0) light = 86;
                    else if (((x * 11 + y * 5) % 23) == 0) light = 114;
                    int height = (FootY - y) / D;
                    light = light * (86 + Math.Max(0, Math.Min(20, height / 3))) / 100;
                    r = Math.Min(255, r * light / 100); gr = Math.Min(255, gr * light / 100); b = Math.Min(255, b * light / 100);

                    Result[i] = unchecked((int)0xFF000000) | (r << 16) | (gr << 8) | b;
                }

            Marshal.Copy(Result, 0, data.Scan0, Result.Length);
            Canvas.UnlockBits(data);
        }

        private static bool Solid(int i) { return ((Source[i] >> 24) & 255) > 127; }

        private static void Eyes(Graphics g, float time)
        {
            float pulse = 0.8f + 0.2f * (float)Math.Sin(time * 5f);
            foreach (int x in new[] { 1, 5 })
            {
                using (var far = new SolidBrush(Color.FromArgb((int)(22 * pulse), 255, 30, 20))) g.FillEllipse(far, x - 4, -67, 10, 10);
                using (var near = new SolidBrush(Color.FromArgb((int)(95 * pulse), 255, 45, 25))) g.FillEllipse(near, x - 1, -64, 4, 4);
                Rect(g, 0xFF2A24, x, -63, 2, 2);
                Rect(g, 0xFFD2A0, x, -63, 1, 1);
            }
        }

        private static Color Rgb(int v) { return Color.FromArgb(255, Color.FromArgb(v)); }

        private static void Fill(Graphics g, int color, params int[] xy)
        {
            var p = new Point[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Point(xy[i * 2], xy[i * 2 + 1]);
            using (var b = new SolidBrush(Rgb(color))) g.FillPolygon(b, p);
        }

        private static void Line(Graphics g, int color, int width, int x1, int y1, int x2, int y2)
        {
            using (var p = new Pen(Rgb(color), width)) g.DrawLine(p, x1, y1, x2, y2);
        }

        private static void Bone(Graphics g, int color, int width, float x1, float y1, float x2, float y2)
        {
            using (var p = new Pen(Rgb(color), width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(p, x1, y1, x2, y2);
        }

        private static void Px(Graphics g, int color, float x, float y, float w, float h)
        {
            using (var b = new SolidBrush(Rgb(color))) g.FillRectangle(b, x, y, w, h);
        }

        private static void Thin(Graphics g, int color, params float[] xy)
        {
            var p = new PointF[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
            using (var pen = new Pen(Rgb(color), 0.5f)) g.DrawLines(pen, p);
        }

        private static void Rect(Graphics g, int color, int x, int y, int w, int h)
        {
            using (var b = new SolidBrush(Rgb(color))) g.FillRectangle(b, x, y, w, h);
        }
    }
}
