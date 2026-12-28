using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public sealed class GameHostForm : Form
    {
        private enum ScreenMode
        {
            Menu,
            LevelSelect,
            Lobby,
            Playing
        }

        private sealed class MenuSign
        {
            public string Text;
            public bool IsTitle;
            public RectangleF Rect;
            public float Angle;
            public float AngleVel;
            public bool Hovered;
            public Action OnClick;
        }

        private sealed class LevelTile
        {
            public int Level;
            public RectangleF Rect;
            public bool Unlocked;
            public bool Completed;
            public int Stars;
            public int Best;
            public bool Hovered;
            public float Tilt;
            public float TiltVel;
        }

        private sealed class ActionSign
        {
            public string Text;
            public RectangleF Rect;
            public Color BaseTop;
            public Color BaseBot;
            public Color TextColor;
            public bool Hovered;
            public Action OnClick;
        }

        private sealed class PauseButton
        {
            public string Text;
            public RectangleF Rect;
            public bool Hovered;
            public Action OnClick;
        }

        private sealed class EndButton
        {
            public string Text;
            public RectangleF Rect;
            public bool Hovered;
            public Action OnClick;
        }

        private const float VirtualW = 1067f;
        private const float VirtualH = 600f;
        private const float GameVirtualW = 800f;
        private const float GameVirtualH = 600f;
        private const int LobbyPixelW = 400;
        private const int LobbyPixelH = 300;
        private const float LobbyPw = 18f;
        private const float LobbyPh = 22f;

        private const int MaxLevels = GameProgress.MaxLevels;
        private const int MaxHp = 100;
        private int CurrentMaxHp => MaxHp + HeroProgression.BonusMaxHp;
        private const float Pw = 34f, Ph = 42f;
        private const float ShieldDuration = 4.5f;
        private const float FortifyDuration = 8.0f;
        private const float DashDuration = 0.34f;
        private const float DashCooldownDuration = 0.95f;
        private const float AttackDuration = 0.16f;
        private const float AttackCooldownDuration = 0.28f;

        private readonly Timer _timer;
        private readonly Stopwatch _sw = new Stopwatch();
        private readonly Random _rng = new Random();
        private double _lastTime;
        private float _animTime;

        private ScreenMode _mode = ScreenMode.Menu;
        private bool _inSettings;
        private bool _fullscreenApplied;
        private bool _exiting;
        private CastleBackground _bg;
        private int _bgTheme = 1;

        private readonly List<MenuSign> _menuSigns = new List<MenuSign>();
        private readonly List<LevelTile> _levelTiles = new List<LevelTile>();
        private readonly List<ActionSign> _levelActions = new List<ActionSign>();
        private readonly List<PauseButton> _pauseButtons = new List<PauseButton>();
        private readonly List<EndButton> _endButtons = new List<EndButton>();

        private readonly LobbyTopDownRenderer _lobbyRenderer = new LobbyTopDownRenderer();
        private readonly RectangleF _tavernZone = new RectangleF(38f, 195f, 64f, 64f);
        private bool _up, _down;
        private int _lobbyFacingY = 1;
        private float _lobbyDummyHurtTimer;
        private int _lobbyDummyHits;
        private string _lobbyPrompt = "";
        private int _lobbyInteractId;

        private float _cameraY;

        private LevelDefinition _level;
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly List<Projectile> _playerProjectiles = new List<Projectile>();
        private readonly List<Particle> _particles = new List<Particle>();

        private float _px, _py, _vx, _vy, _respawnX, _respawnY;
        private bool _onGround, _left, _right, _jumpHeld, _hasShield, _paused, _gameOver, _won, _campaignFinished;
        private int _facing = 1, _wallSlideSide, _lastWallSide, _score, _hp = MaxHp, _rallyHp, _currentLevel = 1, _secretCoins, _totalSecrets, _comboCount;
        private float _coyoteTimer, _jumpBufferTimer, _wallJumpLockTimer, _cameraX, _shakeTimer, _shakeMagnitude, _invulnTimer, _starTimer, _shieldTimer, _fortifyTimer, _rallyTimer, _hitStopTimer;
        private float _dashTimer, _dashCooldown, _dashDir;
        private float _attackTimer, _attackCooldown, _parryWindowTimer;

        private readonly Color _woodTop = Color.FromArgb(76, 53, 42);
        private readonly Color _woodHoverTop = Color.FromArgb(105, 77, 55);
        private readonly Color _woodBot = Color.FromArgb(29, 23, 22);
        private readonly Color _woodBorder = Color.FromArgb(18, 14, 16);
        private readonly Color _woodGrain = Color.FromArgb(85, 22, 16, 14);
        private readonly Color _ironLight = Color.FromArgb(150, 160, 165);
        private readonly Color _ironDark = Color.FromArgb(36, 40, 48);
        private readonly Color _accentGlow = Color.FromArgb(68, 224, 210);

        private readonly Font _menuTitleFont = new Font("Georgia", 25f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _menuBtnFont = new Font("Georgia", 20f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _headerFont = new Font("Georgia", 30f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _tileTitleFont = new Font("Georgia", 16f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _tileInfoFont = new Font("Consolas", 11.5f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _btnFont = new Font("Georgia", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _hudFont = new Font("Consolas", 12.5f, FontStyle.Bold);
        private readonly Font _smallFont = new Font("Consolas", 10f, FontStyle.Bold);
        private readonly Font _titleFont = new Font("Georgia", 28f, FontStyle.Bold, GraphicsUnit.Pixel);

        private readonly Pen _shieldPen = new Pen(Color.Cyan, 3f);
        private readonly Pen _fortifyPen = new Pen(Color.LimeGreen, 2.5f);
        private readonly Pen _qBorderPen = new Pen(Color.FromArgb(30, 22, 20), 2f);
        private readonly Pen _slashPen = new Pen(Color.White, 4f);
        private readonly SolidBrush _overlayBrush = new SolidBrush(Color.FromArgb(195, 8, 6, 14));
        private readonly SolidBrush _hudTextBrush = new SolidBrush(Color.FromArgb(238, 232, 224));
        private readonly SolidBrush _disabledTextBrush = new SolidBrush(Color.Gray);
        private readonly SolidBrush _particleBrush = new SolidBrush(Color.White);
        private readonly LinearGradientBrush _menuVignetteBrush;

        public GameHostForm()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();

            Text = "Mini Mario";
            KeyPreview = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(14, 12, 20);
            ClientSize = new Size(1067, 600);

            _menuVignetteBrush = new LinearGradientBrush(
                new RectangleF(0f, 0f, 540f, VirtualH),
                Color.FromArgb(205, 5, 4, 12),
                Color.FromArgb(0, 5, 4, 12),
                0f);

            GameProgress.Load();
            HeroProgression.Load();
            GameSettings.Load();
            SetBackgroundTheme(1);

            BuildMainMenu();
            BuildLevelSelectLayout();
            BuildPauseButtons();
            BuildEndButtons();

            _sw.Start();
            _lastTime = _sw.Elapsed.TotalSeconds;
            _timer = new Timer { Interval = 16 };
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (!_fullscreenApplied)
            {
                _fullscreenApplied = true;
                ApplyFullscreenState(true);
            }
        }

        private void ApplyFullscreenState(bool fullscreen)
        {
            GameSettings.Fullscreen = fullscreen;
            GameSettings.Save();

            if (fullscreen)
            {
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
                Bounds = Screen.FromControl(this).Bounds;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = FormWindowState.Normal;
                Size = new Size(1067, 600);
                StartPosition = FormStartPosition.CenterScreen;
            }
            Invalidate();
        }

        private void OpenChildMatchingMode(Form child)
        {
            DialogResult res;
            using (child)
            {
                child.StartPosition = FormStartPosition.Manual;
                child.FormBorderStyle = GameSettings.Fullscreen ? FormBorderStyle.None : FormBorderStyle.Sizable;
                child.WindowState = GameSettings.Fullscreen ? FormWindowState.Maximized : FormWindowState.Normal;
                child.Bounds = Bounds;
                res = child.ShowDialog(this);
            }

            if (child is WorldMapForm wm && res == DialogResult.OK && wm.SelectedLevel > 0)
            {
                if (HeroProgression.CanPlayStage(wm.SelectedLevel))
                    StartLevel(wm.SelectedLevel);
                return;
            }

            _left = _right = _up = _down = _jumpHeld = false;
            _lastTime = _sw.Elapsed.TotalSeconds;
            RefreshLevelTiles();
            Invalidate();
        }

        private void OpenTavern()
        {
            using (var tavern = new TavernForm())
            {
                tavern.ShowDialog(this);
            }
            _left = _right = _up = _down = _jumpHeld = false;
            _lastTime = _sw.Elapsed.TotalSeconds;
            RefreshLevelTiles();
            Invalidate();
        }

        private void SetBackgroundTheme(int theme)
        {
            theme = ((theme - 1) % 3) + 1;
            if (_bg != null && _bgTheme == theme) return;
            _bg?.Dispose();
            _bgTheme = theme;
            _bg = new CastleBackground(theme);
        }

        private void SwitchMode(ScreenMode mode)
        {
            _mode = mode;
            _paused = false;
            _left = _right = _up = _down = _jumpHeld = false;
            Cursor = Cursors.Default;
            if (mode == ScreenMode.Menu)
            {
                SetBackgroundTheme(1);
                BuildMainMenu();
            }
            else if (mode == ScreenMode.LevelSelect)
            {
                SetBackgroundTheme(1);
                RefreshLevelTiles();
            }
            Invalidate();
        }

        private void EnterLobby()
        {
            SetBackgroundTheme(1);
            _particles.Clear();
            _px = 192f;
            _py = 180f;
            _vx = _vy = _cameraX = 0f;
            _dashTimer = _dashCooldown = _attackTimer = _attackCooldown = _parryWindowTimer = 0f;
            _coyoteTimer = _jumpBufferTimer = _wallJumpLockTimer = 0f;
            _lobbyDummyHurtTimer = 0f;
            _lobbyPrompt = "";
            _lobbyInteractId = 0;
            _lobbyFacingY = 1;
            _onGround = true;
            _left = _right = _up = _down = _jumpHeld = false;
            _paused = _gameOver = _won = false;
            _facing = 1;
            _mode = ScreenMode.Lobby;
            _lastTime = _sw.Elapsed.TotalSeconds;
            Cursor = Cursors.Default;
            Invalidate();
        }

        private void BuildMainMenu()
        {
            _inSettings = false;
            _menuSigns.Clear();

            float startY = 122f;
            float gap = 82f;

            AddMenuSign("МЕНЮ", true, startY + gap * 0, null);
            AddMenuSign("ИГРАТЬ", false, startY + gap * 1, EnterLobby);
            AddMenuSign("НАСТРОЙКИ", false, startY + gap * 2, BuildSettingsMenu);
            AddMenuSign("ВЫХОД", false, startY + gap * 3, ExitApp);
        }

        private void BuildSettingsMenu()
        {
            _inSettings = true;
            _menuSigns.Clear();

            float startY = 122f;
            float gap = 82f;

            AddMenuSign("НАСТРОЙКИ", true, startY + gap * 0, null);
            AddMenuSign(GameSettings.Sound ? "ЗВУК: ВКЛ" : "ЗВУК: ВЫКЛ", false, startY + gap * 1, () =>
            {
                GameSettings.Sound = !GameSettings.Sound;
                GameSettings.Save();
                _menuSigns[1].Text = GameSettings.Sound ? "ЗВУК: ВКЛ" : "ЗВУК: ВЫКЛ";
                _menuSigns[1].AngleVel = 10f;
            });
            AddMenuSign(GameSettings.Fullscreen ? "ЭКРАН: ПОЛНЫЙ" : "ЭКРАН: ОКНО", false, startY + gap * 2, () =>
            {
                ApplyFullscreenState(!GameSettings.Fullscreen);
                _menuSigns[2].Text = GameSettings.Fullscreen ? "ЭКРАН: ПОЛНЫЙ" : "ЭКРАН: ОКНО";
                _menuSigns[2].AngleVel = -10f;
            });
            AddMenuSign(GameSettings.ScreenShake ? "ТРЯСКА: ВКЛ" : "ТРЯСКА: ВЫКЛ", false, startY + gap * 3, () =>
            {
                GameSettings.ScreenShake = !GameSettings.ScreenShake;
                GameSettings.Save();
                _menuSigns[3].Text = GameSettings.ScreenShake ? "ТРЯСКА: ВКЛ" : "ТРЯСКА: ВЫКЛ";
                _menuSigns[3].AngleVel = 10f;
            });
            AddMenuSign("НАЗАД", false, startY + gap * 4, BuildMainMenu);
        }

        private void AddMenuSign(string text, bool isTitle, float targetY, Action onClick)
        {
            float w = isTitle ? 300f : 290f;
            float h = isTitle ? 64f : 56f;
            float x = isTitle ? 89f : 94f;
            _menuSigns.Add(new MenuSign
            {
                Text = text,
                IsTitle = isTitle,
                Rect = new RectangleF(x, targetY, w, h),
                OnClick = onClick
            });
        }

        private void BuildLevelSelectLayout()
        {
            _levelTiles.Clear();
            _levelActions.Clear();

            int cols = 5;
            float tileW = 176f, tileH = 112f, gapX = 20f, gapY = 22f;
            float totalW = cols * tileW + (cols - 1) * gapX;
            float startX = (VirtualW - totalW) * 0.5f;
            float startY = 152f;

            for (int i = 0; i < MaxLevels; i++)
            {
                int lvl = i + 1;
                _levelTiles.Add(new LevelTile
                {
                    Level = lvl,
                    Rect = new RectangleF(startX + (i % cols) * (tileW + gapX), startY + (i / cols) * (tileH + gapY), tileW, tileH)
                });
            }

            float btnY = 442f, btnW = 186f, btnH = 50f, btnGap = 24f;
            float totalBtnW = 4 * btnW + 3 * btnGap;
            float btnStartX = (VirtualW - totalBtnW) * 0.5f;

            _levelActions.Add(new ActionSign { Text = "НАЗАД", Rect = new RectangleF(btnStartX + 0 * (btnW + btnGap), btnY, btnW, btnH), BaseTop = _woodTop, BaseBot = _woodBot, TextColor = Color.FromArgb(230, 218, 195), OnClick = () => SwitchMode(ScreenMode.Menu) });
            _levelActions.Add(new ActionSign { Text = "МАГАЗИН", Rect = new RectangleF(btnStartX + 1 * (btnW + btnGap), btnY, btnW, btnH), BaseTop = _woodTop, BaseBot = _woodBot, TextColor = Color.FromArgb(255, 218, 166), OnClick = () => OpenChildMatchingMode(new ShopForm()) });
            _levelActions.Add(new ActionSign { Text = "КАРТА ЛОКАЦИЙ", Rect = new RectangleF(btnStartX + 2 * (btnW + btnGap), btnY, btnW, btnH), BaseTop = _woodTop, BaseBot = _woodBot, TextColor = Color.FromArgb(230, 218, 195), OnClick = () => OpenChildMatchingMode(new WorldMapForm()) });
            _levelActions.Add(new ActionSign { Text = "СБРОСИТЬ", Rect = new RectangleF(btnStartX + 3 * (btnW + btnGap), btnY, btnW, btnH), BaseTop = _woodTop, BaseBot = _woodBot, TextColor = Color.FromArgb(255, 195, 185), OnClick = ResetProgress });
        }

        private void RefreshLevelTiles()
        {
            for (int i = 0; i < _levelTiles.Count; i++)
            {
                var t = _levelTiles[i];
                int lvl = t.Level;
                t.Unlocked = lvl <= GameProgress.UnlockedLevel && HeroProgression.CanPlayStage(lvl);
                t.Completed = GameProgress.LevelCompleted[lvl];
                t.Stars = GameProgress.LevelStars[lvl];
                t.Best = GameProgress.LevelBestScores[lvl];
            }
        }

        private void ResetProgress()
        {
            if (MessageBox.Show("Сбросить весь прогресс, монеты и улучшения?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            GameProgress.Reset();
            HeroProgression.Reset();
            RefreshLevelTiles();
        }

        private void BuildPauseButtons()
        {
            _pauseButtons.Clear();
            float w = 296f, h = 50f, x = (GameVirtualW - w) * 0.5f, startY = 205f, gap = 14f;
            _pauseButtons.Add(new PauseButton { Text = "ПРОДОЛЖИТЬ", Rect = new RectangleF(x, startY + 0 * (h + gap), w, h), OnClick = () => { _paused = false; _lastTime = _sw.Elapsed.TotalSeconds; Cursor = Cursors.Default; } });
            _pauseButtons.Add(new PauseButton { Text = "РЕСТАРТ", Rect = new RectangleF(x, startY + 1 * (h + gap), w, h), OnClick = () => { StartLevel(_currentLevel); Cursor = Cursors.Default; } });
            _pauseButtons.Add(new PauseButton { Text = "В ЛОББИ", Rect = new RectangleF(x, startY + 2 * (h + gap), w, h), OnClick = EnterLobby });
            _pauseButtons.Add(new PauseButton { Text = "В МЕНЮ", Rect = new RectangleF(x, startY + 3 * (h + gap), w, h), OnClick = () => SwitchMode(ScreenMode.Menu) });
        }

        private void BuildEndButtons()
        {
            _endButtons.Clear();
            float w = 296f, h = 50f, gap = 14f, x = (GameVirtualW - w) * 0.5f, startY = 235f;
            _endButtons.Add(new EndButton
            {
                Text = "ДАЛЬШЕ",
                Rect = new RectangleF(x, startY + 0 * (h + gap), w, h),
                OnClick = () =>
                {
                    int next = _currentLevel + 1;
                    if (_won && !_campaignFinished && next <= MaxLevels && HeroProgression.CanPlayStage(next))
                        StartLevel(next);
                    else
                        EnterLobby();
                }
            });
            _endButtons.Add(new EndButton { Text = "РЕСТАРТ", Rect = new RectangleF(x, startY + 1 * (h + gap), w, h), OnClick = () => StartLevel(_currentLevel) });
            _endButtons.Add(new EndButton { Text = "В ЛОББИ", Rect = new RectangleF(x, startY + 2 * (h + gap), w, h), OnClick = EnterLobby });
            _endButtons.Add(new EndButton { Text = "В МЕНЮ", Rect = new RectangleF(x, startY + 3 * (h + gap), w, h), OnClick = () => SwitchMode(ScreenMode.Menu) });
        }

        private void ExitApp()
        {
            if (_exiting) return;
            _exiting = true;
            Close();
            Application.ExitThread();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_exiting && e.CloseReason == CloseReason.UserClosing)
            {
                _exiting = true;
                Application.ExitThread();
            }
            base.OnFormClosing(e);
        }

        private void StartLevel(int level)
        {
            int clamped = Math.Max(1, Math.Min(MaxLevels, level));
            if (!HeroProgression.CanPlayStage(clamped))
                return;

            _currentLevel = clamped;
            _level = LevelData.CreateExtended(_currentLevel);
            SetBackgroundTheme(_currentLevel);

            _projectiles.Clear();
            _playerProjectiles.Clear();
            _particles.Clear();

            _respawnX = 80f; _respawnY = 420f;
            _px = _respawnX; _py = _respawnY;
            _vx = _vy = _cameraX = _shakeTimer = _invulnTimer = _starTimer = _shieldTimer = _fortifyTimer = _rallyTimer = _hitStopTimer = _dashTimer = _dashCooldown = _attackTimer = _attackCooldown = _parryWindowTimer = 0f;
            _onGround = _hasShield = _paused = _gameOver = _won = _campaignFinished = false;
            _facing = 1; _score = 0; _hp = CurrentMaxHp; _rallyHp = 0; _comboCount = 0; _secretCoins = 0; _totalSecrets = 0;
            foreach (var c in _level.Coins) if (c.Secret) _totalSecrets++;

            _cameraY = 0f;
            _mode = ScreenMode.Playing;
            _lastTime = _sw.Elapsed.TotalSeconds;
            Invalidate();
        }

        private RectangleF GetViewportRect(float vwBase, float vhBase)
        {
            float cw = Math.Max(1f, ClientSize.Width);
            float ch = Math.Max(1f, ClientSize.Height);
            float scale = Math.Min(cw / vwBase, ch / vhBase);
            float vw = vwBase * scale;
            float vh = vhBase * scale;
            return new RectangleF((cw - vw) * 0.5f, (ch - vh) * 0.5f, vw, vh);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.ClientSize = new System.Drawing.Size(282, 253);
            this.Name = "GameHostForm";
            this.Load += new System.EventHandler(this.GameHostForm_Load);
            this.ResumeLayout(false);
        }

        private void GameHostForm_Load(object sender, EventArgs e) { }

        private PointF ScreenToVirtual(Point p, float vwBase, float vhBase)
        {
            RectangleF vp = GetViewportRect(vwBase, vhBase);
            float scale = vp.Width / vwBase;
            return new PointF((p.X - vp.X) / scale, (p.Y - vp.Y) / scale);
        }

        private void PlaySound(Action a) { if (GameSettings.Sound) a(); }

        private void SpawnParticles(float x, float y, Color color, int count, float speed = 4f)
        {
            int add = Math.Min(count, Math.Max(0, 70 - _particles.Count));
            for (int i = 0; i < add; i++)
            {
                double a = _rng.NextDouble() * Math.PI * 2;
                double s = 0.8 + _rng.NextDouble() * speed;
                _particles.Add(new Particle { X = x, Y = y, Vx = (float)(Math.Cos(a) * s), Vy = (float)(Math.Sin(a) * s) - 1.2f, Size = 4f + (float)(_rng.NextDouble() * 4f), Life = 0.35f, MaxLife = 0.35f, Color = color });
            }
        }

        private void TriggerShake(float dur, float mag, float hitStop = 0f)
        {
            _hitStopTimer = Math.Max(_hitStopTimer, hitStop);
            if (!GameSettings.ScreenShake) return;
            _shakeTimer = Math.Max(_shakeTimer, dur);
            _shakeMagnitude = Math.Max(_shakeMagnitude, mag);
        }

        private void TriggerRallyHeal(int amount = 10)
        {
            if (_rallyHp <= 0 || _hp >= CurrentMaxHp) return;
            int heal = Math.Min(amount, Math.Min(_rallyHp, CurrentMaxHp - _hp));
            _hp += heal;
            _rallyHp -= heal;
            SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.LimeGreen, 8, 3f);
        }

        private void ActivateShield(float duration = ShieldDuration)
        {
            _hasShield = true;
            _shieldTimer = Math.Max(_shieldTimer, duration);
        }

        private void ClearShield()
        {
            _hasShield = false;
            _shieldTimer = 0f;
        }

        private void CompleteLevel()
        {
            if (_won) return;
            _won = true;
            _campaignFinished = _currentLevel == MaxLevels;
            GameProgress.AddCoins(10 + GameProgress.CoinBonusPerPickup * 2);
            _score += 100;
            GameProgress.RecordLevelScore(_currentLevel, _score, true, _secretCoins, _totalSecrets);
            PlaySound(GameAudio.PlayWin);
            SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Lime, 18, 5.5f);
        }

        private void DamageEnemy(int index, int damage, float knockbackDir, bool fromDashThorns = false)
        {
            var en = _level.Enemies[index];
            if (!en.Alive || en.HurtTimer > 0f) return;

            en.Hp -= damage;
            en.HurtTimer = 0.18f;
            en.Aggroed = true;
            en.Rect.X = Math.Max(en.MinX, Math.Min(en.MaxX - en.Rect.Width, en.Rect.X + knockbackDir * 14f));

            if (en.Hp <= 0)
            {
                en.Alive = false;
                _comboCount++;
                int reward = Math.Max(1, en.CoinReward) + GameProgress.CoinBonusPerPickup;
                GameProgress.AddCoins(reward);
                _score += (en.Flyer ? 65 : 50) + _comboCount * 10;

                int xpGain = Math.Max(5, en.XpReward);
                if (HeroProgression.AddXp(xpGain))
                {
                    _hp = CurrentMaxHp;
                    _rallyHp = 0;
                    _score += 150;
                    SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Aqua, 22, 6f);
                    PlaySound(GameAudio.PlayWin);
                }

                TriggerRallyHeal(fromDashThorns ? 16 : 12);
                SpawnParticles(en.Rect.X + 19f, en.Rect.Y + 19f, Color.Gold, 12, 4.8f);
                PlaySound(GameAudio.PlayCoin);
            }
            else
            {
                TriggerRallyHeal(5);
                SpawnParticles(en.Rect.X + 19f, en.Rect.Y + 14f, Color.White, 6, 3.2f);
                PlaySound(GameAudio.PlayHit);
            }

            _level.Enemies[index] = en;
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (IsDisposed || WindowState == FormWindowState.Minimized) return;
            double now = _sw.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.05, now - _lastTime);
            _lastTime = now;
            _animTime += dt;

            if (_mode == ScreenMode.Menu)
            {
                for (int i = 0; i < _menuSigns.Count; i++)
                {
                    var s = _menuSigns[i];
                    float target = s.Hovered && !s.IsTitle ? (float)Math.Sin(_animTime * 7.5f) * 3.2f : (float)Math.Sin(_animTime * 1.3f + i * 0.8f) * 0.45f;
                    s.AngleVel += (target - s.Angle) * 42f * dt;
                    s.AngleVel *= (float)Math.Exp(-7.5f * dt);
                    s.Angle = Math.Max(-10f, Math.Min(10f, s.Angle + s.AngleVel * dt));
                }
            }
            else if (_mode == ScreenMode.LevelSelect)
            {
                for (int i = 0; i < _levelTiles.Count; i++)
                {
                    var t = _levelTiles[i];
                    float target = t.Hovered && t.Unlocked ? (float)Math.Sin(_animTime * 7.5f + i) * 2.2f : 0f;
                    t.TiltVel += (target - t.Tilt) * 120f * dt;
                    t.TiltVel *= (float)Math.Pow(0.08, dt);
                    t.Tilt += t.TiltVel * dt;
                }
            }
            else if (_mode == ScreenMode.Lobby)
            {
                UpdateLobby(dt);
            }
            else
            {
                UpdatePlaying(dt);
            }

            Invalidate();
        }

        private void UpdateLobby(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var pt = _particles[i];
                pt.Life -= dt;
                if (pt.Life <= 0f) { _particles.RemoveAt(i); continue; }
                pt.Vy += 0.25f * dt * 60f;
                pt.X += pt.Vx * dt * 60f;
                pt.Y += pt.Vy * dt * 60f;
                _particles[i] = pt;
            }

            if (_shakeTimer > 0f) _shakeTimer = Math.Max(0f, _shakeTimer - dt);
            if (_attackTimer > 0f) _attackTimer = Math.Max(0f, _attackTimer - dt);
            if (_attackCooldown > 0f) _attackCooldown = Math.Max(0f, _attackCooldown - dt);
            if (_parryWindowTimer > 0f) _parryWindowTimer = Math.Max(0f, _parryWindowTimer - dt);
            if (_dashCooldown > 0f) _dashCooldown = Math.Max(0f, _dashCooldown - dt);
            if (_lobbyDummyHurtTimer > 0f) _lobbyDummyHurtTimer = Math.Max(0f, _lobbyDummyHurtTimer - dt);

            float step = dt * 60f;
            int dx = (_right ? 1 : 0) - (_left ? 1 : 0);
            int dy = (_down ? 1 : 0) - (_up ? 1 : 0);

            if (dx != 0) _facing = dx;
            if (dy != 0) _lobbyFacingY = dy;

            if (_dashTimer > 0f)
            {
                _dashTimer = Math.Max(0f, _dashTimer - dt);
                float dashSpeed = 6.2f;
                float norm = (dx != 0 && dy != 0) ? 0.7071f : 1f;
                _vx = (_dashDir != 0 ? _dashDir : _facing) * dashSpeed * norm;
                _vy = dy * dashSpeed * norm;
            }
            else
            {
                float speed = 2.6f;
                float norm = (dx != 0 && dy != 0) ? 0.7071f : 1f;
                _vx = dx * speed * norm;
                _vy = dy * speed * norm;
            }

            _px += _vx * step;
            _py += _vy * step;
            _lobbyRenderer.ClampPosition(ref _px, ref _py, LobbyPw, LobbyPh);

            var playerRect = new RectangleF(_px, _py, LobbyPw, LobbyPh);
            if (playerRect.IntersectsWith(_tavernZone))
            {
                _lobbyInteractId = 4;
                _lobbyPrompt = "[F / Enter] ТАВЕРНА";
                return;
            }

            _lobbyInteractId = _lobbyRenderer.DetectInteractZone(_px, _py, LobbyPw, LobbyPh);
            switch (_lobbyInteractId)
            {
                case 1:
                    _lobbyPrompt = "[F / Enter] SHOP";
                    break;
                case 2:
                    _lobbyPrompt = "[F / Enter] MAP";
                    break;
                case 3:
                    int stage = GameProgress.UnlockedLevel;
                    _lobbyPrompt = HeroProgression.CanPlayStage(stage)
                        ? $"[F / Enter] RUN LV.{stage}"
                        : $"НЕДОСТАТОЧНЫЙ УРОВЕНЬ (LVL {HeroProgression.RequiredHeroLevelForStage(stage)})";
                    break;
                default:
                    _lobbyPrompt = "";
                    break;
            }
        }

        private void TryLobbyDummySlash()
        {
            if (_attackCooldown > 0f) return;
            _attackTimer = AttackDuration;
            _attackCooldown = AttackCooldownDuration;
            _parryWindowTimer = 0.14f;

            var slash = new RectangleF(
                _facing > 0 ? _px + LobbyPw : _px - 22f,
                _py - 4f,
                22f,
                LobbyPh + 8f);

            if (slash.IntersectsWith(_lobbyRenderer.DummyZone))
            {
                _lobbyDummyHurtTimer = 0.18f;
                _lobbyDummyHits++;
                TriggerShake(0.06f, 3.5f);
                PlaySound(GameAudio.PlayHit);
            }
            else
            {
                PlaySound(GameAudio.PlayDash);
            }
        }

        private void TryLobbyInteract()
        {
            if (_lobbyInteractId == 1)
            {
                PlaySound(GameAudio.PlayCoin);
                OpenChildMatchingMode(new ShopForm());
            }
            else if (_lobbyInteractId == 2)
            {
                PlaySound(GameAudio.PlayCoin);
                OpenChildMatchingMode(new WorldMapForm());
            }
            else if (_lobbyInteractId == 3)
            {
                int targetStage = GameProgress.UnlockedLevel;
                if (HeroProgression.CanPlayStage(targetStage))
                {
                    PlaySound(GameAudio.PlayCoin);
                    StartLevel(targetStage);
                }
                else
                {
                    PlaySound(GameAudio.PlayHit);
                }
            }
            else if (_lobbyInteractId == 4)
            {
                PlaySound(GameAudio.PlayCoin);
                OpenTavern();
            }
        }

        private void UpdatePlaying(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var pt = _particles[i];
                pt.Life -= dt;
                if (pt.Life <= 0f) { _particles.RemoveAt(i); continue; }
                pt.Vy += 0.25f * dt * 60f; pt.X += pt.Vx * dt * 60f; pt.Y += pt.Vy * dt * 60f;
                _particles[i] = pt;
            }
            if (_shakeTimer > 0f) _shakeTimer = Math.Max(0f, _shakeTimer - dt);
            if (_hitStopTimer > 0f) { _hitStopTimer = Math.Max(0f, _hitStopTimer - dt); return; }
            if (_paused || _gameOver || _won) return;

            float step = dt * 60f;
            if (_invulnTimer > 0f) _invulnTimer = Math.Max(0f, _invulnTimer - dt);
            if (_starTimer > 0f) _starTimer = Math.Max(0f, _starTimer - dt);
            if (_fortifyTimer > 0f) _fortifyTimer = Math.Max(0f, _fortifyTimer - dt);
            if (_attackTimer > 0f) _attackTimer = Math.Max(0f, _attackTimer - dt);
            if (_attackCooldown > 0f) _attackCooldown = Math.Max(0f, _attackCooldown - dt);
            if (_parryWindowTimer > 0f) _parryWindowTimer = Math.Max(0f, _parryWindowTimer - dt);
            if (_dashCooldown > 0f) _dashCooldown = Math.Max(0f, _dashCooldown - dt);
            if (_wallJumpLockTimer > 0f) _wallJumpLockTimer = Math.Max(0f, _wallJumpLockTimer - dt);
            if (_coyoteTimer > 0f) _coyoteTimer = Math.Max(0f, _coyoteTimer - dt);
            if (_jumpBufferTimer > 0f) _jumpBufferTimer = Math.Max(0f, _jumpBufferTimer - dt);
            if (_hasShield && (_shieldTimer = Math.Max(0f, _shieldTimer - dt)) == 0f) _hasShield = false;
            if (_rallyTimer > 0f && (_rallyTimer = Math.Max(0f, _rallyTimer - dt)) == 0f) _rallyHp = 0;
            if (_level.BossHurtTimer > 0f) _level.BossHurtTimer = Math.Max(0f, _level.BossHurtTimer - dt);

            for (int i = 0; i < _level.QuestionBlocks.Count; i++)
            {
                var qb = _level.QuestionBlocks[i];
                if (qb.BumpOffset > 0f) { qb.BumpOffset = Math.Max(0f, qb.BumpOffset - dt * 65f); _level.QuestionBlocks[i] = qb; }
            }

            for (int i = 0; i < _level.CrumblePlatforms.Count; i++)
            {
                var cp = _level.CrumblePlatforms[i];
                if (cp.Triggered && !cp.Broken)
                {
                    cp.Timer -= dt;
                    if (cp.Timer <= 0f) { cp.Broken = true; cp.Timer = 3.0f; SpawnParticles(cp.Rect.X + cp.Rect.Width * 0.5f, cp.Rect.Y, Color.SandyBrown, 8, 2.5f); }
                }
                else if (cp.Broken)
                {
                    cp.Timer -= dt;
                    if (cp.Timer <= 0f) { cp.Broken = false; cp.Triggered = false; }
                }
                _level.CrumblePlatforms[i] = cp;
            }

            for (int i = 0; i < _level.MovingPlatforms.Count; i++)
            {
                var mp = _level.MovingPlatforms[i];
                mp.Phase += mp.Speed * dt;
                float nx = mp.BaseX + (float)Math.Sin(mp.Phase) * mp.RangeX;
                float ny = mp.BaseY + (float)Math.Sin(mp.Phase) * mp.RangeY;
                mp.Dx = nx - mp.Rect.X; mp.Dy = ny - mp.Rect.Y; mp.Rect.X = nx; mp.Rect.Y = ny;
                _level.MovingPlatforms[i] = mp;
                if (_onGround && Math.Abs((_py + Ph) - mp.Rect.Top) < 6f && _px + Pw > mp.Rect.Left && _px < mp.Rect.Right) { _px += mp.Dx; }
            }

            int dir = (_right ? 1 : 0) - (_left ? 1 : 0);
            if (_dashTimer > 0f) { _dashTimer = Math.Max(0f, _dashTimer - dt); _vx = _dashDir * 12.2f; }
            else { if (_wallJumpLockTimer <= 0f) { _vx = dir * 5.2f; if (dir != 0) _facing = dir; } _vy = Math.Min(15f, _vy + 0.65f * step); }

            _wallSlideSide = 0;
            _px = Math.Max(0f, _px + _vx * step);
            var rx = new RectangleF(_px, _py, Pw, Ph);
            foreach (var p in _level.Platforms) if (rx.IntersectsWith(p)) { if (_vx > 0) { _px = p.Left - Pw; _wallSlideSide = 1; } else if (_vx < 0) { _px = p.Right; _wallSlideSide = -1; } rx.X = _px; }
            foreach (var obs in _level.Obstacles) if (rx.IntersectsWith(obs.Rect)) { if (_vx > 0) { _px = obs.Rect.Left - Pw; if (obs.Kind == ObstacleKind.Tree) _wallSlideSide = 1; } else if (_vx < 0) { _px = obs.Rect.Right; if (obs.Kind == ObstacleKind.Tree) _wallSlideSide = -1; } rx.X = _px; }
            foreach (var qb in _level.QuestionBlocks) if (rx.IntersectsWith(qb.Rect)) { if (_vx > 0) { _px = qb.Rect.Left - Pw; _wallSlideSide = 1; } else if (_vx < 0) { _px = qb.Rect.Right; _wallSlideSide = -1; } rx.X = _px; }

            if (_wallSlideSide == 0 && !_onGround)
            {
                var lp = new RectangleF(_px - 2f, _py + 4f, 2f, Ph - 8f);
                var rp = new RectangleF(_px + Pw, _py + 4f, 2f, Ph - 8f);
                foreach (var p in _level.Platforms) { if (lp.IntersectsWith(p)) { _wallSlideSide = -1; break; } if (rp.IntersectsWith(p)) { _wallSlideSide = 1; break; } }
                if (_wallSlideSide == 0)
                    foreach (var obs in _level.Obstacles) { if (lp.IntersectsWith(obs.Rect)) { _wallSlideSide = -1; break; } if (rp.IntersectsWith(obs.Rect)) { _wallSlideSide = 1; break; } }
                if (_wallSlideSide == 0)
                    foreach (var qb in _level.QuestionBlocks) { if (lp.IntersectsWith(qb.Rect)) { _wallSlideSide = -1; break; } if (rp.IntersectsWith(qb.Rect)) { _wallSlideSide = 1; break; } }
            }
            if (!_onGround && _wallSlideSide != 0 && _vy > 2.4f) { _vy = 2.4f; _lastWallSide = _wallSlideSide; }

            bool wasGround = _onGround;
            _py += _vy * step;
            _onGround = false;
            var ry = new RectangleF(_px, _py, Pw, Ph);
            foreach (var p in _level.Platforms) if (ry.IntersectsWith(p)) { if (_vy > 0) { _py = p.Top - Ph; _vy = 0; _onGround = true; _lastWallSide = 0; } else if (_vy < 0) { _py = p.Bottom; _vy = 0; } ry.Y = _py; }
            foreach (var obs in _level.Obstacles) if (ry.IntersectsWith(obs.Rect)) { if (_vy > 0) { _py = obs.Rect.Top - Ph; _vy = 0; _onGround = true; _lastWallSide = 0; } else if (_vy < 0) { _py = obs.Rect.Bottom; _vy = 0; } ry.Y = _py; }
            foreach (var mp in _level.MovingPlatforms) if (ry.IntersectsWith(mp.Rect)) { if (_vy > 0) { _py = mp.Rect.Top - Ph; _vy = 0; _onGround = true; _lastWallSide = 0; } else if (_vy < 0) { _py = mp.Rect.Bottom; _vy = 0; } ry.Y = _py; }
            for (int i = 0; i < _level.CrumblePlatforms.Count; i++)
            {
                var cp = _level.CrumblePlatforms[i];
                if (!cp.Broken && ry.IntersectsWith(cp.Rect) && _vy >= 0)
                {
                    _py = cp.Rect.Top - Ph; _vy = 0; _onGround = true; _lastWallSide = 0; ry.Y = _py;
                    if (!cp.Triggered) { cp.Triggered = true; cp.Timer = 0.62f; _level.CrumblePlatforms[i] = cp; }
                }
            }
            for (int i = 0; i < _level.QuestionBlocks.Count; i++)
            {
                var qb = _level.QuestionBlocks[i];
                if (!ry.IntersectsWith(qb.Rect)) continue;
                if (_vy > 0) { _py = qb.Rect.Top - Ph; _vy = 0; _onGround = true; _lastWallSide = 0; }
                else if (_vy < 0)
                {
                    _py = qb.Rect.Bottom; _vy = 0;
                    if (!qb.Used)
                    {
                        qb.Used = true; qb.BumpOffset = 10f; _level.QuestionBlocks[i] = qb;
                        if (qb.Reward.HasValue) _level.PowerUps.Add(new PowerUp { Rect = new RectangleF(qb.Rect.X + 4f, qb.Rect.Y - 34f, 28, 28), Type = qb.Reward.Value });
                        else { _score += 20; GameProgress.AddCoins(2 + GameProgress.CoinBonusPerPickup); PlaySound(GameAudio.PlayCoin); }
                        SpawnParticles(qb.Rect.X + 18f, qb.Rect.Y, Color.Gold, 6);
                    }
                }
                ry.Y = _py;
            }

            if (wasGround && !_onGround && _vy >= 0f) _coyoteTimer = 0.12f;
            if (_jumpBufferTimer > 0f && (_onGround || _coyoteTimer > 0f || _wallSlideSide != 0)) TryJump();

            if (_py > GameVirtualH + 80f)
            {
                ApplyDamage(0f, 30);
                if (!_gameOver) { _px = _respawnX; _py = _respawnY; _vx = _vy = 0f; _cameraX = Math.Max(0f, _px - GameVirtualW * 0.35f); _invulnTimer = 1.6f; }
                return;
            }

            var pr = new RectangleF(_px, _py, Pw, Ph);
            foreach (var sp in _level.Springs) if (pr.IntersectsWith(sp.Rect) && _vy >= 0f) { _vy = sp.BounceVy; _onGround = false; PlaySound(GameAudio.PlayJump); }
            for (int i = 0; i < _level.Checkpoints.Count; i++) { var cp = _level.Checkpoints[i]; if (!cp.Activated && pr.IntersectsWith(cp.FlagRect)) { cp.Activated = true; _level.Checkpoints[i] = cp; _respawnX = cp.SpawnX; _respawnY = cp.SpawnY; _score += 40; } }
            foreach (var h in _level.Hazards) if (pr.IntersectsWith(h)) { ApplyDamage((pr.X + Pw * 0.5f) < (h.X + h.Width * 0.5f) ? -24f : 24f, 22); break; }
            for (int i = 0; i < _level.Coins.Count; i++)
            {
                var c = _level.Coins[i];
                if (!c.Collected && pr.IntersectsWith(c.Rect))
                {
                    c.Collected = true; _level.Coins[i] = c;
                    if (c.Secret) _secretCoins++;
                    GameProgress.AddCoins((c.Secret ? 5 : 1) + GameProgress.CoinBonusPerPickup);
                    _score += c.Secret ? 35 : 10;
                    PlaySound(GameAudio.PlayCoin);
                }
            }
            for (int i = 0; i < _level.PowerUps.Count; i++) { var pu = _level.PowerUps[i]; if (!pu.Collected && pr.IntersectsWith(pu.Rect)) { pu.Collected = true; _level.PowerUps[i] = pu; if (pu.Type == PowerUpType.Star) _starTimer = 6f; else ActivateShield(); _score += 25; PlaySound(GameAudio.PlayCoin); } }

            for (int i = 0; i < _level.Enemies.Count; i++)
            {
                var en = _level.Enemies[i];
                if (!en.Alive) continue;

                if (en.HurtTimer > 0f) en.HurtTimer = Math.Max(0f, en.HurtTimer - dt);
                if (en.AttackCooldown > 0f) en.AttackCooldown = Math.Max(0f, en.AttackCooldown - dt);

                float ex = en.Rect.X + en.Rect.Width * 0.5f;
                float ey = en.Rect.Y + en.Rect.Height * 0.5f;
                float dx = (_px + Pw * 0.5f) - ex;
                float dy = (_py + Ph * 0.5f) - ey;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                float dirToPlayer = Math.Abs(dx) > 6f ? Math.Sign(dx) : (en.PatrolDir != 0 ? en.PatrolDir : 1);

                en.Aggroed = dist <= en.AggroRange;

                if (!en.Aggroed)
                {
                    en.IsWindingUp = false;
                    en.StateTimer = 0f;
                    if (en.PatrolDir == 0) en.PatrolDir = 1;

                    en.Rect.X += en.PatrolDir * (en.SpeedX * 0.55f) * step;
                    if (en.Rect.X <= en.MinX) { en.Rect.X = en.MinX; en.PatrolDir = 1; }
                    else if (en.Rect.Right >= en.MaxX) { en.Rect.X = en.MaxX - en.Rect.Width; en.PatrolDir = -1; }

                    if (en.Flyer)
                    {
                        en.FlyPhase += en.FlySpeed * dt;
                        en.Rect.Y = en.FlyBaseY + (float)Math.Sin(en.FlyPhase) * en.FlyAmp;
                    }
                }
                else
                {
                    en.PatrolDir = (int)dirToPlayer;

                    if (en.Flyer)
                    {
                        float targetY = Math.Max(140f, Math.Min(470f, _py - 28f));
                        en.FlyBaseY += (targetY - en.FlyBaseY) * Math.Min(1f, dt * 2.8f);
                        en.FlyPhase += en.FlySpeed * 1.4f * dt;
                        en.Rect.Y = en.FlyBaseY + (float)Math.Sin(en.FlyPhase) * en.FlyAmp;
                        en.Rect.X = Math.Max(en.MinX, Math.Min(en.MaxX - en.Rect.Width, en.Rect.X + dirToPlayer * en.SpeedX * 1.15f * step));
                    }
                    else if (en.Shooter)
                    {
                        if (en.IsWindingUp)
                        {
                            en.StateTimer -= dt;
                            if (en.StateTimer <= 0f)
                            {
                                en.IsWindingUp = false;
                                en.AttackCooldown = 1.85f;
                                _projectiles.Add(new Projectile
                                {
                                    Rect = new RectangleF(en.Rect.X + (dirToPlayer > 0 ? en.Rect.Width : -12f), en.Rect.Y + 14f, 12, 12),
                                    Vx = dirToPlayer * 5.6f,
                                    Life = 3.5f,
                                    FromBoss = false
                                });
                                SpawnParticles(en.Rect.X + en.Rect.Width * 0.5f, en.Rect.Y + 16f, Color.Violet, 5, 2.5f);
                            }
                        }
                        else
                        {
                            if (dist < 140f)
                                en.Rect.X = Math.Max(en.MinX, Math.Min(en.MaxX - en.Rect.Width, en.Rect.X - dirToPlayer * en.SpeedX * 0.7f * step));
                            else if (dist > 280f)
                                en.Rect.X = Math.Max(en.MinX, Math.Min(en.MaxX - en.Rect.Width, en.Rect.X + dirToPlayer * en.SpeedX * 0.75f * step));

                            if (en.AttackCooldown <= 0f)
                            {
                                en.IsWindingUp = true;
                                en.StateTimer = 0.45f;
                            }
                        }
                    }
                    else
                    {
                        if (en.IsWindingUp)
                        {
                            en.StateTimer -= dt;
                            if (en.StateTimer <= 0f)
                            {
                                en.IsWindingUp = false;
                                en.DashVx = dirToPlayer * 6.8f;
                                en.AttackCooldown = 1.45f;
                            }
                        }
                        else if (Math.Abs(en.DashVx) > 0.2f)
                        {
                            en.Rect.X = Math.Max(en.MinX, Math.Min(en.MaxX - en.Rect.Width, en.Rect.X + en.DashVx * step));
                            en.DashVx *= (float)Math.Pow(0.84, step);
                        }
                        else
                        {
                            if (dist > 64f)
                                en.Rect.X = Math.Max(en.MinX, Math.Min(en.MaxX - en.Rect.Width, en.Rect.X + dirToPlayer * en.SpeedX * 1.15f * step));

                            if (dist <= 95f && en.AttackCooldown <= 0f)
                            {
                                en.IsWindingUp = true;
                                en.StateTimer = 0.38f;
                            }
                        }
                    }
                }

                _level.Enemies[i] = en;

                if (pr.IntersectsWith(en.Rect))
                {
                    int dashDmg = CombatSystem.GetDashDamage(_starTimer > 0f);
                    if (_starTimer > 0f || (_dashTimer > 0f && dashDmg > 0))
                    {
                        int dmg = _starTimer > 0f ? Math.Max(dashDmg, 20) : dashDmg;
                        DamageEnemy(i, dmg, pr.X < en.Rect.X ? -1f : 1f, fromDashThorns: _dashTimer > 0f);
                        TriggerShake(0.09f, 4.5f, 0.03f);
                    }
                    else if (_dashTimer <= 0f)
                    {
                        ApplyDamage(pr.X < en.Rect.X ? -28f : 28f, en.Shooter ? 24 : 20);
                    }
                }
            }

            if (_level.HasBoss && _level.BossHp > 0)
            {
                bool enraged = _level.BossHp <= _level.BossMaxHp / 2;
                _level.BossRect.X += _level.BossSpeedX * (enraged ? 1.3f : 1.0f) * step;
                if (_level.BossRect.X < _level.BossMinX) { _level.BossRect.X = _level.BossMinX; _level.BossSpeedX = Math.Abs(_level.BossSpeedX); }
                else if (_level.BossRect.Right > _level.BossMaxX) { _level.BossRect.X = _level.BossMaxX - _level.BossRect.Width; _level.BossSpeedX = -Math.Abs(_level.BossSpeedX); }

                if (pr.IntersectsWith(_level.BossRect))
                {
                    int dashDmg = CombatSystem.GetDashDamage(_starTimer > 0f);
                    if ((_starTimer > 0f || (_dashTimer > 0f && dashDmg > 0)) && _level.BossHurtTimer <= 0f)
                    {
                        int dmg = _starTimer > 0f ? Math.Max(dashDmg, 2) : dashDmg;
                        _level.BossHp = Math.Max(0, _level.BossHp - dmg);
                        _level.BossHurtTimer = 0.55f;
                        _score += 120;
                        if (_level.BossHp <= 0) CompleteLevel();
                    }
                    else if (_dashTimer <= 0f && _level.BossHurtTimer <= 0f)
                    {
                        ApplyDamage(pr.X < _level.BossRect.X ? -32f : 32f, 28);
                    }
                }
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var pj = _projectiles[i];
                pj.Rect.X += pj.Vx * step; pj.Life -= dt;
                if (pj.Life <= 0f) { _projectiles.RemoveAt(i); continue; }
                if (pr.IntersectsWith(pj.Rect))
                {
                    if (_starTimer > 0f || _dashTimer > 0f || _hasShield) { if (_hasShield && _starTimer <= 0f && _dashTimer <= 0f) { ClearShield(); _invulnTimer = 0.6f; } }
                    else ApplyDamage(pj.Vx > 0 ? 22f : -22f, pj.FromBoss ? 26 : 18);
                    _projectiles.RemoveAt(i); continue;
                }
                _projectiles[i] = pj;
            }

            for (int i = _playerProjectiles.Count - 1; i >= 0; i--)
            {
                var pp = _playerProjectiles[i];
                pp.Rect.X += pp.Vx * step;
                pp.Life -= dt;

                int dmg = pp.Damage > 0 ? pp.Damage : CombatSystem.GetFireballDamage(_fortifyTimer > 0f);
                bool hit = false;

                for (int j = 0; j < _level.Enemies.Count; j++)
                {
                    var en = _level.Enemies[j];
                    if (en.Alive && pp.Rect.IntersectsWith(en.Rect))
                    {
                        DamageEnemy(j, dmg, pp.Vx >= 0 ? 1f : -1f);
                        hit = true;
                        break;
                    }
                }

                if (!hit && _level.HasBoss && _level.BossHp > 0 && pp.Rect.IntersectsWith(_level.BossRect))
                {
                    _level.BossHp = Math.Max(0, _level.BossHp - dmg);
                    _level.BossHurtTimer = 0.25f;
                    _score += 100;
                    if (_level.BossHp <= 0) CompleteLevel();
                    hit = true;
                }

                if (hit || pp.Life <= 0f) _playerProjectiles.RemoveAt(i);
                else _playerProjectiles[i] = pp;
            }

            if (!_level.HasBoss && pr.IntersectsWith(_level.Goal) && PortalOpen())
            {
                CompleteLevel();
                if (!_campaignFinished)
                {
                    int next = _currentLevel + 1;
                    if (HeroProgression.CanPlayStage(next)) { StartLevel(next); return; }
                }
            }

            float targetCam = Math.Max(0f, _px - GameVirtualW * 0.35f);
            _cameraX += (targetCam - _cameraX) * (1f - (float)Math.Pow(0.88, step));
            float targetCamY = Math.Min(0f, _py - 330f);
            _cameraY += (targetCamY - _cameraY) * (1f - (float)Math.Pow(0.88, step));
        }

        private void ApplyDamage(float knockbackX, int baseDamage)
        {
            if (_starTimer > 0f || _invulnTimer > 0f || _dashTimer > 0f) return;
            PlaySound(GameAudio.PlayHit);
            if (_hasShield) { ClearShield(); _invulnTimer = 0.9f; _vy = -8.5f; TriggerShake(0.15f, 6f, 0.05f); return; }
            int dmg = CombatSystem.ComputeIncomingDamage(baseDamage, _fortifyTimer > 0f, _starTimer > 0f, _dashTimer > 0f);
            _hp = Math.Max(0, _hp - dmg);
            _rallyHp = Math.Min(CurrentMaxHp - _hp, _rallyHp + (int)Math.Round(dmg * 0.65f));
            _rallyTimer = 2.4f;
            _comboCount = 0;
            _invulnTimer = 1.2f; _vy = -8.5f; _px += knockbackX;
            TriggerShake(0.2f, 8f, 0.06f);
            SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Crimson, 12);
            if (_hp <= 0) _gameOver = true;
        }

        private void TryMeleeAttack()
        {
            if (_attackCooldown > 0f || _gameOver || _won || _paused) return;
            _attackTimer = AttackDuration;
            _attackCooldown = AttackCooldownDuration;
            _parryWindowTimer = 0.14f;
            if (_onGround) _px += _facing * 6f;

            var slash = new RectangleF(_facing > 0 ? _px + Pw - 4f : _px - 56f, _py - 8f, 60f, Ph + 16f);
            bool hitAny = false;

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var pj = _projectiles[i];
                if (slash.IntersectsWith(pj.Rect))
                {
                    _playerProjectiles.Add(new Projectile
                    {
                        Rect = pj.Rect,
                        Vx = _facing * 12.5f,
                        Life = 2.5f,
                        FromBoss = false,
                        Damage = CombatSystem.GetFireballDamage(_fortifyTimer > 0f)
                    });
                    _projectiles.RemoveAt(i);
                    hitAny = true;
                    _score += 45;
                    TriggerRallyHeal(10);
                }
            }

            int slashDmg = CombatSystem.GetMeleeDamage(
                starActive: _starTimer > 0f,
                fortifyActive: _fortifyTimer > 0f,
                parryWindowActive: _parryWindowTimer > 0f);

            for (int i = 0; i < _level.Enemies.Count; i++)
            {
                var en = _level.Enemies[i];
                if (en.Alive && slash.IntersectsWith(en.Rect))
                {
                    DamageEnemy(i, slashDmg, _facing);
                    hitAny = true;
                }
            }

            if (_level.HasBoss && _level.BossHp > 0 && _level.BossHurtTimer <= 0f && slash.IntersectsWith(_level.BossRect))
            {
                _level.BossHp = Math.Max(0, _level.BossHp - slashDmg);
                _level.BossHurtTimer = 0.35f;
                hitAny = true;
                _score += 110;
                if (_level.BossHp <= 0) CompleteLevel();
            }

            if (hitAny) TriggerShake(0.08f, 4.5f, 0.03f);
            PlaySound(GameAudio.PlayDash);
        }

        private void TryDash()
        {
            if (_dashCooldown > 0f || _dashTimer > 0f || _gameOver || _won || _paused) return;
            _dashDir = (_right ? 1 : 0) - (_left ? 1 : 0);
            if (_dashDir == 0) _dashDir = _facing;
            _facing = (int)_dashDir;
            _dashTimer = DashDuration;
            _dashCooldown = DashCooldownDuration * GameProgress.DashCooldownMultiplier * HeroProgression.DashCooldownFactor;
            _vy = 0f;
            PlaySound(GameAudio.PlayDash);
        }

        private void TryJump()
        {
            if (_onGround || _coyoteTimer > 0f) { _vy = -13.5f; _onGround = false; _coyoteTimer = _jumpBufferTimer = 0f; _jumpHeld = true; PlaySound(GameAudio.PlayJump); return; }
            int wallSide = _wallSlideSide != 0 ? _wallSlideSide : _lastWallSide;
            if (wallSide != 0) { _vy = -13f; _vx = -wallSide * 8.2f; _facing = -wallSide; _wallJumpLockTimer = 0.16f; _jumpBufferTimer = 0f; _wallSlideSide = _lastWallSide = 0; _jumpHeld = true; PlaySound(GameAudio.PlayJump); }
        }

        private bool IsEndButtonVisible(int index)
        {
            int next = _currentLevel + 1;
            return !(index == 0 && (!_won || _campaignFinished || next > MaxLevels || !HeroProgression.CanPlayStage(next)));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_mode == ScreenMode.Menu)
            {
                PointF pt = ScreenToVirtual(e.Location, VirtualW, VirtualH);
                bool hover = false;
                for (int i = 0; i < _menuSigns.Count; i++)
                {
                    var s = _menuSigns[i];
                    bool now = !s.IsTitle && s.Rect.Contains(pt);
                    if (now && !s.Hovered) s.AngleVel = (pt.X < s.Rect.X + s.Rect.Width * 0.5f) ? 6f : -6f;
                    s.Hovered = now;
                    if (now) hover = true;
                }
                Cursor = hover ? Cursors.Hand : Cursors.Default;
            }
            else if (_mode == ScreenMode.LevelSelect)
            {
                PointF pt = ScreenToVirtual(e.Location, VirtualW, VirtualH);
                bool hover = false;
                for (int i = 0; i < _levelTiles.Count; i++) { var t = _levelTiles[i]; t.Hovered = t.Unlocked && t.Rect.Contains(pt); if (t.Hovered) hover = true; }
                for (int i = 0; i < _levelActions.Count; i++) { var a = _levelActions[i]; a.Hovered = a.Rect.Contains(pt); if (a.Hovered) hover = true; }
                Cursor = hover ? Cursors.Hand : Cursors.Default;
            }
            else if (_mode == ScreenMode.Lobby)
            {
                Cursor = Cursors.Default;
            }
            else if (_paused && !_gameOver && !_won)
            {
                PointF pt = ScreenToVirtual(e.Location, GameVirtualW, GameVirtualH);
                bool hover = false;
                for (int i = 0; i < _pauseButtons.Count; i++) { var b = _pauseButtons[i]; b.Hovered = b.Rect.Contains(pt); if (b.Hovered) hover = true; }
                Cursor = hover ? Cursors.Hand : Cursors.Default;
            }
            else if (_gameOver || _won)
            {
                PointF pt = ScreenToVirtual(e.Location, GameVirtualW, GameVirtualH);
                bool hover = false;
                for (int i = 0; i < _endButtons.Count; i++)
                {
                    var b = _endButtons[i];
                    b.Hovered = IsEndButtonVisible(i) && b.Rect.Contains(pt);
                    if (b.Hovered) hover = true;
                }
                Cursor = hover ? Cursors.Hand : Cursors.Default;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (_mode == ScreenMode.Menu)
            {
                PointF pt = ScreenToVirtual(e.Location, VirtualW, VirtualH);
                for (int i = 0; i < _menuSigns.Count; i++)
                {
                    var s = _menuSigns[i];
                    if (!s.IsTitle && s.Rect.Contains(pt)) { PlaySound(GameAudio.PlayCoin); s.OnClick?.Invoke(); return; }
                }
            }
            else if (_mode == ScreenMode.LevelSelect)
            {
                PointF pt = ScreenToVirtual(e.Location, VirtualW, VirtualH);
                for (int i = 0; i < _levelTiles.Count; i++)
                {
                    var t = _levelTiles[i];
                    if (t.Unlocked && t.Rect.Contains(pt)) { PlaySound(GameAudio.PlayCoin); StartLevel(t.Level); return; }
                }
                for (int i = 0; i < _levelActions.Count; i++)
                {
                    var a = _levelActions[i];
                    if (a.Rect.Contains(pt)) { PlaySound(GameAudio.PlayCoin); a.OnClick?.Invoke(); return; }
                }
            }
            else if (_mode == ScreenMode.Lobby)
            {
                TryLobbyDummySlash();
            }
            else
            {
                if (_paused && !_gameOver && !_won)
                {
                    PointF pt = ScreenToVirtual(e.Location, GameVirtualW, GameVirtualH);
                    for (int i = 0; i < _pauseButtons.Count; i++)
                    {
                        var b = _pauseButtons[i];
                        if (b.Rect.Contains(pt)) { PlaySound(GameAudio.PlayCoin); b.OnClick?.Invoke(); return; }
                    }
                    return;
                }
                if (_gameOver || _won)
                {
                    PointF pt = ScreenToVirtual(e.Location, GameVirtualW, GameVirtualH);
                    for (int i = 0; i < _endButtons.Count; i++)
                    {
                        var b = _endButtons[i];
                        if (IsEndButtonVisible(i) && b.Rect.Contains(pt))
                        {
                            PlaySound(GameAudio.PlayCoin);
                            Cursor = Cursors.Default;
                            b.OnClick?.Invoke();
                            return;
                        }
                    }
                    return;
                }
                TryMeleeAttack();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.F11) { ApplyFullscreenState(!GameSettings.Fullscreen); return; }
            if (_mode == ScreenMode.Menu) { if (e.KeyCode == Keys.Escape) { if (_inSettings) BuildMainMenu(); else ExitApp(); } return; }
            if (_mode == ScreenMode.LevelSelect) { if (e.KeyCode == Keys.Escape) SwitchMode(ScreenMode.Menu); return; }

            if (_mode == ScreenMode.Lobby)
            {
                if (e.KeyCode == Keys.Escape) { SwitchMode(ScreenMode.Menu); return; }
                if (e.KeyCode == Keys.A || e.KeyCode == Keys.Left) _left = true;
                if (e.KeyCode == Keys.D || e.KeyCode == Keys.Right) _right = true;
                if (e.KeyCode == Keys.W || e.KeyCode == Keys.Up) _up = true;
                if (e.KeyCode == Keys.S || e.KeyCode == Keys.Down) _down = true;
                if (e.KeyCode == Keys.E) TryDash();
                if (e.KeyCode == Keys.J || e.KeyCode == Keys.X) TryLobbyDummySlash();
                if (e.KeyCode == Keys.F || e.KeyCode == Keys.Enter) TryLobbyInteract();
                return;
            }

            if (_gameOver || _won) return;

            if (e.KeyCode == Keys.Escape) { _paused = !_paused; _left = _right = _up = _down = _jumpHeld = false; Cursor = Cursors.Default; _lastTime = _sw.Elapsed.TotalSeconds; return; }
            if (_paused) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { _paused = false; _lastTime = _sw.Elapsed.TotalSeconds; } return; }
            if (e.KeyCode == Keys.A || e.KeyCode == Keys.Left) _left = true;
            if (e.KeyCode == Keys.D || e.KeyCode == Keys.Right) _right = true;
            if (e.KeyCode == Keys.E) TryDash();
            if (e.KeyCode == Keys.J || e.KeyCode == Keys.X) TryMeleeAttack();
            if (e.KeyCode == Keys.D1 && _hp < CurrentMaxHp && GameProgress.UseHeart()) { _hp = Math.Min(CurrentMaxHp, _hp + 35); _rallyHp = Math.Min(_rallyHp, CurrentMaxHp - _hp); }
            if (e.KeyCode == Keys.D2 && HeroProgression.UnlockedShieldSkill && !_hasShield && GameProgress.UseShield()) { ActivateShield(); }
            if (e.KeyCode == Keys.D3 && HeroProgression.UnlockedFortifySkill && GameProgress.UseFortify()) { _fortifyTimer = Math.Max(_fortifyTimer, FortifyDuration); }
            if (e.KeyCode == Keys.F && HeroProgression.UnlockedFireballSkill && GameProgress.UseFireball())
            {
                int dmg = CombatSystem.GetFireballDamage(_fortifyTimer > 0f);
                _playerProjectiles.Add(new Projectile
                {
                    Rect = new RectangleF(_px + (_facing > 0 ? Pw : -14f), _py + 14f, 14f, 14f),
                    Vx = _facing * 9.5f,
                    Life = 2.2f,
                    FromBoss = false,
                    Damage = dmg
                });
                PlaySound(GameAudio.PlayDash);
            }
            if (e.KeyCode == Keys.Space && !_jumpHeld) { _jumpBufferTimer = 0.12f; TryJump(); }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.A || e.KeyCode == Keys.Left) _left = false;
            if (e.KeyCode == Keys.D || e.KeyCode == Keys.Right) _right = false;
            if (e.KeyCode == Keys.W || e.KeyCode == Keys.Up) _up = false;
            if (e.KeyCode == Keys.S || e.KeyCode == Keys.Down) _down = false;
            if (e.KeyCode == Keys.Space) _jumpHeld = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.Black);

            if (_mode == ScreenMode.Menu) DrawMenu(g);
            else if (_mode == ScreenMode.LevelSelect) DrawLevelSelect(g);
            else if (_mode == ScreenMode.Lobby) DrawLobby(g);
            else DrawPlaying(g);
        }

        private void DrawMenu(Graphics g)
        {
            var vp = GetViewportRect(VirtualW, VirtualH);
            float scale = vp.Width / VirtualW;
            var st = g.Save();
            g.TranslateTransform(vp.X, vp.Y); g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.None;
            _bg?.Draw(g, _animTime * 22f, _animTime, VirtualW);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.FillRectangle(_menuVignetteBrush, 0f, 0f, 540f, VirtualH);

            DrawIronWoodPost(g, 38f, 26f, 44f, 560f);
            DrawIronWoodBeam(g, 24f, 50f, 405f, 36f);
            DrawRivet(g, 52f, 61f);
            DrawRivet(g, 52f, 75f);
            DrawRivet(g, 68f, 68f);

            for (int i = 0; i < _menuSigns.Count; i++)
            {
                var s = _menuSigns[i];
                float topY = (i == 0) ? 84f : _menuSigns[i - 1].Rect.Bottom - 6f;
                PointF left = GetRotatedPoint(s, s.Rect.X + s.Rect.Width * 0.5f - 85f, s.Rect.Y + 8f);
                PointF right = GetRotatedPoint(s, s.Rect.X + s.Rect.Width * 0.5f + 85f, s.Rect.Y + 8f);
                if (left.Y > topY) DrawChain(g, 154f, topY, left);
                if (right.Y > topY) DrawChain(g, 324f, topY, right);
            }

            for (int i = 0; i < _menuSigns.Count; i++)
            {
                var s = _menuSigns[i];
                Font f = s.IsTitle ? _menuTitleFont : _menuBtnFont;
                Color tc = s.IsTitle ? Color.FromArgb(255, 218, 166) : (s.Hovered ? Color.FromArgb(100, 255, 225) : Color.FromArgb(230, 218, 195));
                DrawSignBoard(g, s.Rect, s.Text, f, tc, s.Hovered && !s.IsTitle, s.Angle);
            }
            g.Restore(st);
        }

        private void DrawLevelSelect(Graphics g)
        {
            var vp = GetViewportRect(VirtualW, VirtualH);
            float scale = vp.Width / VirtualW;
            var st = g.Save();
            g.TranslateTransform(vp.X, vp.Y); g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.None;
            _bg?.Draw(g, _animTime * 18f, _animTime, VirtualW);
            g.FillRectangle(_overlayBrush, 0f, 0f, VirtualW, VirtualH);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            DrawSignBoard(g, new RectangleF(80f, 24f, VirtualW - 160f, 88f), "ВЫБОР УРОВНЯ", _headerFont, Color.FromArgb(255, 218, 166), false, 0f);

            for (int i = 0; i < _levelTiles.Count; i++)
            {
                var t = _levelTiles[i];
                var r = t.Rect;
                var state = g.Save();
                float cx = r.X + r.Width * 0.5f;
                float cy = r.Y + r.Height * 0.5f;
                g.TranslateTransform(cx, cy);
                g.RotateTransform(t.Tilt);
                g.TranslateTransform(-cx, -cy);

                DrawWoodPanel(g, r, t.Hovered && t.Unlocked, 1f);
                string txt = $"Уровень {t.Level}";
                var sz = g.MeasureString(txt, _tileTitleFont);

                using (var br = new SolidBrush(t.Unlocked ? (t.Hovered ? Color.FromArgb(100, 255, 225) : Color.FromArgb(230, 218, 195)) : Color.Gray))
                    g.DrawString(txt, _tileTitleFont, br, r.X + (r.Width - sz.Width) * 0.5f, r.Y + 22f);

                string info = t.Unlocked ? (t.Completed ? $"ПРОЙДЕН  ★{t.Stars}" : "ОТКРЫТ") : "ЗАКРЫТ";
                var isz = g.MeasureString(info, _tileInfoFont);
                using (var br = new SolidBrush(t.Completed ? Color.Gold : Color.FromArgb(200, 195, 185)))
                    g.DrawString(info, _tileInfoFont, br, r.X + (r.Width - isz.Width) * 0.5f, r.Y + 62f);
                g.Restore(state);
            }

            for (int i = 0; i < _levelActions.Count; i++)
            {
                var a = _levelActions[i];
                DrawSignBoard(g, a.Rect, a.Text, _btnFont, a.Hovered ? Color.FromArgb(100, 255, 225) : a.TextColor, a.Hovered, 0f);
            }
            g.Restore(st);
        }

        private void DrawLobby(Graphics g)
        {
            var vp = GetViewportRect(LobbyPixelW, LobbyPixelH);
            float sx = _shakeTimer > 0f ? (float)(_rng.NextDouble() * 2 - 1) * _shakeMagnitude * 0.4f : 0f;
            float sy = _shakeTimer > 0f ? (float)(_rng.NextDouble() * 2 - 1) * _shakeMagnitude * 0.4f : 0f;
            var shakenVp = new RectangleF(vp.X + sx, vp.Y + sy, vp.Width, vp.Height);

            _lobbyRenderer.Draw(
                g,
                shakenVp,
                _px,
                _py,
                _vx,
                _vy,
                _facing,
                _lobbyFacingY,
                _animTime,
                _lobbyInteractId,
                _lobbyDummyHits,
                _lobbyDummyHurtTimer,
                _attackTimer > 0f,
                GameProgress.UnlockedLevel,
                MaxLevels,
                GameProgress.Coins,
                _lobbyPrompt);

            float scale = vp.Width / LobbyPixelW;
            var st = g.Save();
            g.TranslateTransform(vp.X + sx, vp.Y + sy);
            g.ScaleTransform(scale, scale);
            using (var br = new SolidBrush(Color.FromArgb(135, 110, 62, 34)))
                g.FillRectangle(br, _tavernZone);
            g.DrawRectangle(Pens.Gold, _tavernZone.X, _tavernZone.Y, _tavernZone.Width, _tavernZone.Height);
            g.DrawString("ТАВЕРНА", SystemFonts.DefaultFont, Brushes.Gold, _tavernZone.X + 4f, _tavernZone.Y - 14f);
            g.Restore(st);
        }

        private void DrawPlaying(Graphics g)
        {
            var vp = GetViewportRect(GameVirtualW, GameVirtualH);
            float scale = vp.Width / GameVirtualW;
            var root = g.Save();
            g.TranslateTransform(vp.X, vp.Y); g.ScaleTransform(scale, scale);
            g.IntersectClip(new RectangleF(0f, 0f, GameVirtualW, GameVirtualH));

            g.SmoothingMode = SmoothingMode.None;
            _bg?.Draw(g, _cameraX, _animTime, GameVirtualW);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float sx = _shakeTimer > 0f ? (float)(_rng.NextDouble() * 2 - 1) * _shakeMagnitude : 0f;
            float sy = _shakeTimer > 0f ? (float)(_rng.NextDouble() * 2 - 1) * _shakeMagnitude : 0f;
            var world = g.Save();
            g.TranslateTransform(-_cameraX + sx, sy - _cameraY);

            float vl = _cameraX - 90f, vr = _cameraX + GameVirtualW + 90f;

            foreach (var prop in _level.Props)
            {
                if (prop.Rect.Right < vl || prop.Rect.Left > vr) continue;
                if (prop.Kind == PropKind.Tree)
                {
                    float trunkW = prop.Rect.Width * 0.26f;
                    float trunkX = prop.Rect.X + (prop.Rect.Width - trunkW) * 0.5f;
                    g.FillRectangle(Brushes.Black, trunkX, prop.Rect.Bottom - prop.Rect.Height * 0.52f, trunkW, prop.Rect.Height * 0.52f);
                    g.FillEllipse(Brushes.DarkSlateGray, prop.Rect.X, prop.Rect.Y, prop.Rect.Width, prop.Rect.Height * 0.62f);
                }
                else if (prop.Kind == PropKind.Pillar)
                {
                    g.FillRectangle(Brushes.Black, prop.Rect.X + 8f, prop.Rect.Y, prop.Rect.Width - 16f, prop.Rect.Height);
                    g.FillRectangle(Brushes.DimGray, prop.Rect.X, prop.Rect.Y, prop.Rect.Width, 14f);
                }
                else
                {
                    g.DrawArc(Pens.MediumPurple, prop.Rect.X, prop.Rect.Y, prop.Rect.Width, prop.Rect.Height * 1.4f, 180f, 180f);
                }
            }

            foreach (var p in _level.Platforms)
            {
                if (p.Right < vl || p.Left > vr) continue;
                CastleTileRenderer.DrawBrickRect(g, p, topMoss: true);
            }

            foreach (var obs in _level.Obstacles)
            {
                if (obs.Rect.Right < vl || obs.Rect.Left > vr) continue;
                CastleTileRenderer.DrawBrickRect(g, obs.Rect, topMoss: obs.Kind == ObstacleKind.Tree);
            }

            foreach (var cp in _level.CrumblePlatforms)
            {
                if (cp.Broken || cp.Rect.Right < vl || cp.Rect.Left > vr) continue;
                CastleTileRenderer.DrawWoodBridge(g, cp.Rect);
            }

            foreach (var mp in _level.MovingPlatforms)
            {
                if (mp.Rect.Right < vl || mp.Rect.Left > vr) continue;
                CastleTileRenderer.DrawWoodBridge(g, mp.Rect);
            }

            foreach (var sp in _level.Springs)
            {
                if (sp.Rect.Right < vl || sp.Rect.Left > vr) continue;
                g.FillRectangle(Brushes.MediumSeaGreen, sp.Rect);
            }

            foreach (var cp in _level.Checkpoints)
            {
                if (cp.FlagRect.Right < vl || cp.FlagRect.Left > vr) continue;
                g.FillRectangle(_hudTextBrush, cp.FlagRect.X, cp.FlagRect.Y, 6f, cp.FlagRect.Height);
                g.FillRectangle(cp.Activated ? Brushes.Turquoise : Brushes.Orange, cp.FlagRect.X + 6f, cp.FlagRect.Y, 26f, 20f);
            }

            foreach (var qb in _level.QuestionBlocks)
            {
                if (qb.Rect.Right < vl || qb.Rect.Left > vr) continue;
                var r = new RectangleF(qb.Rect.X, qb.Rect.Y - qb.BumpOffset, qb.Rect.Width, qb.Rect.Height);
                g.FillRectangle(qb.Used ? Brushes.DimGray : Brushes.Goldenrod, r);
                g.DrawRectangle(_qBorderPen, r.X, r.Y, r.Width, r.Height);
            }

            foreach (var h in _level.Hazards)
            {
                if (h.Right < vl || h.Left > vr) continue;
                CastleTileRenderer.DrawSpikes(g, h);
            }

            foreach (var c in _level.Coins)
            {
                if (c.Collected || c.Rect.Right < vl || c.Rect.Left > vr) continue;
                CastleTileRenderer.DrawGlowingOrb(g, c.Rect, c.Secret ? Color.Magenta : Color.Gold, _animTime);
            }

            foreach (var pu in _level.PowerUps)
            {
                if (pu.Collected || pu.Rect.Right < vl || pu.Rect.Left > vr) continue;
                CastleTileRenderer.DrawGlowingOrb(g, pu.Rect, pu.Type == PowerUpType.Star ? Color.Yellow : Color.Cyan, _animTime);
            }

            if (!_level.HasBoss)
            {
                DrawPortal(g, _level.Goal);
            }

            foreach (var en in _level.Enemies)
            {
                if (!en.Alive || en.Rect.Right < vl || en.Rect.Left > vr) continue;
                if (en.Flyer)
                {
                    float wing = (float)Math.Sin(_animTime * 22f + en.FlyPhase) * 8f;
                    g.FillEllipse(en.HurtTimer > 0f ? Brushes.White : Brushes.Gold, en.Rect);
                    g.FillEllipse(Brushes.White, en.Rect.X - 8f, en.Rect.Y + 4f + wing, 14f, 12f);
                    g.FillEllipse(Brushes.White, en.Rect.Right - 6f, en.Rect.Y + 4f - wing, 14f, 12f);
                }
                else
                {
                    Brush eb = en.HurtTimer > 0f ? Brushes.White : (en.Shooter ? Brushes.DarkViolet : Brushes.Crimson);
                    g.FillRectangle(eb, en.Rect);
                    if (en.Aggroed) g.DrawRectangle(Pens.Orange, en.Rect.X - 2f, en.Rect.Y - 2f, en.Rect.Width + 4f, en.Rect.Height + 4f);
                }

                float ratio = Math.Max(0f, (float)en.Hp / Math.Max(1, en.MaxHp));
                g.FillRectangle(Brushes.Black, en.Rect.X, en.Rect.Y - 10f, en.Rect.Width, 5f);
                g.FillRectangle(en.Aggroed ? Brushes.OrangeRed : Brushes.LimeGreen, en.Rect.X, en.Rect.Y - 10f, en.Rect.Width * ratio, 5f);

                if (en.IsWindingUp)
                {
                    using (var warnPen = new Pen(Color.Yellow, 2.5f))
                        g.DrawRectangle(warnPen, en.Rect.X - 3f, en.Rect.Y - 3f, en.Rect.Width + 6f, en.Rect.Height + 6f);
                    g.DrawString("!", SystemFonts.DefaultFont, Brushes.Yellow, en.Rect.X + en.Rect.Width * 0.5f - 4f, en.Rect.Y - 24f);
                }
            }

            if (_level.HasBoss && _level.BossHp > 0)
            {
                g.FillRectangle(_level.BossHurtTimer > 0f ? Brushes.White : Brushes.Maroon, _level.BossRect);
                g.DrawRectangle(Pens.Gold, _level.BossRect.X, _level.BossRect.Y, _level.BossRect.Width, _level.BossRect.Height);
            }

            foreach (var pj in _projectiles) g.FillEllipse(pj.FromBoss ? Brushes.OrangeRed : Brushes.Yellow, pj.Rect);
            foreach (var pp in _playerProjectiles) g.FillEllipse(Brushes.Orange, pp.Rect);

            if (!(_invulnTimer > 0f && ((int)(_invulnTimer * 16f) % 2 == 0)))
            {
                Color accent = _fortifyTimer > 0f ? Color.LimeGreen : (_hasShield ? Color.Cyan : (_starTimer > 0f ? Color.Gold : (_dashTimer > 0f ? Color.Aqua : Color.Turquoise)));
                HeroRenderer.Draw(g, _px, _py, _facing, _vx, _vy, _onGround, _dashTimer > 0f, _wallSlideSide != 0, _animTime, accent);
                if (_hasShield) g.DrawEllipse(_shieldPen, _px - 6f, _py - 6f, Pw + 12f, Ph + 12f);
                if (_fortifyTimer > 0f) g.DrawRectangle(_fortifyPen, _px - 3f, _py - 3f, Pw + 6f, Ph + 6f);
            }

            DrawMeleeSlash(g);

            foreach (var pt in _particles) { _particleBrush.Color = pt.Color; g.FillRectangle(_particleBrush, pt.X, pt.Y, pt.Size, pt.Size); }
            g.Restore(world);

            int maxHpNow = CurrentMaxHp;
            float hpRatio = Math.Max(0f, Math.Min(1f, (float)_hp / maxHpNow));
            float rallyRatio = Math.Max(0f, Math.Min(1f - hpRatio, (float)_rallyHp / maxHpNow));
            g.FillRectangle(Brushes.Black, 14f, 22f, 160f, 22f);
            if (rallyRatio > 0f) g.FillRectangle(Brushes.Gold, 14f + 160f * hpRatio, 22f, 160f * rallyRatio, 22f);
            g.FillRectangle(Brushes.Crimson, 14f, 22f, 160f * hpRatio, 22f);
            g.DrawRectangle(Pens.White, 14f, 22f, 160f, 22f);
            g.DrawString($"HP {_hp}/{maxHpNow}", _smallFont, _hudTextBrush, 22f, 23f);

            g.DrawString($"L{_currentLevel}/{MaxLevels}  Очки: {_score}  Монеты: {GameProgress.Coins}  Броня:-{GameProgress.ArmorRank * 12}%", _hudFont, _hudTextBrush, 184f, 22f);
            g.DrawString(
                $"[J/X/LMB] Attack  [E] Dash  [1] Heal x{GameProgress.ExtraHearts}  [2] Shield x{GameProgress.ShieldCharges}  [3] Fortify x{GameProgress.FortifyCharges}  [F] Fire x{GameProgress.FireballCharges}",
                _smallFont, Brushes.Gold, 14f, 50f);

            float xpW = 240f, xpH = 12f, xpX = 14f, xpY = 70f;
            float xpRatio = HeroProgression.Level >= HeroProgression.MaxHeroLevel
                ? 1f
                : Math.Max(0f, Math.Min(1f, (float)HeroProgression.Xp / Math.Max(1, HeroProgression.XpToNextLevel)));
            g.FillRectangle(Brushes.Black, xpX, xpY, xpW, xpH);
            g.FillRectangle(HeroProgression.Level >= HeroProgression.MaxHeroLevel ? Brushes.Gold : Brushes.DodgerBlue, xpX, xpY, xpW * xpRatio, xpH);
            g.DrawRectangle(Pens.White, xpX, xpY, xpW, xpH);
            string xpLabel = HeroProgression.Level >= HeroProgression.MaxHeroLevel
                ? $"LVL {HeroProgression.Level} MAX"
                : $"LVL {HeroProgression.Level}  XP {HeroProgression.Xp}/{HeroProgression.XpToNextLevel}";
            g.DrawString(xpLabel, _smallFont, _hudTextBrush, xpX + 248f, xpY - 2f);

            if (_level.HasBoss && _level.BossHp > 0)
            {
                float bRatio = Math.Max(0f, (float)_level.BossHp / Math.Max(1, _level.BossMaxHp));
                g.FillRectangle(Brushes.DarkSlateGray, 200f, 92f, 400f, 14f);
                g.FillRectangle(Brushes.Crimson, 200f, 92f, 400f * bRatio, 14f);
                g.DrawString($"БОСС: {_level.BossHp}/{_level.BossMaxHp}", _smallFont, Brushes.Gold, 352f, 91f);
            }

            if (_paused && !_gameOver && !_won)
            {
                g.FillRectangle(_overlayBrush, 0, 0, GameVirtualW, GameVirtualH);
                var modal = new RectangleF(200f, 108f, 400f, 396f);
                DrawWoodPanel(g, modal, false, 1f);

                string heading = "ПАУЗА";
                var hsz = g.MeasureString(heading, _titleFont);
                using (var br = new SolidBrush(Color.FromArgb(255, 218, 166)))
                    g.DrawString(heading, _titleFont, br, (GameVirtualW - hsz.Width) * 0.5f, 138f);

                for (int i = 0; i < _pauseButtons.Count; i++)
                {
                    var b = _pauseButtons[i];
                    Color tc = b.Hovered ? Color.FromArgb(100, 255, 225) : Color.FromArgb(230, 218, 195);
                    DrawSignBoard(g, b.Rect, b.Text, _btnFont, tc, b.Hovered, 0f);
                }
            }
            else if (_gameOver || _won)
            {
                g.FillRectangle(_overlayBrush, 0, 0, GameVirtualW, GameVirtualH);
                var modal = new RectangleF(200f, 108f, 400f, 404f);
                DrawWoodPanel(g, modal, false, 1f);

                string heading = _won
                    ? (_campaignFinished ? "ИГРА ПРОЙДЕНА!" : $"УРОВЕНЬ {_currentLevel} ПРОЙДЕН!")
                    : "GAME OVER";
                var hsz = g.MeasureString(heading, _titleFont);
                using (var br = new SolidBrush(_won ? Color.FromArgb(120, 255, 165) : Color.FromArgb(255, 218, 110)))
                    g.DrawString(heading, _titleFont, br, (GameVirtualW - hsz.Width) * 0.5f, 136f);

                string sub = $"Очки: {_score}   Монеты: {GameProgress.Coins}";
                var ssz = g.MeasureString(sub, _smallFont);
                g.DrawString(sub, _smallFont, _hudTextBrush, (GameVirtualW - ssz.Width) * 0.5f, 182f);

                for (int i = 0; i < _endButtons.Count; i++)
                {
                    if (!IsEndButtonVisible(i)) continue;
                    var b = _endButtons[i];
                    Color tc = b.Hovered ? Color.FromArgb(100, 255, 225) : Color.FromArgb(230, 218, 195);
                    DrawSignBoard(g, b.Rect, b.Text, _btnFont, tc, b.Hovered, 0f);
                }
            }

            g.Restore(root);
        }

        private bool PortalOpen()
        {
            int alive = 0;
            foreach (var en in _level.Enemies) if (en.Alive) alive++;
            return alive <= _level.Enemies.Count / 5;
        }

        private void DrawPortal(Graphics g, RectangleF goal)
        {
            Color color = PortalOpen() ? Color.Turquoise : Color.Crimson;
            float pulse = (float)Math.Sin(_animTime * 5f) * 3f;
            var r = RectangleF.Inflate(goal, 10f + pulse, pulse);

            using (var glow = new SolidBrush(Color.FromArgb(90, color)))
            using (var ring = new Pen(color, 5f))
            using (var swirl = new Pen(Color.White, 2f))
            {
                g.FillEllipse(glow, r);
                g.DrawEllipse(ring, r);
                var inner = RectangleF.Inflate(r, -12f, -20f);
                g.DrawArc(swirl, inner, _animTime * 220f, 120f);
                g.DrawArc(swirl, inner, _animTime * 220f + 180f, 120f);
            }
        }

        private void DrawMeleeSlash(Graphics g)
        {
            if (_attackTimer <= 0f) return;

            float t = 1f - Math.Max(0f, Math.Min(1f, _attackTimer / AttackDuration));
            float dir = _facing >= 0 ? 1f : -1f;
            float cx = _px + Pw * 0.5f + dir * (22f + t * 8f);
            float cy = _py + Ph * 0.48f;

            bool parry = _parryWindowTimer > 0f;
            Color outerColor = parry ? Color.Cyan : (_fortifyTimer > 0f ? Color.LimeGreen : Color.FromArgb(255, 220, 120));
            Color coreColor = parry ? Color.White : Color.FromArgb(255, 248, 232);

            float alpha = (float)Math.Sin(t * Math.PI);
            int outerAlpha = Math.Max(20, Math.Min(230, (int)(alpha * 220f)));
            int coreAlpha = Math.Max(30, Math.Min(255, (int)(alpha * 255f)));

            float radiusX = 48f + t * 14f;
            float radiusY = 34f + t * 8f;
            float startDeg = dir > 0 ? -78f + t * 24f : 102f - t * 24f;
            float sweepDeg = 132f;

            var state = g.Save();
            g.TranslateTransform(cx - dir * 18f, cy);
            g.ScaleTransform(dir, 1f);

            using (var path = new GraphicsPath())
            {
                RectangleF outer = new RectangleF(-radiusX * 0.45f, -radiusY, radiusX * 1.45f, radiusY * 2f);
                RectangleF inner = new RectangleF(radiusX * 0.08f, -radiusY * 0.72f, radiusX * 0.92f, radiusY * 1.44f);

                path.AddArc(outer, startDeg, sweepDeg);
                path.AddArc(inner, startDeg + sweepDeg, -sweepDeg);
                path.CloseFigure();

                using (var glowBrush = new SolidBrush(Color.FromArgb((int)(outerAlpha * 0.42f), outerColor)))
                using (var coreBrush = new SolidBrush(Color.FromArgb(coreAlpha, coreColor)))
                using (var edgePen = new Pen(Color.FromArgb(outerAlpha, outerColor), 3.2f - t * 1.4f))
                {
                    g.FillPath(glowBrush, path);
                    g.FillPath(coreBrush, path);
                    g.DrawPath(edgePen, path);
                }
            }

            float lineLen = 34f * (1f - t * 0.45f);
            using (var streakPen = new Pen(Color.FromArgb(coreAlpha, coreColor), 3f))
                g.DrawLine(streakPen, 8f, -2f, 8f + lineLen, 2f);

            g.Restore(state);
        }

        private PointF GetRotatedPoint(MenuSign s, float x, float y)
        {
            float cx = s.Rect.X + s.Rect.Width * 0.5f;
            float cy = s.Rect.Y + 8f;
            double angle = s.Angle * Math.PI / 180.0;
            float dx = x - cx;
            float dy = y - cy;
            float rx = (float)(dx * Math.Cos(angle) - dy * Math.Sin(angle));
            float ry = (float)(dx * Math.Sin(angle) + dy * Math.Cos(angle));
            return new PointF(cx + rx, cy + ry);
        }

        private void DrawIronWoodPost(Graphics g, float x, float y, float w, float h)
        {
            var r = new RectangleF(x, y, w, h);
            using (var br = new LinearGradientBrush(r, _woodTop, _woodBot, 0f))
            using (var pen = new Pen(_woodBorder, 3f))
            {
                g.FillRectangle(br, r);
                g.DrawRectangle(pen, x, y, w, h);
            }
            using (var gp = new Pen(_woodGrain, 2f))
            {
                g.DrawLine(gp, x + 12f, y + 18f, x + 10f, y + h - 22f);
                g.DrawLine(gp, x + 28f, y + 40f, x + 31f, y + h - 28f);
            }
            DrawIronBand(g, x - 2f, y + 190f, w + 4f, 10f, 1f);
            DrawIronBand(g, x - 2f, y + 410f, w + 4f, 10f, 1f);
        }

        private void DrawIronWoodBeam(Graphics g, float x, float y, float w, float h)
        {
            var r = new RectangleF(x, y, w, h);
            using (var br = new LinearGradientBrush(r, _woodTop, _woodBot, 90f))
            using (var pen = new Pen(_woodBorder, 3f))
            {
                g.FillRectangle(br, r);
                g.DrawRectangle(pen, x, y, w, h);
            }
            using (var gp = new Pen(_woodGrain, 2f))
            {
                g.DrawLine(gp, x + 18f, y + 12f, x + w - 20f, y + 11f);
                g.DrawLine(gp, x + 40f, y + 25f, x + w - 35f, y + 26f);
            }
            DrawIronBand(g, x + w - 16f, y - 2f, 16f, h + 4f, 1f);
        }

        private void DrawIronBand(Graphics g, float x, float y, float w, float h, float alpha)
        {
            var r = new RectangleF(x, y, w, h);
            using (var br = new LinearGradientBrush(r, WithAlpha(_ironLight, alpha), WithAlpha(_ironDark, alpha), 90f))
            using (var pen = new Pen(WithAlpha(_woodBorder, alpha), 2f))
            {
                g.FillRectangle(br, r);
                g.DrawRectangle(pen, x, y, w, h);
            }
        }

        private void DrawRivet(Graphics g, float cx, float cy)
        {
            using (var shadow = new SolidBrush(Color.FromArgb(180, 0, 0, 0)))
                g.FillEllipse(shadow, cx - 4f, cy - 3f, 10f, 10f);
            var r = new RectangleF(cx - 4.5f, cy - 4.5f, 9f, 9f);
            using (var br = new LinearGradientBrush(r, Color.FromArgb(205, 210, 205), Color.FromArgb(50, 55, 60), 90f))
            using (var pen = new Pen(_woodBorder, 1.3f))
            {
                g.FillEllipse(br, r);
                g.DrawEllipse(pen, r);
            }
        }

        private void DrawChain(Graphics g, float cx, float y1, PointF end)
        {
            float distance = end.Y - y1;
            if (distance <= 0f) return;
            int count = Math.Max(1, (int)(distance / 9f));
            using (var dark = new Pen(Color.FromArgb(15, 12, 15), 4f))
            using (var light = new Pen(Color.FromArgb(155, 165, 170), 2f))
            using (var shine = new Pen(Color.FromArgb(100, 230, 235, 235), 1f))
            {
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / count;
                    float x = cx + (end.X - cx) * t;
                    float y = y1 + (end.Y - y1) * t;
                    var link = new RectangleF(x - 4f, y, 8f, 10f);
                    g.DrawEllipse(dark, link);
                    g.DrawEllipse(light, link);
                    g.DrawArc(shine, link.X + 1f, link.Y + 1f, link.Width - 2f, link.Height - 2f, 190f, 130f);
                }
            }
        }

        private void DrawWoodPanel(Graphics g, RectangleF r, bool hovered, float alpha)
        {
            float x = r.X, y = r.Y, w = r.Width, h = r.Height;
            if (hovered)
            {
                using (var glow = new Pen(WithAlpha(Color.FromArgb(75, _accentGlow), alpha), 10f))
                    g.DrawRectangle(glow, x - 3f, y - 3f, w + 6f, h + 6f);
            }
            using (var shadow = new SolidBrush(WithAlpha(Color.FromArgb(150, 0, 0, 0), alpha)))
                g.FillRectangle(shadow, x + 8f, y + 10f, w, h);

            Color top = hovered ? _woodHoverTop : _woodTop;
            using (var wood = new LinearGradientBrush(r, WithAlpha(top, alpha), WithAlpha(_woodBot, alpha), 90f))
                g.FillRectangle(wood, r);

            Color borderCol = hovered ? _accentGlow : Color.FromArgb(15, 10, 10);
            using (var border = new Pen(WithAlpha(borderCol, alpha), 3.5f))
                g.DrawRectangle(border, x, y, w, h);
            using (var inner = new Pen(WithAlpha(Color.FromArgb(130, 125, 85, 58), alpha), 1.5f))
                g.DrawRectangle(inner, x + 5f, y + 5f, w - 10f, h - 10f);

            float plankH = h / 3f;
            for (int i = 0; i < 3; i++)
            {
                float py = y + i * plankH;
                var plank = new RectangleF(x + 5f, py + 2f, w - 10f, plankH - 2f);
                using (var plankBr = new LinearGradientBrush(plank, WithAlpha(Color.FromArgb(85 - i * 8, 60 - i * 5, 43 - i * 3), alpha), WithAlpha(Color.FromArgb(35, 25, 22), alpha), 90f))
                    g.FillRectangle(plankBr, plank);
                using (var line = new Pen(WithAlpha(Color.FromArgb(90, 10, 8, 7), alpha), 1f))
                    g.DrawLine(line, x + 8f, py + plankH, x + w - 8f, py + plankH);
            }

            float bandW = Math.Min(18f, w * 0.14f);
            float bandH = Math.Min(7f, h * 0.18f);
            DrawIronBand(g, x + 5f, y + 5f, bandW, bandH, alpha);
            DrawIronBand(g, x + w - 5f - bandW, y + 5f, bandW, bandH, alpha);
            DrawIronBand(g, x + 5f, y + h - 5f - bandH, bandW, bandH, alpha);
            DrawIronBand(g, x + w - 5f - bandW, y + h - 5f - bandH, bandW, bandH, alpha);

            DrawRivet(g, x + 14f, y + 14f);
            DrawRivet(g, x + w - 14f, y + 14f);
            DrawRivet(g, x + 14f, y + h - 14f);
            DrawRivet(g, x + w - 14f, y + h - 14f);
        }

        private void DrawSignBoard(Graphics g, RectangleF r, string text, Font font, Color textColor, bool hovered, float angle)
        {
            var state = g.Save();
            float cx = r.X + r.Width * 0.5f;
            float cy = r.Y + 8f;
            if (Math.Abs(angle) > 0.01f)
            {
                g.TranslateTransform(cx, cy);
                g.RotateTransform(angle);
                g.TranslateTransform(-cx, -cy);
            }

            DrawWoodPanel(g, r, hovered, 1f);

            SizeF ts = g.MeasureString(text, font);
            float tx = r.X + (r.Width - ts.Width) * 0.5f;
            float ty = r.Y + (r.Height - ts.Height) * 0.5f;

            using (var textShadow = new SolidBrush(Color.FromArgb(220, 0, 0, 0)))
                g.DrawString(text, font, textShadow, tx + 3f, ty + 3f);
            using (var br = new SolidBrush(textColor))
                g.DrawString(text, font, br, tx, ty);

            g.Restore(state);
        }

        private static Color WithAlpha(Color c, float alpha)
        {
            int a = Math.Max(0, Math.Min(255, (int)(c.A * alpha)));
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop(); _timer.Dispose(); _sw.Stop(); _bg?.Dispose(); _lobbyRenderer.Dispose();
            _menuTitleFont.Dispose(); _menuBtnFont.Dispose(); _headerFont.Dispose(); _tileTitleFont.Dispose();
            _tileInfoFont.Dispose(); _btnFont.Dispose(); _hudFont.Dispose(); _smallFont.Dispose(); _titleFont.Dispose();
            _shieldPen.Dispose(); _fortifyPen.Dispose(); _qBorderPen.Dispose(); _slashPen.Dispose();
            _overlayBrush.Dispose(); _hudTextBrush.Dispose(); _disabledTextBrush.Dispose(); _particleBrush.Dispose();
            _menuVignetteBrush.Dispose();
            base.OnFormClosed(e);
        }
    }
}
