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
        private readonly Rectangle _roomBounds = new Rectangle(32, 42, PixelW - 64, PixelH - 68);

        public RectangleF ShopZone => new RectangleF(66f, 92f, 78f, 46f);
        public RectangleF MapZone => new RectangleF(168f, 82f, 64f, 44f);
        public RectangleF DummyZone => new RectangleF(246f, 152f, 24f, 26f);
        public RectangleF PortalZone => new RectangleF(302f, 122f, 54f, 60f);

        public void ClampPosition(ref float x, ref float y, float w, float h)
        {
            x = Math.Max(_roomBounds.Left, Math.Min(_roomBounds.Right - w, x));
            y = Math.Max(_roomBounds.Top + 14f, Math.Min(_roomBounds.Bottom - h, y));

            // Коллизия с прилавком магазина и столом карты
            var player = new RectangleF(x, y, w, h);
            var shopSolid = new RectangleF(ShopZone.X, ShopZone.Y, ShopZone.Width, 26f);
            if (player.IntersectsWith(shopSolid))
            {
                if (player.Bottom - shopSolid.Top < shopSolid.Bottom - player.Top)
                    y = shopSolid.Top - h;
                else
                    y = shopSolid.Bottom;
            }

            var mapSolid = new RectangleF(MapZone.X + 4f, MapZone.Y + 4f, MapZone.Width - 8f, MapZone.Height - 10f);
            player = new RectangleF(x, y, w, h);
            if (player.IntersectsWith(mapSolid))
            {
                if (player.Bottom - mapSolid.Top < mapSolid.Bottom - player.Top)
                    y = mapSolid.Top - h;
                else
                    y = mapSolid.Bottom;
            }
        }

        public int DetectInteractZone(float px, float py, float pw, float ph)
        {
            var reach = new RectangleF(px - 14f, py - 14f, pw + 28f, ph + 28f);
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
            float vx,
            float vy,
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
                g.Clear(Color.FromArgb(12, 10, 18));
                g.SmoothingMode = SmoothingMode.None;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;

                DrawTileFloor(g);
                DrawRoomWalls(g, animTime);
                DrawCarpet(g);

                DrawShop(g, interactId == 1);
                DrawMapTable(g, interactId == 2);
                DrawDummy(g, dummyHits, dummyHurtTimer, animTime);
                DrawPortal(g, interactId == 3, animTime);
                DrawHeroMiniature(g, px, py, vx, vy, facingX, facingY, animTime, slashActive);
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
                    Color baseCol = alt ? Color.FromArgb(46, 41, 62) : Color.FromArgb(39, 35, 53);
                    using (var br = new SolidBrush(baseCol))
                        g.FillRectangle(br, x, y, tile, tile);
                    using (var hi = new Pen(Color.FromArgb(58, 52, 76), 1))
                        g.DrawLine(hi, x + 1, y + 1, x + tile - 2, y + 1);
                    using (var sh = new Pen(Color.FromArgb(22, 19, 30), 1))
                        g.DrawRectangle(sh, x, y, tile, tile);
                }
            }
        }

        private void DrawRoomWalls(Graphics g, float t)
        {
            using (var wallTop = new SolidBrush(Color.FromArgb(74, 63, 88)))
            using (var wallFront = new SolidBrush(Color.FromArgb(45, 38, 56)))
            using (var trim = new Pen(Color.FromArgb(118, 102, 138), 1))
            {
                g.FillRectangle(wallTop, 16, 12, PixelW - 32, 26);
                g.FillRectangle(wallFront, 16, 36, PixelW - 32, 8);
                g.DrawLine(trim, 16, 12, PixelW - 17, 12);
                g.DrawLine(trim, 16, 36, PixelW - 17, 36);

                g.FillRectangle(wallTop, 16, 12, 16, PixelH - 24);
                g.FillRectangle(wallTop, PixelW - 32, 12, 16, PixelH - 24);
                g.FillRectangle(wallFront, 16, PixelH - 26, PixelW - 32, 14);
            }

            DrawTorch(g, 88, 22, t);
            DrawTorch(g, 200, 22, t);
            DrawTorch(g, 312, 22, t);
        }

        private static void DrawTorch(Graphics g, int x, int y, float t)
        {
            int flicker = (int)(Math.Sin(t * 10f + x) * 1.5f);
            using (var glow = new SolidBrush(Color.FromArgb(45, 255, 165, 60)))
                g.FillEllipse(glow, x - 9, y - 6, 22, 22);
            g.FillRectangle(Brushes.SaddleBrown, x, y + 6, 4, 9);
            g.FillRectangle(Brushes.OrangeRed, x - 1, y + flicker, 6, 6);
            g.FillRectangle(Brushes.Gold, x, y + 1 + flicker, 4, 3);
        }

        private void DrawCarpet(Graphics g)
        {
            using (var shadow = new SolidBrush(Color.FromArgb(65, 0, 0, 0)))
                g.FillRectangle(shadow, 186, 128, 34, 122);
            using (var br = new SolidBrush(Color.FromArgb(128, 32, 48)))
                g.FillRectangle(br, 184, 124, 32, 120);
            using (var border = new Pen(Color.FromArgb(220, 178, 72), 2))
                g.DrawRectangle(border, 185, 125, 30, 118);
            using (var inner = new Pen(Color.FromArgb(170, 62, 74), 1))
                g.DrawRectangle(inner, 189, 130, 22, 108);
        }

        private void DrawShop(Graphics g, bool active)
        {
            var r = ShopZone;
            using (var shadow = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
                g.FillRectangle(shadow, r.X + 3, r.Y + 4, r.Width, r.Height);
            using (var br = new SolidBrush(Color.FromArgb(106, 66, 40)))
                g.FillRectangle(br, r.X, r.Y + 6, r.Width, r.Height - 6);
            using (var awning = new SolidBrush(active ? Color.FromArgb(238, 194, 72) : Color.FromArgb(168, 48, 56)))
                g.FillRectangle(awning, r.X - 3, r.Y - 10, r.Width + 6, 15);
            using (var stripe = new SolidBrush(Color.FromArgb(238, 224, 190)))
            {
                for (float sx = r.X + 6; sx < r.Right - 6; sx += 18)
                    g.FillRectangle(stripe, sx, r.Y - 10, 6, 15);
            }
            g.DrawRectangle(active ? Pens.Cyan : Pens.Black, r.X - 3, r.Y - 10, r.Width + 6, r.Height + 10);
            g.DrawString("SHOP", SystemFonts.DefaultFont, Brushes.White, r.X + 20, r.Y - 9);
        }

        private void DrawMapTable(Graphics g, bool active)
        {
            var r = MapZone;
            using (var shadow = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
                g.FillRectangle(shadow, r.X + 3, r.Y + 4, r.Width, r.Height);
            using (var br = new SolidBrush(Color.FromArgb(88, 58, 38)))
                g.FillRectangle(br, r.X, r.Y, r.Width, r.Height);
            using (var paper = new SolidBrush(Color.FromArgb(228, 206, 156)))
                g.FillRectangle(paper, r.X + 7, r.Y + 7, r.Width - 14, r.Height - 14);
            using (var ink = new Pen(Color.FromArgb(158, 42, 42), 1.5f))
            {
                g.DrawLine(ink, r.X + 14, r.Y + 30, r.X + 34, r.Y + 18);
                g.DrawLine(ink, r.X + 34, r.Y + 18, r.Right - 14, r.Y + 26);
            }
            g.DrawRectangle(active ? Pens.Cyan : Pens.Black, r.X, r.Y, r.Width, r.Height);
            g.DrawString("MAP", SystemFonts.DefaultFont, Brushes.DarkRed, r.X + 18, r.Y + 9);
        }

        private void DrawDummy(Graphics g, int hits, float hurtTimer, float animTime)
        {
            var r = DummyZone;
            float shake = hurtTimer > 0f ? (float)Math.Sin(animTime * 85f) * 3f : 0f;
            using (var sh = new SolidBrush(Color.FromArgb(95, 0, 0, 0)))
                g.FillEllipse(sh, r.X + 2, r.Bottom - 6, r.Width - 4, 7);
            g.FillRectangle(Brushes.SaddleBrown, r.X + 10 + shake, r.Y + 10, 4, 14);
            g.FillRectangle(hurtTimer > 0f ? Brushes.White : Brushes.SandyBrown, r.X + 3 + shake, r.Y + 6, r.Width - 6, 10);
            g.FillEllipse(hurtTimer > 0f ? Brushes.White : Brushes.NavajoWhite, r.X + 6 + shake, r.Y - 4, 12, 10);
            if (hits > 0)
                g.DrawString(hits.ToString(), SystemFonts.DefaultFont, Brushes.Gold, r.X + 6, r.Y - 17);
        }

        private void DrawPortal(Graphics g, bool active, float animTime)
        {
            var r = PortalZone;
            float pulse = (float)Math.Sin(animTime * 5.5f) * 2.5f;
            using (var aura = new SolidBrush(Color.FromArgb(active ? 85 : 45, 68, 224, 210)))
                g.FillEllipse(aura, r.X - 6 - pulse, r.Y - 6 - pulse, r.Width + 12 + pulse * 2, r.Height + 12 + pulse * 2);
            using (var rim = new SolidBrush(active ? Color.Aqua : Color.FromArgb(52, 178, 214)))
                g.FillEllipse(rim, r.X, r.Y, r.Width, r.Height);
            using (var core = new SolidBrush(Color.FromArgb(18, 26, 52)))
                g.FillEllipse(core, r.X + 7, r.Y + 8, r.Width - 14, r.Height - 16);
            g.DrawEllipse(active ? Pens.White : Pens.Turquoise, r.X + 3, r.Y + 4, r.Width - 6, r.Height - 8);
            g.DrawString("RUN", SystemFonts.DefaultFont, Brushes.Aqua, r.X + 15, r.Y - 15);
        }

        private void DrawHeroMiniature(Graphics g, float px, float py, float vx, float vy, int facingX, int facingY, float animTime, bool slashActive)
        {
            using (var sh = new SolidBrush(Color.FromArgb(105, 0, 0, 0)))
                g.FillEllipse(sh, px + 2f, py + 17f, 14f, 6f);

            // Масштабируем оригинального героя из HeroRenderer в миниатюру для лобби
            const float scale = 0.52f;
            float drawW = 34f * scale;
            float drawH = 42f * scale;
            float drawX = px + (18f - drawW) * 0.5f;
            float drawY = py + (22f - drawH);

            bool moving = Math.Abs(vx) > 0.1f || Math.Abs(vy) > 0.1f;
            float bob = moving ? (float)Math.Abs(Math.Sin(animTime * 11f)) * 2f : 0f;

            var st = g.Save();
            g.TranslateTransform(drawX, drawY - bob);
            g.ScaleTransform(scale, scale);

            Color accent = facingY < 0 ? Color.MediumSlateBlue : Color.Crimson;
            HeroRenderer.Draw(g, 0f, 0f, facingX >= 0 ? 1 : -1, moving ? facingX * 2f : 0f, 0f, true, false, false, animTime, accent);

            if (slashActive)
            {
                using (var pen = new Pen(Color.Gold, 4f))
                {
                    float sx = facingX >= 0 ? 28f : -22f;
                    g.DrawArc(pen, sx, 4f, 26f, 28f, facingX >= 0 ? -75f : 105f, 150f);
                }
            }

            g.Restore(st);
        }

        private void DrawPixelHud(Graphics g, int unlockedLevel, int maxLevels, int coins, string prompt)
        {
            using (var bar = new SolidBrush(Color.FromArgb(215, 14, 12, 22)))
                g.FillRectangle(bar, 16, 2, 235, 13);
            g.DrawString($"LV {unlockedLevel}/{maxLevels}  COINS {coins}", SystemFonts.DefaultFont, Brushes.Gold, 21, 1);

            if (!string.IsNullOrEmpty(prompt))
            {
                using (var bg = new SolidBrush(Color.FromArgb(225, 14, 12, 22)))
                    g.FillRectangle(bg, 108, PixelH - 22, 184, 16);
                g.DrawRectangle(Pens.Turquoise, 108, PixelH - 22, 184, 16);
                g.DrawString(prompt, SystemFonts.DefaultFont, Brushes.White, 114, PixelH - 21);
            }
        }

        public void Dispose()
        {
            _buffer.Dispose();
        }
    }
}
