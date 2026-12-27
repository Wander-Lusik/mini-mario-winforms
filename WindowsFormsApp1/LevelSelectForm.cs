using System;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class LevelSelectForm : Form
    {
        private readonly Label _headerBestLabel;
        private readonly Button[] _levelButtons = new Button[10];
        private readonly Label[] _levelInfoLabels = new Label[10];

        public LevelSelectForm()
        {
            Text = "Mini Mario — Выбор уровня";
            ClientSize = new Size(980, 460);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(30, 48, 82);

            GameProgress.Load();

            Controls.Add(new Label
            {
                Text = "MINI MARIO",
                Font = new Font("Consolas", 28f, FontStyle.Bold),
                ForeColor = Color.Gold,
                AutoSize = true,
                Location = new Point(375, 18)
            });

            _headerBestLabel = new Label
            {
                Font = new Font("Consolas", 11.5f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(155, 72)
            };
            Controls.Add(_headerBestLabel);

            for (int i = 0; i < 10; i++)
            {
                int levelNum = i + 1;
                int row = i / 5;
                int col = i % 5;
                var panel = new Panel
                {
                    Size = new Size(176, 118),
                    Location = new Point(30 + col * 188, 115 + row * 134),
                    BackColor = Color.FromArgb(46, 72, 118)
                };

                var btn = new Button
                {
                    Text = $"Уровень {levelNum}",
                    Font = new Font("Consolas", 11f, FontStyle.Bold),
                    Size = new Size(156, 40),
                    Location = new Point(10, 10),
                    FlatStyle = FlatStyle.Flat,
                    Tag = levelNum
                };
                btn.Click += LevelButton_Click;

                var info = new Label
                {
                    Font = new Font("Consolas", 9f),
                    ForeColor = Color.LightGray,
                    Size = new Size(156, 56),
                    Location = new Point(10, 56),
                    TextAlign = ContentAlignment.TopCenter
                };

                panel.Controls.Add(btn);
                panel.Controls.Add(info);
                Controls.Add(panel);
                _levelButtons[i] = btn;
                _levelInfoLabels[i] = info;
            }

            var backBtn = new Button
            {
                Text = "Назад",
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                Size = new Size(140, 40),
                Location = new Point(30, 396),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.SlateGray,
                ForeColor = Color.White
            };
            backBtn.Click += (s, e) => Close();
            Controls.Add(backBtn);

            var shopBtn = new Button
            {
                Text = "Магазин",
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                Size = new Size(185, 40),
                Location = new Point(195, 396),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Gold,
                ForeColor = Color.Black
            };
            shopBtn.Click += (s, e) =>
            {
                using (var shop = new ShopForm())
                {
                    shop.ShowDialog(this);
                }
                GameProgress.Load();
                RefreshUi();
            };
            Controls.Add(shopBtn);

            var mapBtn = new Button
            {
                Text = "Карта локаций",
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                Size = new Size(205, 40),
                Location = new Point(405, 396),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.MediumSlateBlue,
                ForeColor = Color.White
            };
            mapBtn.Click += (s, e) =>
            {
                Hide();
                using (var map = new WorldMapForm())
                {
                    map.ShowDialog(this);
                }
                GameProgress.Load();
                RefreshUi();
                Show();
            };
            Controls.Add(mapBtn);

            var resetBtn = new Button
            {
                Text = "Сбросить прогресс",
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                Size = new Size(210, 40),
                Location = new Point(635, 396),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.IndianRed,
                ForeColor = Color.White
            };
            resetBtn.Click += (s, e) => { GameProgress.Reset(); RefreshUi(); };
            Controls.Add(resetBtn);

            RefreshUi();
        }

        private void LevelButton_Click(object sender, EventArgs e)
        {
            if (!(sender is Button btn) || !(btn.Tag is int lvl)) return;
            Hide();
            using (var game = new Form1(lvl))
            {
                game.ShowDialog(this);
            }
            GameProgress.Load();
            RefreshUi();
            Show();
        }

        private void RefreshUi()
        {
            int maxLvl = Math.Min(10, GameProgress.LevelStars.Length - 1);
            int totalStars = 0;
            for (int l = 1; l <= maxLvl; l++) totalStars += GameProgress.LevelStars[l];

            _headerBestLabel.Text =
                $"Рекорд: {GameProgress.BestScore}  |  Монеты: {GameProgress.Coins}  |  " +
                $"Открыто: {GameProgress.UnlockedLevel}/10  |  Звёзды: {totalStars}/{maxLvl * 3}";

            for (int i = 0; i < 10; i++)
            {
                int lvl = i + 1;
                bool unlocked = lvl <= GameProgress.UnlockedLevel;
                int starsCount = lvl < GameProgress.LevelStars.Length ? GameProgress.LevelStars[lvl] : 0;
                bool doneFlag = lvl < GameProgress.LevelCompleted.Length && GameProgress.LevelCompleted[lvl];

                string stars = new string('★', starsCount) + new string('☆', 3 - starsCount);
                string done = doneFlag ? "ПРОЙДЕН" : (unlocked ? "Открыт" : "Закрыт");

                _levelButtons[i].Enabled = unlocked;
                _levelButtons[i].BackColor = unlocked ? Color.ForestGreen : Color.DimGray;
                _levelButtons[i].ForeColor = Color.White;
                _levelInfoLabels[i].Text = $"{done}\n{stars}";
            }
        }

        private void LevelSelectForm_Load(object sender, EventArgs e)
        {

        }
    }
}
