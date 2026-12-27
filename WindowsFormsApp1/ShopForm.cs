using System;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public sealed class ShopForm : Form
    {
        private readonly Label _coinsLabel;
        private readonly Label _invLabel;
        private readonly Label _statusLabel;
        private readonly Button _btnArmor;
        private readonly Button _btnAdrenaline;
        private readonly Button _btnThorns;
        private readonly Button _btnGreed;

        public ShopForm()
        {
            Text = "Магазин защиты и клеток";
            ClientSize = new Size(520, 560);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.FromArgb(24, 28, 44);
            ForeColor = Color.White;

            _coinsLabel = new Label
            {
                Location = new Point(24, 16),
                Size = new Size(472, 30),
                Font = new Font("Consolas", 14f, FontStyle.Bold),
                ForeColor = Color.Gold
            };

            _invLabel = new Label
            {
                Location = new Point(24, 48),
                Size = new Size(472, 26),
                Font = new Font("Consolas", 9.8f, FontStyle.Bold),
                ForeColor = Color.LightSkyBlue
            };

            var btnShield = MakeButton("🛡️  Щит [2] (блок + барьер) — 40", 86, Color.FromArgb(36, 72, 98), () => Buy("shield", 40, "Куплено: Щит [2]"));
            var btnFortify = MakeButton("🔰  Стойкость [3] (-50% урона 8с) — 45", 134, Color.FromArgb(36, 72, 98), () => Buy("fortify", 45, "Куплено: Стойкость [3]"));
            var btnHeart = MakeButton("➕  Аптечка [1] (+35 HP) — 50", 182, Color.FromArgb(72, 42, 54), () => Buy("heart", 50, "Куплено: Аптечка [1]"));
            var btnFire = MakeButton("🔥  Выстрел [F] (добив 2 HP) — 30", 230, Color.FromArgb(56, 48, 82), () => Buy("fireball", 30, "Куплено: Выстрел [F]"));

            _btnArmor = MakeButton("", 292, Color.FromArgb(44, 52, 82), () => BuyPerk("armor", 70 + GameProgress.ArmorRank * 35, "Броня улучшена!"));
            _btnAdrenaline = MakeButton("", 340, Color.FromArgb(44, 52, 82), () => BuyPerk("adrenaline", 70 + GameProgress.AdrenalineRank * 35, "Адреналин улучшен!"));
            _btnThorns = MakeButton("", 388, Color.FromArgb(44, 52, 82), () => BuyPerk("thorns", 75 + GameProgress.DashThornsRank * 40, "Шипы улучшены!"));
            _btnGreed = MakeButton("", 436, Color.FromArgb(44, 52, 82), () => BuyPerk("greed", 65 + GameProgress.GreedRank * 35, "Жадность улучшена!"));

            _statusLabel = new Label
            {
                Location = new Point(24, 484),
                Size = new Size(472, 26),
                Font = new Font("Consolas", 10f, FontStyle.Bold),
                ForeColor = Color.LimeGreen,
                TextAlign = ContentAlignment.MiddleCenter
            };

            var btnClose = new Button
            {
                Text = "Назад",
                Location = new Point(195, 516),
                Size = new Size(130, 34),
                Font = new Font("Consolas", 10.5f, FontStyle.Bold),
                BackColor = Color.SlateGray,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnClose.Click += (s, e) => Close();

            Controls.AddRange(new Control[]
            {
                _coinsLabel, _invLabel, btnShield, btnFortify, btnHeart, btnFire,
                _btnArmor, _btnAdrenaline, _btnThorns, _btnGreed, _statusLabel, btnClose
            });

            RefreshInfo();
        }

        private Button MakeButton(string text, int y, Color bg, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(24, y),
                Size = new Size(472, 40),
                Font = new Font("Consolas", 10.2f, FontStyle.Bold),
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void Buy(string id, int price, string okMsg)
        {
            if (GameProgress.TryBuyItem(id, price))
            {
                _statusLabel.ForeColor = Color.LimeGreen;
                _statusLabel.Text = okMsg;
            }
            else
            {
                _statusLabel.ForeColor = Color.OrangeRed;
                _statusLabel.Text = "Недостаточно монет!";
            }
            RefreshInfo();
        }

        private void BuyPerk(string id, int price, string okMsg)
        {
            if (GameProgress.TryBuyItem(id, price))
            {
                _statusLabel.ForeColor = Color.Cyan;
                _statusLabel.Text = okMsg;
            }
            else
            {
                _statusLabel.ForeColor = Color.OrangeRed;
                _statusLabel.Text = "Макс. ранг или мало монет!";
            }
            RefreshInfo();
        }

        private void RefreshInfo()
        {
            _coinsLabel.Text = $"Монеты: {GameProgress.Coins}  |  Броня: -{GameProgress.ArmorRank * 12}%";
            _invLabel.Text = $"Сумка: 🛡️x{GameProgress.ShieldCharges}  🔰x{GameProgress.FortifyCharges}  ➕x{GameProgress.ExtraHearts}  🔥x{GameProgress.FireballCharges}";

            _btnArmor.Text = GameProgress.ArmorRank >= 3
                ? "🛡️ Броня [MAX] — постоянное -36% урона"
                : $"🛡️ Броня ({GameProgress.ArmorRank}/3) — {70 + GameProgress.ArmorRank * 35} (-12%/ранг)";

            _btnAdrenaline.Text = GameProgress.AdrenalineRank >= 3
                ? "⚡ Адреналин [MAX] — откат рывка E"
                : $"⚡ Адреналин ({GameProgress.AdrenalineRank}/3) — {70 + GameProgress.AdrenalineRank * 35}";

            _btnThorns.Text = GameProgress.DashThornsRank >= 3
                ? "🗡️ Шипы [MAX] — урон слэша/рывка"
                : $"🗡️ Шипы ({GameProgress.DashThornsRank}/3) — {75 + GameProgress.DashThornsRank * 40}";

            _btnGreed.Text = GameProgress.GreedRank >= 3
                ? "💰 Жадность [MAX] — бонус монет"
                : $"💰 Жадность ({GameProgress.GreedRank}/3) — {65 + GameProgress.GreedRank * 35}";
        }
    }
}
