using System;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public sealed class MainMenuForm : Form
    {
        private readonly Label _statsLabel;
        private readonly Button _continueBtn;

        public MainMenuForm()
        {
            Text = "Mini Mario — Главное меню";
            ClientSize = new Size(640, 480);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 34, 58);

            GameProgress.Load();

            var title = new Label
            {
                Text = "MINI MARIO",
                Font = new Font("Consolas", 32f, FontStyle.Bold),
                ForeColor = Color.Gold,
                AutoSize = true,
                Location = new Point(185, 24)
            };
            Controls.Add(title);

            _statsLabel = new Label
            {
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                ForeColor = Color.LightSkyBlue,
                Size = new Size(580, 28),
                Location = new Point(30, 82),
                TextAlign = ContentAlignment.MiddleCenter
            };
            Controls.Add(_statsLabel);

            int btnW = 300;
            int btnH = 46;
            int leftX = (ClientSize.Width - btnW) / 2;
            int startY = 128;
            int gap = 58;

            var startBtn = MakeButton("Начать", leftX, startY, btnW, btnH, Color.ForestGreen, Color.White);
            startBtn.Click += (s, e) => OpenLevel(1);

            _continueBtn = MakeButton("Продолжить", leftX, startY + gap, btnW, btnH, Color.DodgerBlue, Color.White);
            _continueBtn.Click += (s, e) => OpenLevel(GameProgress.UnlockedLevel);

            var levelsBtn = MakeButton("Уровни", leftX, startY + gap * 2, btnW, btnH, Color.MediumSlateBlue, Color.White);
            levelsBtn.Click += (s, e) => OpenDialog(() => new LevelSelectForm());

            var shopBtn = MakeButton("Магазин", leftX, startY + gap * 3, btnW, btnH, Color.Gold, Color.Black);
            shopBtn.Click += (s, e) => OpenDialog(() => new ShopForm());

            var settingsBtn = MakeButton("Настройки", leftX, startY + gap * 4, btnW, btnH, Color.FromArgb(68, 78, 108), Color.White);
            settingsBtn.Click += (s, e) => OpenSettingsDialog();

            Controls.AddRange(new Control[] { startBtn, _continueBtn, levelsBtn, shopBtn, settingsBtn });
            RefreshStats();
        }

        private static Button MakeButton(string text, int x, int y, int w, int h, Color bg, Color fg)
        {
            return new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                Font = new Font("Consolas", 13f, FontStyle.Bold),
                BackColor = bg,
                ForeColor = fg,
                FlatStyle = FlatStyle.Flat
            };
        }

        private void OpenLevel(int level)
        {
            Hide();
            using (var game = new Form1(level))
            {
                game.ShowDialog(this);
            }
            GameProgress.Load();
            RefreshStats();
            Show();
        }

        private void OpenDialog<TForm>(Func<TForm> factory) where TForm : Form
        {
            Hide();
            using (var form = factory())
            {
                form.ShowDialog(this);
            }
            GameProgress.Load();
            RefreshStats();
            Show();
        }

        private void OpenSettingsDialog()
        {
            using (var dlg = new Form
            {
                Text = "Настройки",
                ClientSize = new Size(420, 260),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(32, 38, 56),
                ForeColor = Color.White
            })
            {
                var info = new Label
                {
                    Text =
                        "Управление в игре:\n" +
                        "A / D или ← / → — движение\n" +
                        "Space — прыжок / отскок от стен\n" +
                        "E — рывок   |   F11 — полный экран\n" +
                        "1 / 2 / F — сердце, щит, выстрел",
                    Font = new Font("Consolas", 10.5f, FontStyle.Bold),
                    Location = new Point(22, 20),
                    Size = new Size(376, 120)
                };

                var resetBtn = new Button
                {
                    Text = "Сбросить прогресс",
                    Font = new Font("Consolas", 10.5f, FontStyle.Bold),
                    Location = new Point(22, 165),
                    Size = new Size(180, 38),
                    BackColor = Color.IndianRed,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                resetBtn.Click += (s, e) =>
                {
                    GameProgress.Reset();
                    RefreshStats();
                    MessageBox.Show(dlg, "Прогресс и монеты сброшены.", "Готово");
                };

                var closeBtn = new Button
                {
                    Text = "Закрыть",
                    Font = new Font("Consolas", 10.5f, FontStyle.Bold),
                    Location = new Point(218, 165),
                    Size = new Size(180, 38),
                    BackColor = Color.FromArgb(70, 80, 110),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                closeBtn.Click += (s, e) => dlg.Close();

                dlg.Controls.AddRange(new Control[] { info, resetBtn, closeBtn });
                dlg.ShowDialog(this);
            }
            RefreshStats();
        }

        private void RefreshStats()
        {
            int totalStars = 0;
            for (int l = 1; l <= GameProgress.MaxLevels; l++)
                totalStars += GameProgress.LevelStars[l];

            _statsLabel.Text =
                $"Монеты: {GameProgress.Coins}  |  Рекорд: {GameProgress.BestScore}  |  " +
                $"Открыто: {GameProgress.UnlockedLevel}/{GameProgress.MaxLevels}  |  Звёзды: {totalStars}/{GameProgress.MaxLevels * 3}";

            _continueBtn.Text = $"Продолжить (Уровень {GameProgress.UnlockedLevel})";
        }
    }
}
