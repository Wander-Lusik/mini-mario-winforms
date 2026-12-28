using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public sealed class TavernForm : Form
    {
        private readonly Label _lblHeader;
        private readonly Label _lblStats;
        private readonly Label _lblEquip;
        private readonly Label _lblInventory;
        private readonly Button _btnStr;
        private readonly Button _btnVit;
        private readonly Button _btnAgi;
        private readonly Button _btnClose;

        public TavernForm()
        {
            Text = "Таверна";
            ClientSize = new Size(560, 420);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(28, 21, 18);
            ForeColor = Color.FromArgb(238, 228, 208);

            _lblHeader = new Label
            {
                Location = new Point(20, 16),
                Size = new Size(520, 32),
                Font = new Font("Georgia", 18f, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 218, 166),
                Text = "ТАВЕРНА — ПРОКАЧКА И СНАРЯЖЕНИЕ"
            };

            _lblStats = new Label
            {
                Location = new Point(20, 58),
                Size = new Size(520, 62),
                Font = new Font("Consolas", 10.5f, FontStyle.Bold)
            };

            _lblEquip = new Label
            {
                Location = new Point(20, 126),
                Size = new Size(520, 64),
                Font = new Font("Consolas", 10f),
                ForeColor = Color.FromArgb(140, 235, 220)
            };

            _lblInventory = new Label
            {
                Location = new Point(20, 196),
                Size = new Size(520, 64),
                Font = new Font("Consolas", 10f),
                ForeColor = Color.Gold
            };

            _btnStr = MakeBtn("Сила (+1)  [+4 DMG]", 20, 274, () =>
            {
                if (HeroProgression.UpgradeStrength()) RefreshUi();
            });

            _btnVit = MakeBtn("Живучесть (+1)  [+15 HP]", 196, 274, () =>
            {
                if (HeroProgression.UpgradeVitality()) RefreshUi();
            });

            _btnAgi = MakeBtn("Ловкость (+1)  [-6% CD]", 372, 274, () =>
            {
                if (HeroProgression.UpgradeAgility()) RefreshUi();
            });

            _btnClose = new Button
            {
                Text = "ВЫЙТИ ИЗ ТАВЕРНЫ",
                Location = new Point(170, 344),
                Size = new Size(220, 44),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(76, 53, 42),
                ForeColor = Color.White,
                Font = new Font("Georgia", 11f, FontStyle.Bold)
            };
            _btnClose.Click += (s, e) => Close();

            Controls.AddRange(new Control[]
            {
                _lblHeader, _lblStats, _lblEquip, _lblInventory,
                _btnStr, _btnVit, _btnAgi, _btnClose
            });

            RefreshUi();
        }

        private Button MakeBtn(string text, int x, int y, Action onClick)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(168, 52),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(56, 40, 33),
                ForeColor = Color.FromArgb(245, 232, 205),
                Font = new Font("Consolas", 9.5f, FontStyle.Bold)
            };
            b.Click += (s, e) => onClick();
            return b;
        }

        private void RefreshUi()
        {
            string xpPart = HeroProgression.Level >= HeroProgression.MaxHeroLevel
                ? "MAX"
                : $"{HeroProgression.Xp}/{HeroProgression.XpToNextLevel}";

            _lblStats.Text =
                $"Уровень героя: {HeroProgression.Level}/{HeroProgression.MaxHeroLevel}   XP: {xpPart}   Очки прокачки: {HeroProgression.SkillPoints}\n" +
                $"Доступные раунды: {HeroProgression.MinAllowedStage}-{HeroProgression.MaxAllowedStage}\n" +
                $"Сила: {HeroProgression.StrengthRank}   Живучесть: {HeroProgression.VitalityRank}   Ловкость: {HeroProgression.AgilityRank}";

            int weaponRank = ReadProgressInt("WeaponRank", "WeaponTier", "AttackRank", "SwordTier");
            _lblEquip.Text =
                $"ЭКИПИРОВКА:\n" +
                $"Оружие: ранг {weaponRank}   Броня: ранг {GameProgress.ArmorRank} (-{Math.Min(75, GameProgress.ArmorRank * 12)}%)\n" +
                $"Открыто: Щит(L2): {(HeroProgression.UnlockedShieldSkill ? "ДА" : "НЕТ")} | " +
                $"Фаербол(L3): {(HeroProgression.UnlockedFireballSkill ? "ДА" : "НЕТ")} | " +
                $"Укрепление(L4): {(HeroProgression.UnlockedFortifySkill ? "ДА" : "НЕТ")}"
;

            _lblInventory.Text =
                $"ИНВЕНТАРЬ:\n" +
                $"Монеты: {GameProgress.Coins}   Зелья HP [1]: {GameProgress.ExtraHearts}   " +
                $"Щиты [2]: {GameProgress.ShieldCharges}   Укрепления [3]: {GameProgress.FortifyCharges}   Фаерболы [F]: {GameProgress.FireballCharges}";

            bool canSpend = HeroProgression.SkillPoints > 0;
            _btnStr.Enabled = canSpend;
            _btnVit.Enabled = canSpend;
            _btnAgi.Enabled = canSpend;
        }

        private static int ReadProgressInt(params string[] names)
        {
            Type t = typeof(GameProgress);
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;
            for (int i = 0; i < names.Length; i++)
            {
                var p = t.GetProperty(names[i], flags);
                if (p != null && p.PropertyType == typeof(int)) return (int)p.GetValue(null);
                var f = t.GetField(names[i], flags);
                if (f != null && f.FieldType == typeof(int)) return (int)f.GetValue(null);
            }
            return 0;
        }
    }
}
