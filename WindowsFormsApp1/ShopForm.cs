using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public sealed class ShopForm : Form
    {
        private sealed class ShopItem
        {
            public string Title;
            public string Meta;
            public int Price;
            public Color Accent;
            public RectangleF Rect;
            public bool Hovered;
            public Func<bool> CanBuy;
            public Action Buy;
        }

        private const float VirtualW = 1067f;
        private const float VirtualH = 600f;

        private readonly List<ShopItem> _items = new List<ShopItem>();
        private RectangleF _backRect;
        private bool _backHovered;
        private string _status = "";

        private readonly Font _headerFont = new Font("Georgia", 28f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _hudFont = new Font("Consolas", 14f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _itemFont = new Font("Georgia", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _metaFont = new Font("Consolas", 12f, FontStyle.Bold, GraphicsUnit.Pixel);

        private readonly Pen _borderPen = new Pen(Color.FromArgb(18, 14, 16), 2.5f);
        private readonly Pen _glowPen = new Pen(Color.FromArgb(165, 68, 224, 210), 3.5f);
        private readonly SolidBrush _bgBrush = new SolidBrush(Color.FromArgb(16, 14, 22));
        private readonly SolidBrush _panelBrush = new SolidBrush(Color.FromArgb(46, 37, 34));
        private readonly SolidBrush _cardBrush = new SolidBrush(Color.FromArgb(56, 45, 41));
        private readonly SolidBrush _cardHoverBrush = new SolidBrush(Color.FromArgb(74, 60, 56));
        private readonly SolidBrush _textBrush = new SolidBrush(Color.FromArgb(238, 232, 224));
        private readonly SolidBrush _goldBrush = new SolidBrush(Color.Gold);
        private readonly SolidBrush _glowBrush = new SolidBrush(Color.FromArgb(68, 224, 210));

        public ShopForm()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();

            Text = "Магазин";
            KeyPreview = true;
            BackColor = Color.FromArgb(16, 14, 22);
            ClientSize = new Size(1067, 600);

            GameProgress.Load();
            RebuildItems();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        private void RebuildItems()
        {
            _items.Clear();

            float startX = 95f;
            float w = 877f;
            float h = 44f;
            float gap = 8f;
            float y = 128f;

            void Add(string title, string meta, int price, Color accent, Func<bool> canBuy, Action buy)
            {
                _items.Add(new ShopItem
                {
                    Title = title,
                    Meta = meta,
                    Price = price,
                    Accent = accent,
                    Rect = new RectangleF(startX, y, w, h),
                    CanBuy = canBuy,
                    Buy = buy
                });
                y += h + gap;
            }

            Add("Щит [2] (блок + барьер)", "Расходник", 40, Color.Cyan, () => true, () => GameProgress.ShieldCharges++);
            Add("Стойкость [3] (-50% урона 8с + урон)", "Расходник", 45, Color.LimeGreen, () => true, () => GameProgress.FortifyCharges++);
            Add("Аптечка [1] (+35 HP)", "Расходник", 50, Color.IndianRed, () => true, () => GameProgress.ExtraHearts++);
            Add("Выстрел [F] (снаряд)", "Расходник", 30, Color.MediumPurple, () => true, () => GameProgress.FireballCharges++);

            Add($"Броня ({GameProgress.ArmorRank}/3)", $"-{GameProgress.ArmorRank * 12}% входящего", 140, Color.SteelBlue,
                () => GameProgress.ArmorRank < 3, () => GameProgress.ArmorRank++);
            Add($"Адреналин ({GameProgress.AdrenalineRank}/3)", $"+{GameProgress.AdrenalineRank * 6} к урону", 70, Color.Gold,
                () => GameProgress.AdrenalineRank < 3, () => GameProgress.AdrenalineRank++);
            Add($"Шипы рывка ({GameProgress.DashThornsRank}/3)", $"урон рывка {GameProgress.DashThornsRank * 8}", 75, Color.Orange,
                () => GameProgress.DashThornsRank < 3, () => GameProgress.DashThornsRank++);
            Add($"Жадность ({GameProgress.GreedRank}/3)", $"+{GameProgress.CoinBonusPerPickup} монет", 65, Color.Khaki,
                () => GameProgress.GreedRank < 3, () => GameProgress.GreedRank++);

            _backRect = new RectangleF((VirtualW - 220f) * 0.5f, 536f, 220f, 44f);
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

            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                it.Hovered = it.Rect.Contains(pt);
                if (it.Hovered) hover = true;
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
            if (_backRect.Contains(pt))
            {
                Close();
                return;
            }

            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                if (!it.Rect.Contains(pt)) continue;

                if (!it.CanBuy())
                {
                    _status = "Максимум улучшений";
                    Invalidate();
                    return;
                }
                if (GameProgress.Coins < it.Price)
                {
                    _status = "Недостаточно монет";
                    Invalidate();
                    return;
                }

                GameProgress.AddCoins(-it.Price);
                it.Buy();
                GameProgress.Save();
                _status = $"Куплено: {it.Title}";
                RebuildItems();
                Invalidate();
                return;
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
            g.FillRectangle(_panelBrush, 65f, 20f, VirtualW - 130f, 86f);
            g.DrawRectangle(_borderPen, 65f, 20f, VirtualW - 130f, 86f);

            g.DrawString("ЛАВКА КУЗНЕЦА", _headerFont, _textBrush, 95f, 30f);
            g.DrawString($"Монеты: {GameProgress.Coins}   |   Броня: -{GameProgress.ArmorRank * 12}%   |   Базовый урон: {CombatSystem.GetMeleeDamage(false, false, false)}", _hudFont, _goldBrush, 95f, 70f);

            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                var r = it.Rect;

                if (it.Hovered) g.DrawRectangle(_glowPen, r.X - 2f, r.Y - 2f, r.Width + 4f, r.Height + 4f);
                g.FillRectangle(it.Hovered ? _cardHoverBrush : _cardBrush, r);
                g.DrawRectangle(_borderPen, r.X, r.Y, r.Width, r.Height);

                using (var ab = new SolidBrush(it.Accent))
                    g.FillRectangle(ab, r.X, r.Y, 8f, r.Height);

                g.DrawString(it.Title, _itemFont, it.Hovered ? _glowBrush : _textBrush, r.X + 20f, r.Y + 11f);

                string right = it.CanBuy() ? $"{it.Meta}  —  {it.Price}" : "МАКС";
                var rsz = g.MeasureString(right, _metaFont);
                g.DrawString(right, _metaFont, _goldBrush, r.Right - rsz.Width - 16f, r.Y + 14f);
            }

            if (_backHovered) g.DrawRectangle(_glowPen, _backRect.X - 2f, _backRect.Y - 2f, _backRect.Width + 4f, _backRect.Height + 4f);
            g.FillRectangle(_backHovered ? _cardHoverBrush : _panelBrush, _backRect);
            g.DrawRectangle(_borderPen, _backRect.X, _backRect.Y, _backRect.Width, _backRect.Height);
            var bsz = g.MeasureString("НАЗАД", _itemFont);
            g.DrawString("НАЗАД", _itemFont, _backHovered ? _glowBrush : _textBrush, _backRect.X + (_backRect.Width - bsz.Width) * 0.5f, _backRect.Y + 12f);

            if (!string.IsNullOrEmpty(_status))
                g.DrawString(_status, _metaFont, _glowBrush, 95f, 546f);

            g.Restore(st);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _headerFont.Dispose(); _hudFont.Dispose(); _itemFont.Dispose(); _metaFont.Dispose();
            _borderPen.Dispose(); _glowPen.Dispose(); _bgBrush.Dispose(); _panelBrush.Dispose();
            _cardBrush.Dispose(); _cardHoverBrush.Dispose(); _textBrush.Dispose(); _goldBrush.Dispose(); _glowBrush.Dispose();
            base.OnFormClosed(e);
        }
    }
}
