using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WindowsFormsApp1
{
    public sealed class LobbyTopDownRenderer : IDisposable
    {
        private const int PixelW = 400;
        private const int PixelH = 300;

        private readonly Bitmap _buffer = new Bitmap(PixelW, PixelH);
        private readonly Rectangle _roomBounds = new Rectangle(32, 36, PixelW - 64, PixelH - 64);

        public RectangleF ShopZone => new RectangleF(76f, 92f, 68f, 44f);
        public RectangleF MapZone => new RectangleF(172f, 84f, 56f, 42f);
        public RectangleF DummyZone => new RectangleF(248f, 152f, 24f, 24f);
        public RectangleF PortalZone => new RectangleF(302f, 126f, 52f, 56f);

        public void ClampPosition(ref float x, ref float y, float w, float h)
        {
            x = Math.Max(_roomBounds.Left, Math.Min(_roomBounds.Right - w, x));
            y = Math.Max(_roomBounds.Top + 18f, Math.Min(_roomBounds.Bottom - h, y));

            // Простая коллизия со стойкой магазина и манекеном
            var player = new RectangleF(x, y, w, h);
            var shopSolid = new RectangleF(ShopZone.X, ShopZone.Y, ShopZone.Width, 24f);
            if (player.IntersectsWith(shopSolid))
            {
                float overlapTop = player.Bottom - shopSolid.Top;
                float overlapBot = shopSolid.Bottom - player.Top;
                if (overlapTop < overlapBot) y = shopSolid.Top - h;
                else y = shopSolid.Bottom;
            }
        }

        public int DetectInteractZone(float px, float py, float pw, float ph)
        {
            var reach = new RectangleF(px - 12f, py - 12f, pw + 24f, ph + 24f);
            if (reach.IntersectsWith(ShopZone)) return 1;
            if (reach.IntersectsWith(MapZone)) return 2;
            if (reach.IntersectsWith(PortalZone)) return 3;
            return 0;
        }

        public void Draw(
            Graphics target,
            RectangleF viewport,
            float px,
            float py,
            int facingX,
            int facingY,
            float animTime,
            int interactId,
            int dummyHits,
            float dummyHurtTimer,
            bool slashActive,
            int unlockedLevel,
            int maxLevels,
            int coins,
            string prompt)
        {
            using (var g = Graphics.FromImage(_buffer))
            {
                g.Clear(Color.FromArgb(16, 14, 22));
                g.SmoothingMode = SmoothingMode.None;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;

                DrawTileFloor(g);
                DrawRoomWalls(g);
                DrawCarpet(g);

                // Порядок отрисовки по Y для эффекта 2.5D
                DrawShop(g, interactId == 1);
                DrawMapTable(g, interactId == 2);
                DrawDummy(g, dummyHits, dummyHurtTimer, animTime);
                DrawPortal(g, interactId == 3, animTime);
                DrawHeroTopDown(g, px, py, facingX, facingY, animTime, slashActive);
                DrawPixelHud(g, unlockedLevel, maxLevels, coins, prompt);
            }

            var prevInterp = target.InterpolationMode;
            var prevOffset = target.PixelOffsetMode;
            var prevSmooth = target.SmoothingMode;

            target.InterpolationMode = InterpolationMode.NearestNeighbor;
            target.PixelOffsetMode = PixelOffsetMode.Half;
            target.SmoothingMode = SmoothingMode.None;
            target.DrawImage(_buffer, viewport);

            target.InterpolationMode = prevInterp;
            target.PixelOffsetMode = prevOffset;
            target.SmoothingMode = prevSmooth;
        }

        private void DrawTileFloor(Graphics g)
        {
            const int tile = 16;
            for (int y = _roomBounds.Top; y < _roomBounds.Bottom; y += tile)
            {
                for (int x = _roomBounds.Left; x < _roomBounds.Right; x += tile)
                {
                    bool alt = ((x / tile) + (y / tile)) % 2 == 0;
                    using (var br = new SolidBrush(alt ? Color.FromArgb(44, 40, 54) : Color.FromArgb(38, 35, 48)))
                        g.FillRectangle(br, x, y, tile, tile);
                    g.DrawRectangle(Pens.Black, x, y, tile, tile);
                }
            }
        }

        private void DrawRoomWalls(Graphics g)
        {
            using (var wallTop = new SolidBrush(Color.FromArgb(72, 62, 78)))
            using (var wallFront = new SolidBrush(Color.FromArgb(48, 41, 56)))
            {
                g.FillRectangle(wallTop, 16, 12, PixelW - 32, 24);
                g.FillRectangle(wallFront, 16, 32, PixelW - 32, 8);
                g.FillRectangle(wallTop, 16, 12, 16, PixelH - 24);
                g.FillRectangle(wallTop, PixelW - 32, 12, 16, PixelH - 24);
                g.FillRectangle(wallFront, 16, PixelH - 28, PixelW - 32, 16);
            }

            // Пиксельные факелы
            DrawTorch(g, 88, 22, animTimeFallback());
            DrawTorch(g, 200, 22, animTimeFallback());
            DrawTorch(g, 312, 22, animTimeFallback());
        }

        private static float animTimeFallback() => Environment.TickCount * 0.008f;

        private static void DrawTorch(Graphics g, int x, int y, float t)
        {
            int flicker = (int)(Math.Sin(t * 9f + x) * 2f);
            g.FillRectangle(Brushes.SaddleBrown, x, y + 6, 4, 8);
            g.FillRectangle(Brushes.Orange, x - 1, y + flicker, 6, 6);
            g.FillRectangle(Brushes.Yellow, x, y + 1 + flicker, 4, 3);
        }

        private void DrawCarpet(Graphics g)
        {
            using (var br = new SolidBrush(Color.FromArgb(118, 34, 44)))
                g.FillRectangle(br, 184, 124, 32, 120);
            using (var border = new Pen(Color.FromArgb(204, 164, 68), 2))
                g.DrawRectangle(border, 186, 126, 28, 116);
        }

        private void DrawShop(Graphics g, bool active)
        {
            var r = ShopZone;
            using (var br = new SolidBrush(Color.FromArgb(108, 68, 40)))
                g.FillRectangle(br, r.X, r.Y, r.Width, r.Height);
            using (var awning = new SolidBrush(active ? Color.FromArgb(235, 190, 70) : Color.FromArgb(165, 52, 52)))
                g.FillRectangle(awning, r.X - 4, r.Y - 12, r.Width + 8, 14);
            g.DrawRectangle(active ? Pens.Cyan : Pens.Black, r.X, r.Y - 12, r.Width, r.Height + 12);
            g.DrawString("SHOP", SystemFonts.DefaultFont, Brushes.White, r.X + 14, r.Y - 11);
        }

        private void DrawMapTable(Graphics g, bool active)
        {
            var r = MapZone;
            using (var br = new SolidBrush(Color.FromArgb(86, 58, 38)))
                g.FillRectangle(br, r.X, r.Y, r.Width, r.Height);
            g.FillRectangle(Brushes.NavajoWhite, r.X + 8, r.Y + 8, r.Width - 16, r.Height - 16);
            g.DrawRectangle(active ? Pens.Cyan : Pens.Black, r.X, r.Y, r.Width, r.Height);
            g.DrawString("MAP", SystemFonts.DefaultFont, Brushes.DarkRed, r.X + 14, r.Y + 12);
        }

        private void DrawDummy(Graphics g, int hits, float hurtTimer, float animTime)
        {
            var r = DummyZone;
            float shake = hurtTimer > 0f ? (float)Math.Sin(animTime * 80f) * 3f : 0f;
            g.FillEllipse(Brushes.Black, r.X + 2, r.Y + r.Height - 6, r.Width - 4, 8);
            g.FillRectangle(hurtTimer > 0f ? Brushes.White : Brushes.SandyBrown, r.X + 4 + shake, r.Y + 4, r.Width - 8, r.Height - 8);
            if (hits > 0)
                g.DrawString(hits.ToString(), SystemFonts.DefaultFont, Brushes.Gold, r.X + 4, r.Y - 14);
        }

        private void DrawPortal(Graphics g, bool active, float animTime)
        {
            var r = PortalZone;
            int pulse = (int)(Math.Sin(animTime * 6f) * 3f);
            using (var outer = new SolidBrush(active ? Color.FromArgb(90, 255, 235) : Color.FromArgb(56, 175, 210)))
                g.FillEllipse(outer, r.X - pulse, r.Y - pulse, r.Width + pulse * 2, r.Height + pulse * 2);
            using (var inner = new SolidBrush(Color.FromArgb(20, 28, 56)))
                g.FillEllipse(inner, r.X + 8, r.Y + 8, r.Width - 16, r.Height - 16);
            g.DrawString("RUN", SystemFonts.DefaultFont, Brushes.Aqua, r.X + 14, r.Y - 14);
        }

        private void DrawHeroTopDown(Graphics g, float px, float py, int facingX, int facingY, float animTime, bool slashActive)
        {
            // Тень под ногами
            g.FillEllipse(Brushes.Black, px + 2, py + 16, 14, 7);
            // Тело и шлем в пиксельном стиле
            g.FillRectangle(Brushes.Teal, px + 2, py + 6, 14, 14);
            g.FillRectangle(Brushes.Silver, px + 3, py, 12, 9);
            // Глаза по направлению взгляда
            int ex = facingX > 0 ? 10 : (facingX < 0 ? 4 : 7);
            int ey = facingY < 0 ? 2 : 5;
            g.FillRectangle(Brushes.White, px + ex, py + ey, 3, 2);

            if (slashActive)
            {
                float sx = px + (facingX >= 0 ? 16 : -14);
                float sy = py + (facingY != 0 ? facingY * 8 : 2);
                using (var pen = new Pen(Color.Gold, 3f))
                    g.DrawArc(pen, sx, sy, 16, 16, -60, 120);
            }
        }

        private void DrawPixelHud(Graphics g, int unlockedLevel, int maxLevels, int coins, string prompt)
        {
            g.FillRectangle(Brushes.Black, 16, 2, 230, 12);
            g.DrawString($"LV {unlockedLevel}/{maxLevels}  COINS {coins}", SystemFonts.DefaultFont, Brushes.Gold, 20, 1);

            if (!string.IsNullOrEmpty(prompt))
            {
                g.FillRectangle(Brushes.Black, 110, PixelH - 22, 180, 16);
                g.DrawString(prompt, SystemFonts.DefaultFont, Brushes.Cyan, 116, PixelH - 21);
            }
        }

        public void Dispose()
        {
            _buffer.Dispose();
        }
    }
}
