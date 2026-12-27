using System;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class LevelSelectForm : Form
    {
        private readonly Label _headerBestLabel;
        private readonly Button[] _levelButtons = new Button[3];
        private readonly Label[] _levelInfoLabels = new Label[3];

        public LevelSelectForm()
        {
            Text = "Mini Mario — Выбор уровня";
            ClientSize = new Size(660, 430);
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
                Location = new Point(215, 22)
            });

            _headerBestLabel = new Label
            {
                Font = new Font("Consolas", 12f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(145, 80)
            };
            Controls.Add(_headerBestLabel);

            for (int i = 0; i < 3; i++)
            {
                int levelNum = i + 1;
                var panel = new Panel { Size = new Size(175, 195), Location = new Point(45 + i * 195, 130), BackColor = Color.FromArgb(46, 72, 118) };
                var btn = new Button { Text = $"Уровень {levelNum}", Font = new Font("Consolas", 13f, FontStyle.Bold), Size = new Size(151, 52), Location = new Point(12, 14), FlatStyle = FlatStyle.Flat, Tag = levelNum };
                btn.Click += LevelButton_Click;
                var info = new Label { Font = new Font("Consolas", 10f), ForeColor = Color.LightGray, Size = new Size(151, 110), Location = new Point(12, 74), TextAlign = ContentAlignment.TopCenter };
                panel.Controls.Add(btn);
                panel.Controls.Add(info);
                Controls.Add(panel);
                _levelButtons[i] = btn;
                _levelInfoLabels[i] = info;
            }

            var resetBtn = new Button
            {
                Text = "Сбросить прогресс",
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                Size = new Size(210, 40),
                Location = new Point(225, 355),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.IndianRed,
                ForeColor = Color.White
            };
            resetBtn.Click += (s, e) => { GameProgress.Reset(); RefreshUi(); };
            Controls.Add(resetBtn);

            RefreshUi();
        }

        private void RefreshUi()
        {
            int totalStars = GameProgress.LevelStars[1] + GameProgress.LevelStars[2] + GameProgress.LevelStars[3];
            _headerBestLabel.Text = $"Рекорд: {GameProgress.BestScore}  |  Открыто: {GameProgress.UnlockedLevel}/3  |  Звёзды: {totalStars}/9";

            for (int i = 0; i < 3; i++)
            {
                int lvl = i + 1;
                bool unlocked = lvl <= GameProgress.UnlockedLevel;
                string stars = new string('★', GameProgress.LevelStars[lvl]) + new string('☆', 3 - GameProgress.LevelStars[lvl]);
                string done = GameProgress.LevelCompleted[lvl] ? "ПРОЙДЕН" : (unlocked ? "Открыт" : "Закрыт");

                _levelButtons[i].Enabled = unlocked;
                _levelButtons[i].BackColor = unlocked ? Color.ForestGreen : Color.DimGray;
                _levelButtons[i].ForeColor = unlocked ? Color.White : Color.DarkGray;
                _levelInfoLabels[i].Text = unlocked
                    ? $"{done}\n{stars}\nРекорд: {GameProgress.LevelBests[lvl]}"
                    : "Закрыт\n☆☆☆\nПройди пред.";
            }
        }

        private void LevelButton_Click(object sender, EventArgs e)
        {
            int level = (int)((Button)sender).Tag;
            Hide();
            using (var game = new Form1(level))
                game.ShowDialog(this);
            GameProgress.Load();
            RefreshUi();
            Show();
            Activate();
        }
    }
}
