using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public sealed class MainMenuForm : Form
    {
        private sealed class SignBoard
        {
            public string Text;
            public bool IsTitle;
            public float TargetY;
            public float Angle;
            public float AngleVel;
            public RectangleF Rect;
            public bool Hovered;
            public Action OnClick;
        }

        private readonly Timer _timer;
        private readonly Stopwatch _sw = new Stopwatch();
        private double _lastTime;
        private float _animTime;
        private readonly CastleBackground _bg;

        private readonly List<SignBoard> _signs = new List<SignBoard>();
        private bool _inSettings;
        private bool _isExiting;
        private bool _navigating;

        private const float VirtualW = 1067f;
        private const float VirtualH = 600f;

        private readonly Color _woodTop = Color.FromArgb(64, 52, 46);
        private readonly Color _woodBot = Color.FromArgb(38, 30, 28);
        private readonly Color _woodBorder = Color.FromArgb(18, 14, 16);
        private readonly Color _woodGrain = Color.FromArgb(85, 22, 16, 14);
        private readonly Color _ironLight = Color.FromArgb(110, 118, 128);
        private readonly Color _ironDark = Color.FromArgb(36, 40, 48);
        private readonly Color _accentGlow = Color.FromArgb(68, 224, 210);

        private readonly Font _titleFont = new Font("Georgia", 25f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _btnFont = new Font("Georgia", 20f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _hintFont = new Font("Consolas", 13f, FontStyle.Bold, GraphicsUnit.Pixel);

        public MainMenuForm()
        {
            Text = "Mini Mario — Меню";
            DoubleBuffered = true;
            KeyPreview = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(14, 12, 20);
            ClientSize = new Size(1067, 600);

            GameProgress.Load();
            GameSettings.Load();
            _bg = new CastleBackground(1);

            BuildMainMenu();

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

        private void BuildMainMenu()
        {
            _inSettings = false;
            _signs.Clear();

            float startY = 122f;
            float gap = 82f;

            AddSign("МЕНЮ", true, startY + gap * 0, null);
            AddSign("ИГРАТЬ", false, startY + gap * 1, StartGame);
            AddSign("УРОВНИ", false, startY + gap * 2, OpenLevels);
            AddSign("НАСТРОЙКИ", false, startY + gap * 3, BuildSettingsMenu);
            AddSign("ВЫХОД", false, startY + gap * 4, ExitGame);
        }

        private void BuildSettingsMenu()
        {
            _inSettings = true;
            _signs.Clear();

            float startY = 122f;
            float gap = 82f;

            AddSign("НАСТРОЙКИ", true, startY + gap * 0, null);
            AddSign(SoundLabel(), false, startY + gap * 1, () =>
            {
                GameSettings.Sound = !GameSettings.Sound;
                GameSettings.Save();
                _signs[1].Text = SoundLabel();
                _signs[1].AngleVel = 12f;
            });
            AddSign(ScreenLabel(), false, startY + gap * 2, () =>
            {
                GameSettings.Fullscreen = !GameSettings.Fullscreen;
                GameSettings.Save();
                GameSettings.ApplyWindow(this);
                _signs[2].Text = ScreenLabel();
                _signs[2].AngleVel = -12f;
            });
            AddSign(ShakeLabel(), false, startY + gap * 3, () =>
            {
                GameSettings.ScreenShake = !GameSettings.ScreenShake;
                GameSettings.Save();
                _signs[3].Text = ShakeLabel();
                _signs[3].AngleVel = 12f;
            });
            AddSign("НАЗАД", false, startY + gap * 4, BuildMainMenu);
        }

        private string SoundLabel() => GameSettings.Sound ? "ЗВУК: ВКЛ" : "ЗВУК: ВЫКЛ";
        private string ScreenLabel() => GameSettings.Fullscreen ? "ЭКРАН: ПОЛНЫЙ" : "ЭКРАН: ОКНО";
        private string ShakeLabel() => GameSettings.ScreenShake ? "ТРЯСКА: ВКЛ" : "ТРЯСКА: ВЫКЛ";

        private void AddSign(string text, bool isTitle, float targetY, Action onClick)
        {
            float w = isTitle ? 268f : 254f;
            float h = isTitle ? 58f : 52f;
            float x = 112f + (268f - w) * 0.5f;

            _signs.Add(new SignBoard
            {
                Text = text,
                IsTitle = isTitle,
                TargetY = targetY,
                Angle = 0f,
                AngleVel = 0f,
                Rect = new RectangleF(x, targetY, w, h),
                OnClick = onClick
            });
        }

        private void ExitGame()
        {
            _isExiting = true;
            Close();
            Application.ExitThread();
        }

        private void StartGame()
        {
            _navigating = true;
            Hide();
            using (var game = new Form1(1))
            {
                game.ShowDialog(this);
            }
            _navigating = false;
            if (_isExiting) return;
            GameProgress.Load();
            Show();
            Activate();
            BuildMainMenu();
        }

        private void OpenLevels()
        {
            _navigating = true;
            Hide();
            using (var sel = new LevelSelectForm())
            {
                sel.ShowDialog(this);
            }
            _navigating = false;
            if (_isExiting) return;
            GameProgress.Load();
            Show();
            Activate();
            BuildMainMenu();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            double now = _sw.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.05, now - _lastTime);
            _lastTime = now;
            _animTime += dt;

            for (int i = 0; i < _signs.Count; i++)
            {
                var s = _signs[i];
                float targetAngle = s.Hovered && !s.IsTitle
                    ? (float)Math.Sin(_animTime * 7.5f) * 2.2f
                    : 0f;
                float aForce = (targetAngle - s.Angle) * 130f;
                s.AngleVel += aForce * dt;
                s.AngleVel *= (float)Math.Pow(0.08, dt);
                s.Angle += s.AngleVel * dt;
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

            for (int i = 0; i < _signs.Count; i++)
            {
                var s = _signs[i];
                bool nowHover = !s.IsTitle && s.Rect.Contains(pt);
                if (nowHover && !s.Hovered)
                    s.AngleVel = (pt.X < s.Rect.X + s.Rect.Width * 0.5f) ? 10f : -10f;
                s.Hovered = nowHover;
                if (nowHover) anyHover = true;
            }

            Cursor = anyHover ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            PointF pt = ScreenToVirtual(e.Location);
            for (int i = 0; i < _signs.Count; i++)
            {
                var s = _signs[i];
                if (!s.IsTitle && s.Rect.Contains(pt))
                {
                    if (GameSettings.Sound) GameAudio.PlayCoin();
                    s.OnClick?.Invoke();
                    return;
                }
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.F11)
            {
                GameSettings.Fullscreen = !GameSettings.Fullscreen;
                GameSettings.Save();
                GameSettings.ApplyWindow(this);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                if (_inSettings) BuildMainMenu();
                else ExitGame();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_navigating && !_isExiting && e.CloseReason == CloseReason.UserClosing)
            {
                _isExiting = true;
                Application.ExitThread();
            }
            base.OnFormClosing(e);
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
            _bg?.Draw(g, _animTime * 22f, _animTime, VirtualW);

            using (var vignette = new LinearGradientBrush(
                new RectangleF(0f, 0f, 520f, VirtualH),
                Color.FromArgb(190, 8, 6, 14),
                Color.FromArgb(0, 8, 6, 14),
                0f))
            {
                g.FillRectangle(vignette, 0f, 0f, 520f, VirtualH);
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;

            DrawIronWoodPost(g, 38f, 26f, 44f, 560f);
            DrawIronWoodBeam(g, 24f, 50f, 405f, 36f);
            DrawRivet(g, 52f, 61f);
            DrawRivet(g, 52f, 75f);
            DrawRivet(g, 68f, 68f);

            float chainX1 = 158f;
            float chainX2 = 334f;
            for (int i = 0; i < _signs.Count; i++)
            {
                var s = _signs[i];
                float topY = (i == 0) ? 84f : _signs[i - 1].Rect.Bottom - 6f;
                float botY = s.Rect.Top + 10f;
                if (botY > topY)
                {
                    DrawChain(g, chainX1, topY, botY);
                    DrawChain(g, chainX2, topY, botY);
                }
            }

            for (int i = 0; i < _signs.Count; i++)
                DrawSignBoard(g, _signs[i]);

            string hint = $"Рекорд: {GameProgress.BestScore}   |   F11 — полный экран   |   Esc — выход";
            var sz = g.MeasureString(hint, _hintFont);
            using (var hb = new SolidBrush(Color.FromArgb(190, 205, 215, 225)))
                g.DrawString(hint, _hintFont, hb, VirtualW - sz.Width - 20f, VirtualH - 28f);

            g.Restore(state);
        }

        private void DrawIronWoodPost(Graphics g, float x, float y, float w, float h)
        {
            var r = new RectangleF(x, y, w, h);
            using (var br = new LinearGradientBrush(r, _woodTop, _woodBot, 0f))
            using (var pen = new Pen(_woodBorder, 3f))
            {
                g.FillRectangle(br, r);
                g.DrawRectangle(pen, x, y, w, h);
            }
            using (var gp = new Pen(_woodGrain, 2f))
            {
                g.DrawLine(gp, x + 12f, y + 18f, x + 10f, y + h - 22f);
                g.DrawLine(gp, x + 28f, y + 40f, x + 31f, y + h - 28f);
            }
            DrawIronBand(g, x - 2f, y + 190f, w + 4f, 10f);
            DrawIronBand(g, x - 2f, y + 410f, w + 4f, 10f);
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
            using (var gp = new Pen(_woodGrain, 2f))
            {
                g.DrawLine(gp, x + 18f, y + 12f, x + w - 20f, y + 11f);
                g.DrawLine(gp, x + 40f, y + 25f, x + w - 35f, y + 26f);
            }
            DrawIronBand(g, x + w - 16f, y - 2f, 16f, h + 4f);
        }

        private void DrawIronBand(Graphics g, float x, float y, float w, float h)
        {
            using (var br = new LinearGradientBrush(new RectangleF(x, y, w, h), _ironLight, _ironDark, 90f))
            using (var pen = new Pen(_woodBorder, 2f))
            {
                g.FillRectangle(br, x, y, w, h);
                g.DrawRectangle(pen, x, y, w, h);
            }
        }

        private void DrawRivet(Graphics g, float cx, float cy)
        {
            using (var pen = new Pen(_woodBorder, 1.5f))
            using (var br = new SolidBrush(_ironLight))
            {
                g.FillEllipse(br, cx - 4.5f, cy - 4.5f, 9f, 9f);
                g.DrawEllipse(pen, cx - 4.5f, cy - 4.5f, 9f, 9f);
            }
        }

        private void DrawChain(Graphics g, float cx, float y1, float y2)
        {
            float step = 11f;
            using (var dark = new Pen(_woodBorder, 4f))
            using (var light = new Pen(_ironLight, 2f))
            {
                for (float y = y1; y < y2; y += step)
                {
                    float h = Math.Min(12f, y2 - y + 2f);
                    var link = new RectangleF(cx - 4.5f, y, 9f, h);
                    g.DrawEllipse(dark, link);
                    g.DrawEllipse(light, link);
                }
            }
        }

        private void DrawSignBoard(Graphics g, SignBoard s)
        {
            var st = g.Save();
            float cx = s.Rect.X + s.Rect.Width * 0.5f;
            float cy = s.Rect.Y + 8f;

            g.TranslateTransform(cx, cy);
            g.RotateTransform(s.Angle);
            g.TranslateTransform(-cx, -cy);

            var r = s.Rect;

            if (s.Hovered && !s.IsTitle)
            {
                using (var glowPen = new Pen(Color.FromArgb(140, _accentGlow), 6f))
                    g.DrawRectangle(glowPen, r.X - 2f, r.Y - 2f, r.Width + 4f, r.Height + 4f);
            }

            using (var sh = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
                g.FillRectangle(sh, r.X + 4f, r.Y + 6f, r.Width, r.Height);

            Color top = s.Hovered ? Color.FromArgb(82, 70, 68) : _woodTop;
            Color bot = s.Hovered ? Color.FromArgb(48, 38, 42) : _woodBot;
            using (var br = new LinearGradientBrush(r, top, bot, 90f))
            using (var pen = new Pen(s.Hovered && !s.IsTitle ? _accentGlow : _woodBorder, 2.5f))
            {
                g.FillRectangle(br, r);
                g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
            }

            using (var gp = new Pen(_woodGrain, 1.8f))
            {
                g.DrawLine(gp, r.X + 14f, r.Y + r.Height * 0.32f, r.Right - 14f, r.Y + r.Height * 0.30f);
                g.DrawLine(gp, r.X + 18f, r.Y + r.Height * 0.72f, r.Right - 18f, r.Y + r.Height * 0.74f);
            }

            DrawRivet(g, r.X + 10f, r.Y + r.Height * 0.5f);
            DrawRivet(g, r.Right - 10f, r.Y + r.Height * 0.5f);

            using (var hb = new SolidBrush(_woodBorder))
            {
                g.FillEllipse(hb, r.X + 40f, r.Y + 5f, 9f, 9f);
                g.FillEllipse(hb, r.Right - 49f, r.Y + 5f, 9f, 9f);
            }

            Font f = s.IsTitle ? _titleFont : _btnFont;
            var ts = g.MeasureString(s.Text, f);
            float tx = r.X + (r.Width - ts.Width) * 0.5f;
            float ty = r.Y + (r.Height - ts.Height) * 0.5f + 1f;

            using (var shadow = new SolidBrush(Color.FromArgb(200, 0, 0, 0)))
                g.DrawString(s.Text, f, shadow, tx + 2f, ty + 2f);

            Color textColor = s.IsTitle
                ? Color.FromArgb(230, 215, 190)
                : (s.Hovered ? _accentGlow : Color.FromArgb(238, 232, 224));

            using (var tb = new SolidBrush(textColor))
                g.DrawString(s.Text, f, tb, tx, ty);

            g.Restore(st);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            _timer.Dispose();
            _sw.Stop();
            _bg?.Dispose();
            _titleFont.Dispose();
            _btnFont.Dispose();
            _hintFont.Dispose();
            base.OnFormClosed(e);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.ClientSize = new Size(1067, 600);
            this.Name = "MainMenuForm";
            this.ResumeLayout(false);
        }
    }
}
