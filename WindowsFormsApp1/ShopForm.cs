using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public sealed class ShopForm : Form
    {
        private ShopCategory _category = ShopCategory.Armor;
        private readonly Dictionary<ShopCategory, RectangleF> _tabs = new Dictionary<ShopCategory, RectangleF>();
        private readonly List<Tuple<RectangleF, ShopItemDef>> _cards = new List<Tuple<RectangleF, ShopItemDef>>();
        private RectangleF _backRect;
        private ShopItemDef _hoveredItem;
        private bool _hoverBack;
        private string _statusText = "Нажми на карточку предмета, чтобы купить";
        private Color _statusColor = Color.FromArgb(220, 212, 195);

        private readonly Font _titleFont = new Font("Georgia", 26f, FontStyle.Bold);
        private readonly Font _tabFont = new Font("Georgia", 13f, FontStyle.Bold);
        private readonly Font _nameFont = new Font("Georgia", 13.5f, FontStyle.Bold);
        private readonly Font _infoFont = new Font("Consolas", 10.5f, FontStyle.Bold);
        private readonly Font _descFont = new Font("Consolas", 11.5f, FontStyle.Regular);

        public ShopForm()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = "Магазин";
            BackColor = Color.FromArgb(16, 14, 24);
            MinimumSize = new Size(920, 580);
            KeyPreview = true;

            BuildTabs();
        }

        private void BuildTabs()
        {
            _tabs.Clear();
            ShopCategory[] cats = { ShopCategory.Armor, ShopCategory.Weapons, ShopCategory.Potions, ShopCategory.Boosters };

            float w = 185f;
            float gap = 16f;
            float startX = (ClientSize.Width - (w * 4 + gap * 3)) * 0.5f;
            for (int i = 0; i < cats.Length; i++)
                _tabs[cats[i]] = new RectangleF(startX + i * (w + gap), 88f, w, 42f);

            _backRect = new RectangleF((ClientSize.Width - 200f) * 0.5f, ClientSize.Height - 62f, 200f, 44f);
        }

        private void RebuildCards()
        {
            _cards.Clear();
            var list = ShopCatalog.GetByCategory(_category);
            float cardW = 195f;
            float cardH = 240f;
            float gap = 16f;
            float totalW = list.Count * cardW + (list.Count - 1) * gap;
            float startX = Math.Max(24f, (ClientSize.Width - totalW) * 0.5f);
            float y = 156f;

            for (int i = 0; i < list.Count; i++)
                _cards.Add(Tuple.Create(new RectangleF(startX + i * (cardW + gap), y, cardW, cardH), list[i]));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            BuildTabs();
            RebuildCards();
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _hoveredItem = null;
            _hoverBack = _backRect.Contains(e.Location);

            bool anyHover = _hoverBack;
            foreach (var kv in _tabs)
                if (kv.Value.Contains(e.Location)) anyHover = true;

            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i].Item1.Contains(e.Location))
                {
                    _hoveredItem = _cards[i].Item2;
                    anyHover = true;
                    break;
                }
            }

            Cursor = anyHover ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (_backRect.Contains(e.Location))
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            foreach (var kv in _tabs)
            {
                if (kv.Value.Contains(e.Location))
                {
                    _category = kv.Key;
                    RebuildCards();
                    _statusText = $"Раздел: {GetCategoryTitle(_category)}";
                    _statusColor = Color.FromArgb(220, 212, 195);
                    Invalidate();
                    return;
                }
            }

            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (!card.Item1.Contains(e.Location)) continue;

                string msg;
                bool ok = ShopCatalog.TryBuy(card.Item2, out msg);
                _statusText = msg;
                _statusColor = ok ? Color.FromArgb(110, 255, 185) : Color.FromArgb(255, 130, 120);
                if (ok && GameSettings.Sound) GameAudio.PlayCoin();
                Invalidate();
                return;
            }
        }

        private static string GetCategoryTitle(ShopCategory c)
        {
            switch (c)
            {
                case ShopCategory.Armor: return "Броня";
                case ShopCategory.Weapons: return "Оружие";
                case ShopCategory.Potions: return "Зелья";
                case ShopCategory.Boosters: return "Усилители";
                default: return "";
            }
        }

        private static string GetItemDescription(ShopItemDef item)
        {
            if (!string.IsNullOrWhiteSpace(item.Description))
                return item.Description;

            switch (item.Category)
            {
                case ShopCategory.Potions:
                    return $"Зелье ({item.Subtitle}). В бою по клавише [1] восстанавливает здоровье.";
                case ShopCategory.Armor:
                    return $"Броня T{item.Tier} ({item.Subtitle}). Постоянно снижает входящий урон.";
                case ShopCategory.Weapons:
                    return $"Оружие T{item.Tier} ({item.Subtitle}). Усиливает удары мечом и слеш.";
                case ShopCategory.Boosters:
                    return $"Усилитель ({item.Subtitle}). Даёт дополнительные заряды или бонусы в забеге.";
                default:
                    return item.Subtitle;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(18, 15, 26));

            string header = $"МАГАЗИН   |   Монеты: {GameProgress.Coins}   |   Броня T{GameProgress.ArmorRank}   |   Оружие T{ShopCatalog.WeaponRank}";
            var hsz = g.MeasureString(header, _titleFont);
            using (var br = new SolidBrush(Color.FromArgb(255, 218, 166)))
                g.DrawString(header, _titleFont, br, (ClientSize.Width - hsz.Width) * 0.5f, 24f);

            foreach (var kv in _tabs)
            {
                bool active = kv.Key == _category;
                var r = kv.Value;
                using (var br = new SolidBrush(active ? Color.FromArgb(92, 66, 52) : Color.FromArgb(34, 30, 44)))
                    g.FillRectangle(br, r);
                using (var pen = new Pen(active ? Color.Turquoise : Color.FromArgb(90, 82, 108), active ? 2.5f : 1.5f))
                    g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);

                string label = GetCategoryTitle(kv.Key);
                var sz = g.MeasureString(label, _tabFont);
                g.DrawString(label, _tabFont, active ? Brushes.Aqua : Brushes.Gainsboro, r.X + (r.Width - sz.Width) * 0.5f, r.Y + (r.Height - sz.Height) * 0.5f);
            }

            if (_cards.Count == 0) RebuildCards();

            var centerFmt = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Near,
                Trimming = StringTrimming.EllipsisCharacter
            };

            for (int i = 0; i < _cards.Count; i++)
            {
                var r = _cards[i].Item1;
                var item = _cards[i].Item2;
                bool hovered = _hoveredItem == item;
                bool owned = !item.IsConsumable && ShopCatalog.IsOwnedOrEquipped(item);
                bool locked = !item.IsConsumable && !owned &&
                              ((item.Category == ShopCategory.Armor && item.Tier > GameProgress.ArmorRank + 1) ||
                               (item.Category == ShopCategory.Weapons && item.Tier > ShopCatalog.WeaponRank + 1));

                using (var br = new SolidBrush(hovered ? Color.FromArgb(52, 46, 68) : Color.FromArgb(32, 28, 42)))
                    g.FillRectangle(br, r);

                Color border = owned ? Color.LimeGreen : (hovered ? Color.Turquoise : Color.FromArgb(86, 78, 104));
                using (var pen = new Pen(border, hovered ? 3f : 1.8f))
                    g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);

                var iconRect = new RectangleF(r.X + 42f, r.Y + 14f, r.Width - 84f, 84f);
                ShopCatalog.DrawItemIcon(g, item, iconRect);

                g.DrawString($"T{item.Tier}", _infoFont, Brushes.Gold, r.X + 10f, r.Y + 8f);

                var nameRect = new RectangleF(r.X + 8f, r.Y + 108f, r.Width - 16f, 26f);
                g.DrawString(item.Name, _nameFont, Brushes.White, nameRect, centerFmt);

                var subRect = new RectangleF(r.X + 8f, r.Y + 136f, r.Width - 16f, 36f);
                g.DrawString(item.Subtitle, _infoFont, Brushes.Aqua, subRect, centerFmt);

                string actionTxt = owned ? "ЭКИПИРОВАНО" : (locked ? "НУЖЕН ТИР РАНЬШЕ" : $"{item.Price} МОНЕТ");
                Color actionCol = owned ? Color.LimeGreen : (locked ? Color.Gray : (GameProgress.Coins >= item.Price ? Color.Gold : Color.IndianRed));
                var actionRect = new RectangleF(r.X + 8f, r.Y + 188f, r.Width - 16f, 28f);
                using (var abr = new SolidBrush(actionCol))
                    g.DrawString(actionTxt, _infoFont, abr, actionRect, centerFmt);
            }

            // Панель описания при наведении (или статус покупки)
            float panelW = Math.Min(780f, ClientSize.Width - 64f);
            var descRect = new RectangleF((ClientSize.Width - panelW) * 0.5f, ClientSize.Height - 164f, panelW, 82f);

            using (var pbr = new SolidBrush(Color.FromArgb(30, 26, 40)))
                g.FillRectangle(pbr, descRect);
            using (var ppen = new Pen(_hoveredItem != null ? Color.Turquoise : Color.FromArgb(76, 68, 94), 1.5f))
                g.DrawRectangle(ppen, descRect.X, descRect.Y, descRect.Width, descRect.Height);

            if (_hoveredItem != null)
            {
                string title = $"{_hoveredItem.Name} (T{_hoveredItem.Tier}) — {GetCategoryTitle(_hoveredItem.Category)}";
                g.DrawString(title, _nameFont, Brushes.Gold, descRect.X + 14f, descRect.Y + 10f);

                var bodyRect = new RectangleF(descRect.X + 14f, descRect.Y + 36f, descRect.Width - 28f, 38f);
                g.DrawString(GetItemDescription(_hoveredItem), _descFont, Brushes.Gainsboro, bodyRect);
            }
            else
            {
                var stSz = g.MeasureString(_statusText, _nameFont);
                using (var sbr = new SolidBrush(_statusColor))
                    g.DrawString(_statusText, _nameFont, sbr, (ClientSize.Width - stSz.Width) * 0.5f, descRect.Y + 26f);
            }

            using (var bbr = new SolidBrush(_hoverBack ? Color.FromArgb(92, 66, 52) : Color.FromArgb(44, 38, 56)))
                g.FillRectangle(bbr, _backRect);
            g.DrawRectangle(Pens.Turquoise, _backRect.X, _backRect.Y, _backRect.Width, _backRect.Height);
            const string backTxt = "НАЗАД (ESC)";
            var backSz = g.MeasureString(backTxt, _tabFont);
            g.DrawString(backTxt, _tabFont, Brushes.White, _backRect.X + (_backRect.Width - backSz.Width) * 0.5f, _backRect.Y + (_backRect.Height - backSz.Height) * 0.5f);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _titleFont.Dispose();
            _tabFont.Dispose();
            _nameFont.Dispose();
            _infoFont.Dispose();
            _descFont.Dispose();
            base.OnFormClosed(e);
        }
    }
}
