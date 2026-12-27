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
            ClientSize = new Size(640, 420);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(30, 48, 82);

            GameProgress.Load();

            var title = new Label
            {
                Text = "MINI MARIO",
                Font = new Font("Consolas", 28f, FontStyle.Bold),
                ForeColor = Color.Gold,
                AutoSize = true,
                Location = new Point(205, 24)
            };
            Controls.Add(title);

            _headerBestLabel = new Label
            {
                Font = new Font("Consolas", 13f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(195, 82)
            };
            Controls.Add(_headerBestLabel);

            for (int i = 0; i < 3; i++)
            {
                int levelNum = i + 1;
                int x = 55 + i * 185;

                var panel = new Panel
                {
                    Size = new Size(160, 175),
                    Location = new Point(x, 135),
                    BackColor = Color.FromArgb(46, 72, 118)
                };

                var btn = new Button
                {
                    Text = $"Уровень {levelNum}",
                    Font = new Font("Consolas", 13f, FontStyle.Bold),
                    Size = new Size(136, 54),
                    Location = new Point(12, 16),
                    FlatStyle = FlatStyle.Flat,
                    Tag = levelNum
                };
                btn.Click += LevelButton_Click;
                panel.Controls.Add(btn);
                _levelButtons[i] = btn;

                var info = new Label
                {
                    Font = new Font("Consolas", 10f),
                    ForeColor = Color.LightGray,
                    Size = new Size(136, 86),
                    Location = new Point(12, 80),
                    TextAlign = ContentAlignment.TopCenter
                };
                panel.Controls.Add(info);
                _levelInfoLabels[i] = info;

                Controls.Add(panel);
            }

            var resetBtn = new Button
            {
                Text = "Сбросить прогресс",
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                Size = new Size(210, 40),
                Location = new Point(215, 342),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.IndianRed,
                ForeColor = Color.White
            };
            resetBtn.Click += (s, e) =>
            {
                GameProgress.Reset();
                RefreshUi();
            };
            Controls.Add(resetBtn);

            RefreshUi();
        }

        private void RefreshUi()
        {
            _headerBestLabel.Text = $"Общий рекорд: {GameProgress.BestScore}   |   Открыто: {GameProgress.UnlockedLevel}/3";

            for (int i = 0; i < 3; i++)
            {
                int levelNum = i + 1;
                bool unlocked = levelNum <= GameProgress.UnlockedLevel;
                int best = GameProgress.LevelBests[levelNum];

                _levelButtons[i].Enabled = unlocked;
                _levelButtons[i].BackColor = unlocked ? Color.ForestGreen : Color.DimGray;
                _levelButtons[i].ForeColor = unlocked ? Color.White : Color.DarkGray;

                _levelInfoLabels[i].Text = unlocked
                    ? $"Статус: Открыт\nРекорд: {best}"
                    : "Статус: Закрыт\nПройди пред.";
            }
        }

        private void LevelButton_Click(object sender, EventArgs e)
        {
            int level = (int)((Button)sender).Tag;
            Hide();
            using (var game = new Form1(level))
            {
                game.ShowDialog(this);
            }
            GameProgress.Load();
            RefreshUi();
            Show();
            Activate();
        }
    }
}
