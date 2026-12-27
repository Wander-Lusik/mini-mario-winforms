using System;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public class WorldMapForm : Form
    {
        private readonly int _startLevel;

        public WorldMapForm(int startLevel = 1)
        {
            _startLevel = Math.Max(1, Math.Min(10, startLevel));
            Text = "Mini Mario — Карта локаций";
            ClientSize = new Size(720, 460);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 34, 56);

            var title = new Label
            {
                Text = "ВЫБОР ЛОКАЦИИ (10 УРОВНЕЙ)",
                Font = new Font("Consolas", 18f, FontStyle.Bold),
                ForeColor = Color.Gold,
                AutoSize = false,
                Size = new Size(660, 40),
                Location = new Point(30, 16),
                TextAlign = ContentAlignment.MiddleCenter
            };
            Controls.Add(title);

            AddWorldCard("Мир 1: Луга (1–3)", "Базовые платформы, прыгуны, редкие стрелки", 1, Color.ForestGreen, 70);
            AddWorldCard("Мир 2: Подземелье (4–7)", "Умеренные группы мобов, узкие стены, шипы", 4, Color.DarkSlateBlue, 174);
            AddWorldCard("Мир 3: Облачный замок (8–10)", "Больше стрелков, рывковые секции, финал", 8, Color.DarkViolet, 278);

            var backBtn = new Button
            {
                Text = "Вернуться в меню",
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                Size = new Size(240, 42),
                Location = new Point(240, 396),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.SlateGray,
                ForeColor = Color.White
            };
            backBtn.Click += (s, e) => Close();
            Controls.Add(backBtn);
        }

        private void AddWorldCard(string title, string desc, int fromLvl, Color accent, int y)
        {
            var panel = new Panel
            {
                Size = new Size(660, 90),
                Location = new Point(30, y),
                BackColor = Color.FromArgb(40, 56, 88)
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Consolas", 13f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(16, 13)
            };

            var lblDesc = new Label
            {
                Text = desc,
                Font = new Font("Consolas", 10f),
                ForeColor = Color.LightGray,
                AutoSize = true,
                Location = new Point(16, 46)
            };

            var btn = new Button
            {
                Text = $"Старт ({fromLvl})",
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                Size = new Size(135, 52),
                Location = new Point(505, 19),
                FlatStyle = FlatStyle.Flat,
                BackColor = accent,
                ForeColor = Color.White
            };
            btn.Click += (s, e) =>
            {
                Hide();
                using (var game = new Form1(fromLvl))
                {
                    game.ShowDialog(this);
                }
                Show();
            };

            panel.Controls.Add(lblTitle);
            panel.Controls.Add(lblDesc);
            panel.Controls.Add(btn);
            Controls.Add(panel);
        }
    }
}
