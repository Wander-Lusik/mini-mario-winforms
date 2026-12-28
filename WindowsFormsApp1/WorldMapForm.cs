using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public sealed class WorldMapForm : Form
    {
        private sealed class WorldCard
        {
            public string Name;
            public string Desc;
            public int StartLevel;
            public Color Accent;
            public RectangleF Rect;
            public RectangleF BtnRect;
            public bool Hovered;
            public bool BtnHovered;
        }

        private const float VirtualW = 1067f;
        private const float VirtualH = 600f;

        private readonly List<WorldCard> _cards = new List<WorldCard>();
        private RectangleF _backRect;
        private bool _backHovered;

        private readonly Font _headerFont = new Font("Georgia", 28f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _titleFont = new Font("Georgia", 19f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _descFont = new Font("Consolas", 13f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _lockFont = new Font("Consolas", 12f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _btnFont = new Font("Georgia", 15f, FontStyle.Bold, GraphicsUnit.Pixel);

        private readonly Pen _borderPen = new Pen(Color.FromArgb(18, 14, 16), 2.5f);
        private readonly Pen _glowPen = new Pen(Color.FromArgb(165, 68, 224, 210), 3.5f);
        private readonly SolidBrush _bgBrush = new SolidBrush(Color.FromArgb(16, 14, 22));
        private readonly SolidBrush _panelBrush = new SolidBrush(Color.FromArgb(46, 37, 34));
        private readonly SolidBrush _cardBrush = new SolidBrush(Color.FromArgb(56, 45, 41));
        private readonly SolidBrush _lockedCardBrush = new SolidBrush(Color.FromArgb(34, 29, 29));
        private readonly SolidBrush _lockedBtnBrush = new SolidBrush(Color.FromArgb(62, 58, 64));
        private readonly SolidBrush _textBrush = new SolidBrush(Color.FromArgb(238, 232, 224));
        private readonly SolidBrush _mutedBrush = new SolidBrush(Color.FromArgb(155, 150, 155));
        private readonly SolidBrush _warnBrush = new SolidBrush(Color.FromArgb(255, 130, 120));
        private readonly SolidBrush _goldBrush = new SolidBrush(Color.Gold);
        private readonly SolidBrush _glowBrush = new SolidBrush(Color.FromArgb(68, 224, 210));

        public int SelectedLevel { get; private set; }

        public WorldMapForm()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();

            Text = "Карта локаций";
            KeyPreview = true;
            BackColor = Color.FromArgb(16, 14, 22);
            ClientSize = new Size(1067, 600);

            BuildCards();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        private static bool IsCardUnlocked(WorldCard card, out int requiredHeroLevel)
        {
            requiredHeroLevel = HeroProgression.RequiredHeroLevelForStage(card.StartLevel);
            return HeroProgression.Level >= requiredHeroLevel;
        }

        private void BuildCards()
        {
            _cards.Clear();
            float x = 110f, w = 847f, h = 108f, gap = 18f, y = 128f;

            void Add(string name, string desc, int startLvl, Color accent)
            {
                var r = new RectangleF(x, y, w, h);
                var btn = new RectangleF(r.Right - 188f, r.Y + 26f, 166f, 56f);
                _cards.Add(new WorldCard { Name = name, Desc = desc, StartLevel = startLvl, Accent = accent, Rect = r, BtnRect = btn });
                y += h + gap;
            }

            Add("Мир 1: Луга (1-3)", "Базовые платформы, прыгуны, редкие стрелки", 1, Color.SeaGreen);
            Add("Мир 2: Подземелье (4-7)", "Умеренные группы мобов, узкие стены, шипы", 4, Color.MediumSlateBlue);
            Add("Мир 3: Облачный замок (8-10)", "Больше стрелков, рывковые секции, финал", 8, Color.MediumOrchid);

            _backRect = new RectangleF((VirtualW - 240f) * 0.5f, 520f, 240f, 48f);
        }

        private RectangleF GetViewport()
        {
            float scale = Math.Min(ClientSize.Width / VirtualW, ClientSize.Height / VirtualH);
            float vw = VirtualW * scale;
            float vh = VirtualH * scale;
            return new RectangleF((ClientSize.Width - vw) * 0.5f, (ClientSize.Height - vh) * 0.5f, vw, vh);
        }

        private PointF ToVirtual(Point p)
        {
            var vp = GetViewport();
            float s = vp.Width / VirtualW;
            return new PointF((p.X - vp.X) / s, (p.Y - vp.Y) / s);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            PointF pt = ToVirtual(e.Location);
            bool hover = false;

            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                bool unlocked = IsCardUnlocked(c, out _);
                c.Hovered = unlocked && c.Rect.Contains(pt);
                c.BtnHovered = unlocked && c.BtnRect.Contains(pt);
                if (c.Hovered || c.BtnHovered) hover = true;
            }
            _backHovered = _backRect.Contains(pt);
            if (_backHovered) hover = true;

            Cursor = hover ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            PointF pt = ToVirtual(e.Location);
            if (_backRect.Contains(pt)) { Close(); return; }

            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                if (!IsCardUnlocked(c, out _)) continue;
                if (c.BtnRect.Contains(pt) || c.Rect.Contains(pt))
                {
                    SelectedLevel = c.StartLevel;
                    DialogResult = DialogResult.OK;
                    Close();
                    return;
                }
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.Black);

            var vp = GetViewport();
            float s = vp.Width / VirtualW;
            var st = g.Save();
            g.TranslateTransform(vp.X, vp.Y);
            g.ScaleTransform(s, s);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.FillRectangle(_bgBrush, 0, 0, VirtualW, VirtualH);
            g.FillRectangle(_panelBrush, 110f, 28f, VirtualW - 220f, 76f);
            g.DrawRectangle(_borderPen, 110f, 28f, VirtualW - 220f, 76f);

            string title = $"ВЫБОР ЛОКАЦИИ (LVL {HeroProgression.Level}/{HeroProgression.MaxHeroLevel})";
            var tsz = g.MeasureString(title, _headerFont);
            g.DrawString(title, _headerFont, _goldBrush, (VirtualW - tsz.Width) * 0.5f, 48f);

            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                var r = c.Rect;
                bool unlocked = IsCardUnlocked(c, out int reqLvl);

                if (unlocked && c.Hovered) g.DrawRectangle(_glowPen, r.X - 2f, r.Y - 2f, r.Width + 4f, r.Height + 4f);
                g.FillRectangle(unlocked ? _cardBrush : _lockedCardBrush, r);
                g.DrawRectangle(_borderPen, r.X, r.Y, r.Width, r.Height);

                Color accent = unlocked ? c.Accent : Color.FromArgb(95, 90, 100);
                using (var ab = new SolidBrush(accent))
                    g.FillRectangle(ab, r.X, r.Y, 10f, r.Height);

                g.DrawString(c.Name, _titleFont, unlocked ? _textBrush : _mutedBrush, r.X + 26f, r.Y + 18f);
                g.DrawString(c.Desc, _descFont, unlocked ? _textBrush : _mutedBrush, r.X + 26f, r.Y + 52f);

                if (!unlocked)
                {
                    g.DrawString($"Недостаточный уровень — откроется на LVL {reqLvl}", _lockFont, _warnBrush, r.X + 26f, r.Y + 76f);
                }

                var br = c.BtnRect;
                if (unlocked && c.BtnHovered) g.DrawRectangle(_glowPen, br.X - 2f, br.Y - 2f, br.Width + 4f, br.Height + 4f);
                if (unlocked)
                {
                    using (var btnBrush = new SolidBrush(c.Accent))
                        g.FillRectangle(btnBrush, br);
                }
                else
                {
                    g.FillRectangle(_lockedBtnBrush, br);
                }
                g.DrawRectangle(_borderPen, br.X, br.Y, br.Width, br.Height);

                string btxt = unlocked ? $"Старт ({c.StartLevel})" : $"LVL {reqLvl}";
                var bsz = g.MeasureString(btxt, _btnFont);
                g.DrawString(btxt, _btnFont, unlocked ? _textBrush : _mutedBrush, br.X + (br.Width - bsz.Width) * 0.5f, br.Y + 16f);
            }

            if (_backHovered) g.DrawRectangle(_glowPen, _backRect.X - 2f, _backRect.Y - 2f, _backRect.Width + 4f, _backRect.Height + 4f);
            g.FillRectangle(_panelBrush, _backRect);
            g.DrawRectangle(_borderPen, _backRect.X, _backRect.Y, _backRect.Width, _backRect.Height);
            var backSz = g.MeasureString("Вернуться в меню", _btnFont);
            g.DrawString("Вернуться в меню", _btnFont, _backHovered ? _glowBrush : _textBrush, _backRect.X + (_backRect.Width - backSz.Width) * 0.5f, _backRect.Y + 14f);

            g.Restore(st);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _headerFont.Dispose(); _titleFont.Dispose(); _descFont.Dispose(); _lockFont.Dispose(); _btnFont.Dispose();
            _borderPen.Dispose(); _glowPen.Dispose(); _bgBrush.Dispose(); _panelBrush.Dispose();
            _cardBrush.Dispose(); _lockedCardBrush.Dispose(); _lockedBtnBrush.Dispose();
            _textBrush.Dispose(); _mutedBrush.Dispose(); _warnBrush.Dispose(); _goldBrush.Dispose(); _glowBrush.Dispose();
            base.OnFormClosed(e);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.ClientSize = new System.Drawing.Size(282, 253);
            this.Name = "WorldMapForm";
            this.Load += new System.EventHandler(this.WorldMapForm_Load);
            this.ResumeLayout(false);
        }

        private void WorldMapForm_Load(object sender, EventArgs e)
        {
        }
    }
}
