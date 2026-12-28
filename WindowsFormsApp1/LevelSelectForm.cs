using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public sealed partial class LevelSelectForm : Form
    {
        private sealed class LevelTile
        {
            public int Level;
            public RectangleF Rect;
            public bool Unlocked;
            public bool Completed;
            public int Stars;
            public int Best;
            public bool Hovered;
            public float Tilt;
            public float TiltVel;
        }

        private sealed class ActionSign
        {
            public string Text;
            public RectangleF Rect;
            public Color BaseTop;
            public Color BaseBot;
            public Color TextColor;
            public bool Hovered;
            public Action OnClick;
        }

        private readonly Timer _timer;
        private readonly Stopwatch _sw = new Stopwatch();
        private double _lastTime;
        private float _animTime;
        private readonly CastleBackground _bg;

        private readonly List<LevelTile> _tiles = new List<LevelTile>();
        private readonly List<ActionSign> _actions = new List<ActionSign>();

        private const float VirtualW = 1067f;
        private const float VirtualH = 600f;

        private readonly Color _woodTop = Color.FromArgb(64, 52, 46);
        private readonly Color _woodBot = Color.FromArgb(38, 30, 28);
        private readonly Color _woodBorder = Color.FromArgb(18, 14, 16);
        private readonly Color _woodGrain = Color.FromArgb(85, 22, 16, 14);
        private readonly Color _ironLight = Color.FromArgb(110, 118, 128);
        private readonly Color _ironDark = Color.FromArgb(36, 40, 48);
        private readonly Color _accentGlow = Color.FromArgb(68, 224, 210);

        private readonly Font _headerFont = new Font("Georgia", 30f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _subFont = new Font("Consolas", 13.5f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _tileTitleFont = new Font("Georgia", 16f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _tileInfoFont = new Font("Consolas", 11.5f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _btnFont = new Font("Georgia", 14.5f, FontStyle.Bold, GraphicsUnit.Pixel);

        public LevelSelectForm()
        {
            Text = "Mini Mario — Выбор уровня";
            DoubleBuffered = true;
            KeyPreview = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(14, 12, 20);
            ClientSize = new Size(1067, 600);

            GameProgress.Load();
            GameSettings.Load();
            _bg = new CastleBackground(1);

            BuildLayout();
            RefreshUi();

            _sw.Start();
            _lastTime = _sw.Elapsed.TotalSeconds;
            _timer = new Timer { Interval = 16 };
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            GameSettings.ApplyWindow(this);
        }

        private void BuildLayout()
        {
            _tiles.Clear();
            _actions.Clear();

            int cols = 5;
            float tileW = 176f;
            float tileH = 112f;
            float gapX = 20f;
            float gapY = 22f;
            float totalW = cols * tileW + (cols - 1) * gapX;
            float startX = (VirtualW - totalW) * 0.5f;
            float startY = 152f;

            for (int i = 0; i < GameProgress.MaxLevels; i++)
            {
                int col = i % cols;
                int row = i / cols;
                _tiles.Add(new LevelTile
                {
                    Level = i + 1,
                    Rect = new RectangleF(startX + col * (tileW + gapX), startY + row * (tileH + gapY), tileW, tileH)
                });
            }

            float btnY = 442f;
            float btnW = 186f;
            float btnH = 48f;
            float btnGap = 24f;
            float totalBtnW = 4 * btnW + 3 * btnGap;
            float btnStartX = (VirtualW - totalBtnW) * 0.5f;

            _actions.Add(new ActionSign
            {
                Text = "НАЗАД",
                Rect = new RectangleF(btnStartX + 0 * (btnW + btnGap), btnY, btnW, btnH),
                BaseTop = Color.FromArgb(72, 78, 92),
                BaseBot = Color.FromArgb(42, 46, 56),
                TextColor = Color.FromArgb(238, 232, 224),
                OnClick = Close
            });

            _actions.Add(new ActionSign
            {
                Text = "МАГАЗИН",
                Rect = new RectangleF(btnStartX + 1 * (btnW + btnGap), btnY, btnW, btnH),
                BaseTop = Color.FromArgb(145, 112, 32),
                BaseBot = Color.FromArgb(88, 64, 16),
                TextColor = Color.Gold,
                OnClick = OpenShop
            });

            _actions.Add(new ActionSign
            {
                Text = "КАРТА ЛОКАЦИЙ",
                Rect = new RectangleF(btnStartX + 2 * (btnW + btnGap), btnY, btnW, btnH),
                BaseTop = Color.FromArgb(86, 66, 132),
                BaseBot = Color.FromArgb(48, 36, 80),
                TextColor = Color.FromArgb(225, 215, 255),
                OnClick = OpenWorldMap
            });

            _actions.Add(new ActionSign
            {
                Text = "СБРОСИТЬ ПРОГРЕСС",
                Rect = new RectangleF(btnStartX + 3 * (btnW + btnGap), btnY, btnW, btnH),
                BaseTop = Color.FromArgb(132, 42, 48),
                BaseBot = Color.FromArgb(76, 22, 26),
                TextColor = Color.FromArgb(255, 225, 225),
                OnClick = ResetProgress
            });
        }

        private void RefreshUi()
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                var t = _tiles[i];
                int lvl = t.Level;
                t.Unlocked = lvl <= GameProgress.UnlockedLevel;
                t.Completed = GameProgress.LevelCompleted[lvl];
                t.Stars = GameProgress.LevelStars[lvl];
                t.Best = GameProgress.LevelBestScores[lvl];
            }
        }

        private void OpenLevel(int level)
        {
            Hide();
            using (var game = new Form1(level))
                game.ShowDialog(this);
            GameProgress.Load();
            RefreshUi();
            Show();
            Activate();
        }

        private void OpenShop()
        {
            Hide();
            using (var shop = new ShopForm())
                shop.ShowDialog(this);
            GameProgress.Load();
            RefreshUi();
            Show();
            Activate();
        }

        private void OpenWorldMap()
        {
            Hide();
            using (var map = new WorldMapForm())
                map.ShowDialog(this);
            GameProgress.Load();
            RefreshUi();
            Show();
            Activate();
        }

        private void ResetProgress()
        {
            var res = MessageBox.Show(
                "Сбросить весь прогресс, монеты и улучшения?",
                "Подтверждение",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (res != DialogResult.Yes) return;

            GameProgress.Reset();
            RefreshUi();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            double now = _sw.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.05, now - _lastTime);
            _lastTime = now;
            _animTime += dt;

            for (int i = 0; i < _tiles.Count; i++)
            {
                var t = _tiles[i];
                float targetAngle = t.Hovered && t.Unlocked ? (float)Math.Sin(_animTime * 7.5f + i) * 2.2f : 0f;
                float force = (targetAngle - t.Tilt) * 120f;
                t.TiltVel += force * dt;
                t.TiltVel *= (float)Math.Pow(0.08, dt);
                t.Tilt += t.TiltVel * dt;
            }

            Invalidate();
        }

        private RectangleF GetViewportRect()
        {
            float cw = Math.Max(1f, ClientSize.Width);
            float ch = Math.Max(1f, ClientSize.Height);
            float scale = Math.Min(cw / VirtualW, ch / VirtualH);
            float vw = VirtualW * scale;
            float vh = VirtualH * scale;
            return new RectangleF((cw - vw) * 0.5f, (ch - vh) * 0.5f, vw, vh);
        }

        private PointF ScreenToVirtual(Point p)
        {
            var vp = GetViewportRect();
            float scale = vp.Width / VirtualW;
            return new PointF((p.X - vp.X) / scale, (p.Y - vp.Y) / scale);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            PointF pt = ScreenToVirtual(e.Location);
            bool anyHover = false;

            for (int i = 0; i < _tiles.Count; i++)
            {
                var t = _tiles[i];
                bool nowHover = t.Unlocked && t.Rect.Contains(pt);
                if (nowHover && !t.Hovered)
                    t.TiltVel = (pt.X < t.Rect.X + t.Rect.Width * 0.5f) ? 10f : -10f;
                t.Hovered = nowHover;
                if (nowHover) anyHover = true;
            }

            for (int i = 0; i < _actions.Count; i++)
            {
                var a = _actions[i];
                a.Hovered = a.Rect.Contains(pt);
                if (a.Hovered) anyHover = true;
            }

            Cursor = anyHover ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            PointF pt = ScreenToVirtual(e.Location);

            for (int i = 0; i < _tiles.Count; i++)
            {
                var t = _tiles[i];
                if (t.Unlocked && t.Rect.Contains(pt))
                {
                    if (GameSettings.Sound) GameAudio.PlayCoin();
                    OpenLevel(t.Level);
                    return;
                }
            }

            for (int i = 0; i < _actions.Count; i++)
            {
                var a = _actions[i];
                if (a.Rect.Contains(pt))
                {
                    if (GameSettings.Sound) GameAudio.PlayCoin();
                    a.OnClick?.Invoke();
                    return;
                }
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
            else if (e.KeyCode == Keys.F11)
            {
                GameSettings.Fullscreen = !GameSettings.Fullscreen;
                GameSettings.Save();
                GameSettings.ApplyWindow(this);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(Color.Black);

            var vp = GetViewportRect();
            float scale = vp.Width / VirtualW;

            var state = g.Save();
            g.TranslateTransform(vp.X, vp.Y);
            g.ScaleTransform(scale, scale);
            g.IntersectClip(new RectangleF(0f, 0f, VirtualW, VirtualH));

            g.SmoothingMode = SmoothingMode.None;
            _bg?.Draw(g, _animTime * 18f, _animTime, VirtualW);

            using (var darkOverlay = new SolidBrush(Color.FromArgb(120, 8, 6, 14)))
                g.FillRectangle(darkOverlay, 0f, 0f, VirtualW, VirtualH);

            g.SmoothingMode = SmoothingMode.AntiAlias;

            DrawIronWoodBeam(g, 80f, 24f, VirtualW - 160f, 88f);

            string title = "ВЫБОР УРОВНЯ";
            var tSize = g.MeasureString(title, _headerFont);
            using (var tb = new SolidBrush(Color.FromArgb(240, 224, 185)))
                g.DrawString(title, _headerFont, tb, (VirtualW - tSize.Width) * 0.5f, 32f);

            int totalStars = 0;
            for (int i = 1; i <= GameProgress.MaxLevels; i++) totalStars += GameProgress.LevelStars[i];
            string stats = $"Рекорд: {GameProgress.BestScore}   |   Монеты: {GameProgress.Coins}   |   Открыто: {GameProgress.UnlockedLevel}/{GameProgress.MaxLevels}   |   Звёзды: {totalStars}/{GameProgress.MaxLevels * 3}";
            var sSize = g.MeasureString(stats, _subFont);
            using (var sb = new SolidBrush(Color.FromArgb(215, 225, 235)))
                g.DrawString(stats, _subFont, sb, (VirtualW - sSize.Width) * 0.5f, 78f);

            for (int i = 0; i < _tiles.Count; i++)
            {
                var r = _tiles[i].Rect;
                DrawChain(g, r.Left + 26f, 110f, r.Top + 6f);
                DrawChain(g, r.Right - 26f, 110f, r.Top + 6f);
            }

            for (int i = 0; i < _tiles.Count; i++)
                DrawLevelTile(g, _tiles[i]);

            for (int i = 0; i < _actions.Count; i++)
                DrawActionSign(g, _actions[i]);

            string hint = "Esc — Назад в меню   |   F11 — Полный экран";
            var hSize = g.MeasureString(hint, _tileInfoFont);
            using (var hb = new SolidBrush(Color.FromArgb(180, 200, 210, 220)))
                g.DrawString(hint, _tileInfoFont, hb, VirtualW - hSize.Width - 24f, VirtualH - 30f);

            g.Restore(state);
        }

        private void DrawLevelTile(Graphics g, LevelTile t)
        {
            var st = g.Save();
            float cx = t.Rect.X + t.Rect.Width * 0.5f;
            float cy = t.Rect.Y + 6f;
            g.TranslateTransform(cx, cy);
            g.RotateTransform(t.Tilt);
            g.TranslateTransform(-cx, -cy);

            var r = t.Rect;

            if (t.Hovered && t.Unlocked)
            {
                using (var glow = new Pen(Color.FromArgb(150, _accentGlow), 5f))
                    g.DrawRectangle(glow, r.X - 2f, r.Y - 2f, r.Width + 4f, r.Height + 4f);
            }

            using (var sh = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
                g.FillRectangle(sh, r.X + 4f, r.Y + 6f, r.Width, r.Height);

            Color top = !t.Unlocked
                ? Color.FromArgb(36, 34, 40)
                : (t.Completed ? Color.FromArgb(44, 96, 66) : (t.Hovered ? Color.FromArgb(84, 72, 68) : _woodTop));
            Color bot = !t.Unlocked
                ? Color.FromArgb(24, 22, 28)
                : (t.Completed ? Color.FromArgb(26, 58, 40) : (t.Hovered ? Color.FromArgb(52, 42, 44) : _woodBot));

            using (var br = new LinearGradientBrush(r, top, bot, 90f))
            using (var pen = new Pen(t.Hovered && t.Unlocked ? _accentGlow : _woodBorder, 2.5f))
            {
                g.FillRectangle(br, r);
                g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
            }

            using (var gp = new Pen(_woodGrain, 1.6f))
                g.DrawLine(gp, r.X + 12f, r.Y + r.Height * 0.55f, r.Right - 12f, r.Y + r.Height * 0.58f);

            DrawRivet(g, r.X + 10f, r.Y + 12f);
            DrawRivet(g, r.Right - 10f, r.Y + 12f);

            string title = $"Уровень {t.Level}";
            var ts = g.MeasureString(title, _tileTitleFont);
            using (var tb = new SolidBrush(t.Unlocked ? (t.Hovered ? _accentGlow : Color.FromArgb(240, 234, 224)) : Color.Gray))
                g.DrawString(title, _tileTitleFont, tb, r.X + (r.Width - ts.Width) * 0.5f, r.Y + 18f);

            string status = !t.Unlocked ? "ЗАКРЫТ" : (t.Completed ? "ПРОЙДЕН" : "ОТКРЫТ");
            string stars = new string('★', t.Stars) + new string('☆', 3 - t.Stars);
            string info = t.Unlocked ? $"{status}\n{stars}\nРекорд: {t.Best}" : "ЗАКРЫТ\n☆☆☆\nПройди пред.";

            var isz = g.MeasureString(info, _tileInfoFont);
            using (var ib = new SolidBrush(t.Unlocked ? Color.FromArgb(225, 230, 235) : Color.DarkGray))
                g.DrawString(info, _tileInfoFont, ib, r.X + (r.Width - isz.Width) * 0.5f, r.Y + 46f);

            g.Restore(st);
        }

        private void DrawActionSign(Graphics g, ActionSign a)
        {
            var r = a.Rect;
            if (a.Hovered)
            {
                using (var glow = new Pen(Color.FromArgb(145, _accentGlow), 5f))
                    g.DrawRectangle(glow, r.X - 2f, r.Y - 2f, r.Width + 4f, r.Height + 4f);
            }

            using (var sh = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
                g.FillRectangle(sh, r.X + 4f, r.Y + 5f, r.Width, r.Height);

            using (var br = new LinearGradientBrush(r, a.BaseTop, a.BaseBot, 90f))
            using (var pen = new Pen(a.Hovered ? _accentGlow : _woodBorder, 2.5f))
            {
                g.FillRectangle(br, r);
                g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
            }

            DrawRivet(g, r.X + 10f, r.Y + r.Height * 0.5f);
            DrawRivet(g, r.Right - 10f, r.Y + r.Height * 0.5f);

            var ts = g.MeasureString(a.Text, _btnFont);
            using (var tb = new SolidBrush(a.Hovered ? _accentGlow : a.TextColor))
                g.DrawString(a.Text, _btnFont, tb, r.X + (r.Width - ts.Width) * 0.5f, r.Y + (r.Height - ts.Height) * 0.5f + 1f);
        }

        private void DrawIronWoodBeam(Graphics g, float x, float y, float w, float h)
        {
            var r = new RectangleF(x, y, w, h);
            using (var br = new LinearGradientBrush(r, _woodTop, _woodBot, 90f))
            using (var pen = new Pen(_woodBorder, 3f))
            {
                g.FillRectangle(br, r);
                g.DrawRectangle(pen, x, y, w, h);
            }
            DrawRivet(g, x + 18f, y + 18f);
            DrawRivet(g, x + 18f, y + h - 18f);
            DrawRivet(g, x + w - 18f, y + 18f);
            DrawRivet(g, x + w - 18f, y + h - 18f);
        }

        private void DrawRivet(Graphics g, float cx, float cy)
        {
            using (var pen = new Pen(_woodBorder, 1.5f))
            using (var br = new SolidBrush(_ironLight))
            {
                g.FillEllipse(br, cx - 4f, cy - 4f, 8f, 8f);
                g.DrawEllipse(pen, cx - 4f, cy - 4f, 8f, 8f);
            }
        }

        private void DrawChain(Graphics g, float cx, float y1, float y2)
        {
            float step = 11f;
            using (var dark = new Pen(_woodBorder, 3.5f))
            using (var light = new Pen(_ironLight, 1.8f))
            {
                for (float y = y1; y < y2; y += step)
                {
                    float h = Math.Min(11f, y2 - y + 2f);
                    var link = new RectangleF(cx - 4f, y, 8f, h);
                    g.DrawEllipse(dark, link);
                    g.DrawEllipse(light, link);
                }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            _timer.Dispose();
            _sw.Stop();
            _bg?.Dispose();
            _headerFont.Dispose();
            _subFont.Dispose();
            _tileTitleFont.Dispose();
            _tileInfoFont.Dispose();
            _btnFont.Dispose();
            base.OnFormClosed(e);
        }

        private void LevelSelectForm_Load(object sender, EventArgs e)
        {

        }
    }
}
