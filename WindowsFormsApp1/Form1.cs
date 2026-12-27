using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class Form1 : Form
    {
        private const int TargetFps = 60;

        private struct Enemy
        {
            public RectangleF Rect;
            public float SpeedX;
            public float MinX;
            public float MaxX;
            public bool Alive;
            public bool Hopper;
            public float HopTimer;
        }

        private struct Coin
        {
            public RectangleF Rect;
            public bool Collected;
        }

        private enum PowerUpType
        {
            Star,
            Shield
        }

        private struct PowerUp
        {
            public RectangleF Rect;
            public PowerUpType Type;
            public bool Collected;
        }

        private struct MovingPlatform
        {
            public RectangleF Rect;
            public float BaseX;
            public float BaseY;
            public float RangeX;
            public float RangeY;
            public float Speed;
            public float Phase;
            public float Dx;
            public float Dy;
        }

        private struct SpringPad
        {
            public RectangleF Rect;
            public float BounceVy;
        }

        private struct Checkpoint
        {
            public RectangleF FlagRect;
            public float SpawnX;
            public float SpawnY;
            public bool Activated;
        }

        private struct QuestionBlock
        {
            public RectangleF Rect;
            public PowerUpType? Reward;
            public bool Used;
            public float BumpOffset;
        }

        private struct Particle
        {
            public float X, Y, Vx, Vy, Size, Life, MaxLife;
            public Color Color;
        }

        private readonly Timer _timer;
        private readonly Stopwatch _stopwatch = new Stopwatch();
        private readonly Random _rng = new Random();
        private double _lastFrameSeconds;

        // Игрок
        private float _px, _py, _vx, _vy;
        private const float Pw = 34f, Ph = 42f;
        private bool _onGround;
        private int _facing = 1;

        // Coyote time & jump buffer
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private const float CoyoteDuration = 0.11f;
        private const float JumpBufferDuration = 0.12f;

        // Отскок от стен
        private int _wallSlideSide;
        private int _lastWallSide;
        private float _wallJumpLockTimer;

        // Управление и камера
        private bool _left, _right, _jumpHeld;
        private float _cameraX;
        private float _shakeTimer;
        private float _shakeMagnitude;

        // Мир и состояние
        private readonly List<RectangleF> _platforms = new List<RectangleF>();
        private readonly List<MovingPlatform> _movingPlatforms = new List<MovingPlatform>();
        private readonly List<SpringPad> _springs = new List<SpringPad>();
        private readonly List<Checkpoint> _checkpoints = new List<Checkpoint>();
        private readonly List<QuestionBlock> _qBlocks = new List<QuestionBlock>();
        private readonly List<RectangleF> _hazards = new List<RectangleF>();
        private readonly List<Enemy> _enemies = new List<Enemy>();
        private readonly List<Coin> _coins = new List<Coin>();
        private readonly List<PowerUp> _powerUps = new List<PowerUp>();
        private readonly List<Particle> _particles = new List<Particle>();
        private RectangleF _goal;

        private float _respawnX = 80f;
        private float _respawnY = 420f;

        private int _score;
        private int _bestScore;
        private int _unlockedLevel = 1;
        private int _lives = 3;
        private float _invulnTimer;
        private const float InvulnDuration = 1.5f;

        // Бафы
        private float _starTimer;
        private const float StarDuration = 6.0f;
        private bool _hasShield;

        private bool _paused;
        private bool _gameOver;
        private bool _won;
        private int _currentLevel = 1;

        // Кэшированные ресурсы GDI+
        private readonly Font _hudFont = new Font("Consolas", 15f, FontStyle.Bold);
        private readonly Font _pauseTitleFont = new Font("Consolas", 28f, FontStyle.Bold);
        private readonly Font _pauseHintFont = new Font("Consolas", 15f, FontStyle.Bold);
        private readonly Pen _starPen = new Pen(Color.OrangeRed, 2f);
        private readonly Pen _shieldPen = new Pen(Color.Cyan, 3f);
        private readonly Pen _qBorderPen = new Pen(Color.SaddleBrown, 2f);
        private readonly SolidBrush _pauseOverlayBrush = new SolidBrush(Color.FromArgb(165, Color.Black));
        private readonly SolidBrush _hillBackBrush = new SolidBrush(Color.FromArgb(110, 175, 225));
        private readonly SolidBrush _hillFrontBrush = new SolidBrush(Color.FromArgb(80, 150, 115));
        private readonly SolidBrush _particleBrush = new SolidBrush(Color.White);
        private Bitmap _bgCache;

        // FPS
        private int _frames;
        private double _fpsTimer;
        private int _fps;
        private string _lastHudText = "";

        private static string ProgressFilePath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mario_progress.txt");

        public Form1(int level = 1)
        {
            InitializeComponent();
            DoubleBuffered = true;
            KeyPreview = true;
            ClientSize = new Size(800, 600);

            BuildBackgroundCache();
            LoadProgress();
            _currentLevel = Math.Max(1, level);
            ResetLevel(_currentLevel);

            _stopwatch.Start();
            _lastFrameSeconds = _stopwatch.Elapsed.TotalSeconds;

            _timer = new Timer();
            _timer.Interval = 1;
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        private void BuildBackgroundCache()
        {
            _bgCache?.Dispose();
            _bgCache = new Bitmap(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height));
            using (var g = Graphics.FromImage(_bgCache))
            {
                g.SmoothingMode = SmoothingMode.None;
                g.Clear(Color.CornflowerBlue);
                g.FillRectangle(_hillBackBrush, 0, 390, _bgCache.Width, 130);
                g.FillRectangle(_hillFrontBrush, 0, 465, _bgCache.Width, 135);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (IsHandleCreated && ClientSize.Width > 0 && ClientSize.Height > 0)
                BuildBackgroundCache();
        }

        private void LoadProgress()
        {
            try
            {
                if (!File.Exists(ProgressFilePath)) return;
                string[] lines = File.ReadAllLines(ProgressFilePath);
                if (lines.Length >= 1 && int.TryParse(lines[0], out int best))
                    _bestScore = Math.Max(0, best);
                if (lines.Length >= 2 && int.TryParse(lines[1], out int unlocked))
                    _unlockedLevel = Math.Max(1, Math.Min(3, unlocked));
            }
            catch { }
        }

        private void SaveProgress()
        {
            try
            {
                File.WriteAllLines(ProgressFilePath, new[]
                {
                    _bestScore.ToString(),
                    _unlockedLevel.ToString()
                });
            }
            catch { }
        }

        private void SpawnParticles(float x, float y, Color color, int count, float speed = 4.0f)
        {
            int maxToAdd = Math.Min(count, Math.Max(0, 60 - _particles.Count));
            for (int i = 0; i < maxToAdd; i++)
            {
                double angle = _rng.NextDouble() * Math.PI * 2.0;
                double spd = 0.8 + _rng.NextDouble() * speed;
                _particles.Add(new Particle
                {
                    X = x,
                    Y = y,
                    Vx = (float)(Math.Cos(angle) * spd),
                    Vy = (float)(Math.Sin(angle) * spd) - 1.2f,
                    Size = 4f + (float)(_rng.NextDouble() * 4f),
                    Life = 0.25f + (float)(_rng.NextDouble() * 0.25f),
                    MaxLife = 0.5f,
                    Color = color
                });
            }
        }

        private void ResetLevel(int level)
        {
            _currentLevel = Math.Max(1, Math.Min(3, level));
            Text = $"Mini Mario — Уровень {_currentLevel} | Рекорд: {_bestScore} | FPS: {_fps}";

            _respawnX = 80f;
            _respawnY = 420f;
            _px = _respawnX;
            _py = _respawnY;
            _vx = 0f;
            _vy = 0f;
            _onGround = false;
            _facing = 1;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _wallSlideSide = 0;
            _lastWallSide = 0;
            _wallJumpLockTimer = 0f;
            _cameraX = 0f;
            _shakeTimer = 0f;
            _shakeMagnitude = 0f;

            _score = 0;
            _lives = 3;
            _invulnTimer = 0f;
            _starTimer = 0f;
            _hasShield = false;
            _paused = false;
            _gameOver = false;
            _won = false;

            _platforms.Clear();
            _movingPlatforms.Clear();
            _springs.Clear();
            _checkpoints.Clear();
            _qBlocks.Clear();
            _hazards.Clear();
            _coins.Clear();
            _enemies.Clear();
            _powerUps.Clear();
            _particles.Clear();

            if (_currentLevel == 1)
            {
                _platforms.Add(new RectangleF(0, 520, 900, 80));
                _platforms.Add(new RectangleF(1020, 520, 900, 80));
                _platforms.Add(new RectangleF(2040, 520, 1200, 80));

                _platforms.Add(new RectangleF(620, 260, 36, 260));
                _platforms.Add(new RectangleF(760, 340, 36, 180));
                _platforms.Add(new RectangleF(260, 420, 150, 26));
                _platforms.Add(new RectangleF(480, 340, 140, 26));
                _platforms.Add(new RectangleF(796, 410, 104, 26));
                _platforms.Add(new RectangleF(1160, 430, 180, 26));
                _platforms.Add(new RectangleF(1420, 350, 180, 26));
                _platforms.Add(new RectangleF(2220, 420, 190, 26));

                _movingPlatforms.Add(new MovingPlatform
                {
                    Rect = new RectangleF(1700, 420, 130, 22),
                    BaseX = 1700,
                    BaseY = 420,
                    RangeX = 140,
                    RangeY = 0,
                    Speed = 1.6f
                });

                _springs.Add(new SpringPad { Rect = new RectangleF(2450, 502, 48, 18), BounceVy = -19.5f });
                _checkpoints.Add(new Checkpoint { FlagRect = new RectangleF(1110, 430, 12, 90), SpawnX = 1110, SpawnY = 470 });

                _qBlocks.Add(new QuestionBlock { Rect = new RectangleF(520, 240, 36, 36), Reward = null });
                _qBlocks.Add(new QuestionBlock { Rect = new RectangleF(1480, 250, 36, 36), Reward = PowerUpType.Star });

                _hazards.Add(new RectangleF(390, 496, 60, 24));
                _hazards.Add(new RectangleF(1580, 496, 70, 24));
                _hazards.Add(new RectangleF(2620, 496, 80, 24));

                AddCoin(320, 375);
                AddCoin(695, 290);
                AddCoin(1235, 385);
                AddCoin(2300, 375);

                AddPowerUp(830, 372, PowerUpType.Shield);

                AddEnemy(500, 482, 460, 610, 1.8f, false);
                AddEnemy(1200, 482, 1060, 1560, 2.2f, true);
                _goal = new RectangleF(3080, 380, 42, 140);
            }
            else if (_currentLevel == 2)
            {
                _platforms.Add(new RectangleF(0, 520, 750, 80));
                _platforms.Add(new RectangleF(920, 520, 800, 80));
                _platforms.Add(new RectangleF(1920, 520, 1300, 80));

                _platforms.Add(new RectangleF(430, 250, 36, 270));
                _platforms.Add(new RectangleF(1260, 260, 36, 260));
                _platforms.Add(new RectangleF(280, 410, 140, 26));
                _platforms.Add(new RectangleF(466, 320, 150, 26));
                _platforms.Add(new RectangleF(1080, 400, 160, 26));
                _platforms.Add(new RectangleF(1296, 310, 160, 26));
                _platforms.Add(new RectangleF(2150, 400, 170, 26));
                _platforms.Add(new RectangleF(2460, 310, 180, 26));

                _movingPlatforms.Add(new MovingPlatform
                {
                    Rect = new RectangleF(1740, 430, 120, 22),
                    BaseX = 1740,
                    BaseY = 430,
                    RangeX = 0,
                    RangeY = 95,
                    Speed = 2.0f
                });

                _springs.Add(new SpringPad { Rect = new RectangleF(660, 502, 48, 18), BounceVy = -20f });
                _checkpoints.Add(new Checkpoint { FlagRect = new RectangleF(1980, 430, 12, 90), SpawnX = 1980, SpawnY = 470 });

                _qBlocks.Add(new QuestionBlock { Rect = new RectangleF(540, 210, 36, 36), Reward = PowerUpType.Shield });
                _qBlocks.Add(new QuestionBlock { Rect = new RectangleF(2520, 210, 36, 36), Reward = PowerUpType.Star });

                _hazards.Add(new RectangleF(220, 496, 65, 24));
                _hazards.Add(new RectangleF(1420, 496, 85, 24));
                _hazards.Add(new RectangleF(2360, 496, 90, 24));

                AddCoin(340, 365);
                AddCoin(1150, 355);
                AddCoin(1430, 265);

                AddEnemy(520, 482, 475, 720, 2.5f, true);
                AddEnemy(1050, 482, 950, 1245, 2.9f, false);
                AddEnemy(2250, 482, 2000, 2340, 3.2f, true);
                _goal = new RectangleF(3100, 380, 42, 140);
            }
            else
            {
                _platforms.Add(new RectangleF(0, 520, 650, 80));
                _platforms.Add(new RectangleF(860, 520, 680, 80));
                _platforms.Add(new RectangleF(1760, 520, 1380, 80));

                _platforms.Add(new RectangleF(380, 230, 36, 290));
                _platforms.Add(new RectangleF(1180, 240, 36, 280));
                _platforms.Add(new RectangleF(2240, 240, 36, 280));

                _platforms.Add(new RectangleF(260, 390, 120, 26));
                _platforms.Add(new RectangleF(416, 290, 120, 26));
                _platforms.Add(new RectangleF(1020, 370, 130, 26));
                _platforms.Add(new RectangleF(1216, 270, 130, 26));
                _platforms.Add(new RectangleF(2020, 380, 140, 26));
                _platforms.Add(new RectangleF(2276, 280, 140, 26));
                _platforms.Add(new RectangleF(2620, 360, 140, 26));

                _movingPlatforms.Add(new MovingPlatform
                {
                    Rect = new RectangleF(1560, 410, 120, 22),
                    BaseX = 1560,
                    BaseY = 410,
                    RangeX = 110,
                    RangeY = 70,
                    Speed = 2.2f
                });

                _springs.Add(new SpringPad { Rect = new RectangleF(580, 502, 48, 18), BounceVy = -20.5f });
                _checkpoints.Add(new Checkpoint { FlagRect = new RectangleF(1820, 430, 12, 90), SpawnX = 1820, SpawnY = 470 });

                _qBlocks.Add(new QuestionBlock { Rect = new RectangleF(460, 190, 36, 36), Reward = PowerUpType.Shield });
                _qBlocks.Add(new QuestionBlock { Rect = new RectangleF(1280, 170, 36, 36), Reward = PowerUpType.Star });

                _hazards.Add(new RectangleF(180, 496, 70, 24));
                _hazards.Add(new RectangleF(960, 496, 80, 24));
                _hazards.Add(new RectangleF(1920, 496, 95, 24));
                _hazards.Add(new RectangleF(2500, 496, 95, 24));

                AddCoin(310, 345);
                AddCoin(1075, 325);
                AddCoin(2080, 335);
                AddCoin(2680, 315);

                AddEnemy(460, 482, 425, 620, 3.4f, true);
                AddEnemy(1050, 482, 1045, 1170, 3.8f, false);
                AddEnemy(2100, 482, 2025, 2230, 4.2f, true);
                _goal = new RectangleF(3040, 380, 42, 140);
            }
        }

        private void AddCoin(float x, float y) =>
            _coins.Add(new Coin { Rect = new RectangleF(x, y, 22, 22) });

        private void AddPowerUp(float x, float y, PowerUpType type) =>
            _powerUps.Add(new PowerUp { Rect = new RectangleF(x, y, 28, 28), Type = type });

        private void AddEnemy(float x, float y, float minX, float maxX, float speedX, bool hopper) =>
            _enemies.Add(new Enemy
            {
                Rect = new RectangleF(x, y, 38, 38),
                SpeedX = speedX,
                MinX = minX,
                MaxX = maxX,
                Alive = true,
                Hopper = hopper,
                HopTimer = 1.2f
            });

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (IsDisposed || WindowState == FormWindowState.Minimized) return;

            double now = _stopwatch.Elapsed.TotalSeconds;
            double rawDt = now - _lastFrameSeconds;
            _lastFrameSeconds = now;
            float dt = (float)Math.Min(rawDt, 0.05);

            _frames++;
            _fpsTimer += rawDt;
            if (_fpsTimer >= 1.0)
            {
                _fps = (int)Math.Round(_frames / _fpsTimer);
                _frames = 0;
                _fpsTimer = 0.0;
                Text = $"Mini Mario — Уровень {_currentLevel} | Рекорд: {_bestScore} | FPS: {_fps}";
            }

            UpdateGame(dt);
            Invalidate();
            Update();
        }

        private void AddScore(int pts)
        {
            _score += pts;
            if (_score > _bestScore)
            {
                _bestScore = _score;
                SaveProgress();
            }
        }

        private void TriggerShake(float duration, float magnitude)
        {
            _shakeTimer = Math.Max(_shakeTimer, duration);
            _shakeMagnitude = Math.Max(_shakeMagnitude, magnitude);
        }

        private void ApplyDamage(float knockbackX)
        {
            if (_starTimer > 0f || _invulnTimer > 0f) return;

            if (_hasShield)
            {
                _hasShield = false;
                _invulnTimer = 0.8f;
                _vy = -8.5f;
                _px += knockbackX * 1.4f;
                TriggerShake(0.14f, 6f);
                SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Cyan, 8);
                return;
            }

            _lives--;
            _invulnTimer = InvulnDuration;
            _vy = -8.5f;
            _px += knockbackX;
            TriggerShake(0.18f, 8f);
            SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Crimson, 10);

            if (_lives <= 0)
            {
                _lives = 0;
                _gameOver = true;
            }
        }

        private void TryJump()
        {
            if (_onGround || _coyoteTimer > 0f)
            {
                _vy = -13.5f;
                _onGround = false;
                _coyoteTimer = 0f;
                _jumpBufferTimer = 0f;
                _jumpHeld = true;
                SpawnParticles(_px + Pw * 0.5f, _py + Ph, Color.WhiteSmoke, 4, 2.2f);
                return;
            }

            int wallSide = _wallSlideSide != 0 ? _wallSlideSide : _lastWallSide;
            if (wallSide != 0)
            {
                _vy = -13.0f;
                _vx = -wallSide * 8.2f;
                _facing = -wallSide;
                _wallJumpLockTimer = 0.16f;
                _jumpBufferTimer = 0f;
                _wallSlideSide = 0;
                _lastWallSide = 0;
                _jumpHeld = true;
                SpawnParticles(_px + (wallSide > 0 ? Pw : 0f), _py + Ph * 0.5f, Color.White, 4, 2.5f);
            }
        }

        private void UpdateGame(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var pt = _particles[i];
                pt.Life -= dt;
                if (pt.Life <= 0f)
                {
                    _particles.RemoveAt(i);
                    continue;
                }
                pt.Vy += 0.25f * dt * 60f;
                pt.X += pt.Vx * dt * 60f;
                pt.Y += pt.Vy * dt * 60f;
                _particles[i] = pt;
            }

            if (_shakeTimer > 0f)
                _shakeTimer = Math.Max(0f, _shakeTimer - dt);

            for (int i = 0; i < _qBlocks.Count; i++)
            {
                var qb = _qBlocks[i];
                if (qb.BumpOffset > 0f)
                {
                    qb.BumpOffset = Math.Max(0f, qb.BumpOffset - dt * 65f);
                    _qBlocks[i] = qb;
                }
            }

            if (_gameOver || _won || _paused)
                return;

            float stepScale = dt * 60f;

            if (_invulnTimer > 0f) _invulnTimer = Math.Max(0f, _invulnTimer - dt);
            if (_starTimer > 0f) _starTimer = Math.Max(0f, _starTimer - dt);
            if (_wallJumpLockTimer > 0f) _wallJumpLockTimer = Math.Max(0f, _wallJumpLockTimer - dt);
            if (_coyoteTimer > 0f) _coyoteTimer = Math.Max(0f, _coyoteTimer - dt);
            if (_jumpBufferTimer > 0f) _jumpBufferTimer = Math.Max(0f, _jumpBufferTimer - dt);

            for (int i = 0; i < _movingPlatforms.Count; i++)
            {
                var mp = _movingPlatforms[i];
                mp.Phase += mp.Speed * dt;
                float newX = mp.BaseX + (float)Math.Sin(mp.Phase) * mp.RangeX;
                float newY = mp.BaseY + (float)Math.Sin(mp.Phase) * mp.RangeY;
                mp.Dx = newX - mp.Rect.X;
                mp.Dy = newY - mp.Rect.Y;
                mp.Rect.X = newX;
                mp.Rect.Y = newY;
                _movingPlatforms[i] = mp;

                if (_onGround && Math.Abs((_py + Ph) - mp.Rect.Top) < 6f &&
                    _px + Pw > mp.Rect.Left && _px < mp.Rect.Right)
                {
                    _px += mp.Dx;
                    _py += mp.Dy;
                }
            }

            const float moveSpeed = 5.2f;
            const float gravity = 0.65f;
            const float maxFallSpeed = 15f;
            const float wallSlideMaxFall = 2.4f;

            int dir = (_right ? 1 : 0) - (_left ? 1 : 0);
            if (_wallJumpLockTimer <= 0f)
            {
                _vx = dir * moveSpeed;
                if (dir != 0) _facing = dir;
            }

            _vy += gravity * stepScale;
            if (_vy > maxFallSpeed) _vy = maxFallSpeed;

            // 1. X
            _wallSlideSide = 0;
            _px += _vx * stepScale;
            if (_px < 0f) { _px = 0f; _wallSlideSide = -1; }

            var rectX = new RectangleF(_px, _py, Pw, Ph);
            foreach (var p in _platforms)
            {
                if (!rectX.IntersectsWith(p)) continue;
                if (_vx > 0f) { _px = p.Left - Pw; _wallSlideSide = 1; }
                else if (_vx < 0f) { _px = p.Right; _wallSlideSide = -1; }
                rectX.X = _px;
            }
            for (int i = 0; i < _qBlocks.Count; i++)
            {
                var qb = _qBlocks[i].Rect;
                if (!rectX.IntersectsWith(qb)) continue;
                if (_vx > 0f) { _px = qb.Left - Pw; _wallSlideSide = 1; }
                else if (_vx < 0f) { _px = qb.Right; _wallSlideSide = -1; }
                rectX.X = _px;
            }

            if (_wallSlideSide == 0 && !_onGround)
            {
                var leftProbe = new RectangleF(_px - 2f, _py + 4f, 2f, Ph - 8f);
                var rightProbe = new RectangleF(_px + Pw, _py + 4f, 2f, Ph - 8f);
                foreach (var p in _platforms)
                {
                    if (leftProbe.IntersectsWith(p)) { _wallSlideSide = -1; break; }
                    if (rightProbe.IntersectsWith(p)) { _wallSlideSide = 1; break; }
                }
            }

            if (!_onGround && _wallSlideSide != 0 && _vy > wallSlideMaxFall)
            {
                _vy = wallSlideMaxFall;
                _lastWallSide = _wallSlideSide;
            }

            // 2. Y
            float prevVy = _vy;
            bool wasOnGround = _onGround;
            _py += _vy * stepScale;
            _onGround = false;
            var rectY = new RectangleF(_px, _py, Pw, Ph);

            foreach (var p in _platforms)
            {
                if (!rectY.IntersectsWith(p)) continue;
                if (_vy > 0f) { _py = p.Top - Ph; _vy = 0f; _onGround = true; _lastWallSide = 0; }
                else if (_vy < 0f) { _py = p.Bottom; _vy = 0f; }
                rectY.Y = _py;
            }
            foreach (var mp in _movingPlatforms)
            {
                if (!rectY.IntersectsWith(mp.Rect)) continue;
                if (_vy > 0f) { _py = mp.Rect.Top - Ph; _vy = 0f; _onGround = true; _lastWallSide = 0; }
                else if (_vy < 0f) { _py = mp.Rect.Bottom; _vy = 0f; }
                rectY.Y = _py;
            }
            for (int i = 0; i < _qBlocks.Count; i++)
            {
                var qb = _qBlocks[i];
                if (!rectY.IntersectsWith(qb.Rect)) continue;
                if (_vy > 0f) { _py = qb.Rect.Top - Ph; _vy = 0f; _onGround = true; _lastWallSide = 0; }
                else if (_vy < 0f)
                {
                    _py = qb.Rect.Bottom;
                    _vy = 0f;
                    if (!qb.Used)
                    {
                        qb.Used = true;
                        qb.BumpOffset = 10f;
                        _qBlocks[i] = qb;
                        if (qb.Reward.HasValue)
                            AddPowerUp(qb.Rect.X + 4f, qb.Rect.Y - 34f, qb.Reward.Value);
                        else
                            AddScore(20);
                        SpawnParticles(qb.Rect.X + 18f, qb.Rect.Y, Color.Gold, 6);
                    }
                }
                rectY.Y = _py;
            }

            if (wasOnGround && !_onGround && _vy >= 0f)
                _coyoteTimer = CoyoteDuration;

            if (_jumpBufferTimer > 0f && (_onGround || _coyoteTimer > 0f || _wallSlideSide != 0))
                TryJump();

            if (_py > ClientSize.Height + 80f)
            {
                _lives--;
                TriggerShake(0.2f, 9f);
                if (_lives <= 0) { _lives = 0; _gameOver = true; return; }

                _px = _respawnX;
                _py = _respawnY;
                _vx = _vy = 0f;
                _cameraX = Math.Max(0f, _px - ClientSize.Width * 0.35f);
                _wallSlideSide = _lastWallSide = 0;
                _invulnTimer = InvulnDuration;
                return;
            }

            var playerRect = new RectangleF(_px, _py, Pw, Ph);

            foreach (var sp in _springs)
            {
                if (playerRect.IntersectsWith(sp.Rect) && _vy >= 0f)
                {
                    _vy = sp.BounceVy;
                    _onGround = false;
                    SpawnParticles(sp.Rect.X + 24f, sp.Rect.Y, Color.LimeGreen, 6, 4f);
                }
            }

            for (int i = 0; i < _checkpoints.Count; i++)
            {
                var cp = _checkpoints[i];
                if (!cp.Activated && playerRect.IntersectsWith(cp.FlagRect))
                {
                    cp.Activated = true;
                    _checkpoints[i] = cp;
                    _respawnX = cp.SpawnX;
                    _respawnY = cp.SpawnY;
                    AddScore(40);
                    SpawnParticles(cp.FlagRect.X + 6f, cp.FlagRect.Y + 10f, Color.Lime, 8);
                }
            }

            foreach (var h in _hazards)
            {
                if (playerRect.IntersectsWith(h))
                {
                    float push = (playerRect.X + Pw * 0.5f) < (h.X + h.Width * 0.5f) ? -24f : 24f;
                    ApplyDamage(push);
                    break;
                }
            }

            for (int i = 0; i < _coins.Count; i++)
            {
                var c = _coins[i];
                if (!c.Collected && playerRect.IntersectsWith(c.Rect))
                {
                    c.Collected = true;
                    _coins[i] = c;
                    AddScore(10);
                    SpawnParticles(c.Rect.X + 11f, c.Rect.Y + 11f, Color.Gold, 5, 3f);
                }
            }

            for (int i = 0; i < _powerUps.Count; i++)
            {
                var pu = _powerUps[i];
                if (!pu.Collected && playerRect.IntersectsWith(pu.Rect))
                {
                    pu.Collected = true;
                    _powerUps[i] = pu;
                    if (pu.Type == PowerUpType.Star) { _starTimer = StarDuration; AddScore(30); }
                    else { _hasShield = true; AddScore(25); }
                    SpawnParticles(pu.Rect.X + 14f, pu.Rect.Y + 14f, Color.Yellow, 8, 4.5f);
                }
            }

            for (int i = 0; i < _enemies.Count; i++)
            {
                var en = _enemies[i];
                if (!en.Alive) continue;

                en.Rect.X += en.SpeedX * stepScale;
                if (en.Rect.X < en.MinX) { en.Rect.X = en.MinX; en.SpeedX = Math.Abs(en.SpeedX); }
                else if (en.Rect.Right > en.MaxX) { en.Rect.X = en.MaxX - en.Rect.Width; en.SpeedX = -Math.Abs(en.SpeedX); }

                if (en.Hopper)
                {
                    en.HopTimer -= dt;
                    if (en.HopTimer <= 0f && en.Rect.Y >= 480f)
                    {
                        en.Rect.Y -= 8f;
                        en.HopTimer = 1.6f;
                    }
                    if (en.Rect.Y < 482f)
                        en.Rect.Y = Math.Min(482f, en.Rect.Y + 0.35f * stepScale);
                }

                if (playerRect.IntersectsWith(en.Rect))
                {
                    bool stomped = prevVy > 0f && (playerRect.Bottom - prevVy * stepScale) <= en.Rect.Top + 12f;
                    if (_starTimer > 0f || stomped)
                    {
                        en.Alive = false;
                        if (stomped && _starTimer <= 0f) _vy = -10.5f;
                        AddScore(50);
                        TriggerShake(0.08f, 4f);
                        SpawnParticles(en.Rect.X + 19f, en.Rect.Y + 19f, Color.Crimson, 8, 4.5f);
                    }
                    else
                    {
                        float push = (playerRect.X < en.Rect.X) ? -28f : 28f;
                        ApplyDamage(push);
                    }
                }
                _enemies[i] = en;
            }

            if (playerRect.IntersectsWith(_goal))
            {
                _won = true;
                AddScore(100);
                if (_currentLevel < 3)
                {
                    _unlockedLevel = Math.Max(_unlockedLevel, _currentLevel + 1);
                    SaveProgress();
                }
                SpawnParticles(_goal.X + 20f, _goal.Y + 30f, Color.Lime, 12, 5.5f);
            }

            float targetCam = Math.Max(0f, _px - ClientSize.Width * 0.35f);
            float camFactor = 1f - (float)Math.Pow(1.0 - 0.12, stepScale);
            _cameraX += (targetCam - _cameraX) * camFactor;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;

            if (_bgCache != null)
                g.DrawImageUnscaled(_bgCache, 0, 0);
            else
                g.Clear(Color.CornflowerBlue);

            float shakeX = 0f, shakeY = 0f;
            if (_shakeTimer > 0f)
            {
                shakeX = (float)(_rng.NextDouble() * 2.0 - 1.0) * _shakeMagnitude;
                shakeY = (float)(_rng.NextDouble() * 2.0 - 1.0) * _shakeMagnitude;
            }

            var state = g.Save();
            g.TranslateTransform(-_cameraX + shakeX, shakeY);

            float viewLeft = _cameraX - 80f;
            float viewRight = _cameraX + ClientSize.Width + 80f;

            foreach (var p in _platforms)
            {
                if (p.Right < viewLeft || p.Left > viewRight) continue;
                g.FillRectangle(Brushes.SaddleBrown, p);
                g.FillRectangle(Brushes.ForestGreen, p.X, p.Y, p.Width, 8f);
            }

            foreach (var mp in _movingPlatforms)
            {
                if (mp.Rect.Right < viewLeft || mp.Rect.Left > viewRight) continue;
                g.FillRectangle(Brushes.SlateGray, mp.Rect);
                g.FillRectangle(Brushes.LightSkyBlue, mp.Rect.X, mp.Rect.Y, mp.Rect.Width, 5f);
            }

            foreach (var sp in _springs)
            {
                if (sp.Rect.Right < viewLeft || sp.Rect.Left > viewRight) continue;
                g.FillRectangle(Brushes.LimeGreen, sp.Rect);
                g.FillRectangle(Brushes.DarkGreen, sp.Rect.X, sp.Rect.Bottom - 5f, sp.Rect.Width, 5f);
            }

            foreach (var cp in _checkpoints)
            {
                if (cp.FlagRect.Right < viewLeft || cp.FlagRect.Left > viewRight) continue;
                g.FillRectangle(Brushes.White, cp.FlagRect.X, cp.FlagRect.Y, 6f, cp.FlagRect.Height);
                g.FillRectangle(cp.Activated ? Brushes.Lime : Brushes.Orange, cp.FlagRect.X + 6f, cp.FlagRect.Y, 26f, 20f);
            }

            foreach (var qb in _qBlocks)
            {
                if (qb.Rect.Right < viewLeft || qb.Rect.Left > viewRight) continue;
                var r = new RectangleF(qb.Rect.X, qb.Rect.Y - qb.BumpOffset, qb.Rect.Width, qb.Rect.Height);
                g.FillRectangle(qb.Used ? Brushes.Gray : Brushes.Gold, r);
                g.DrawRectangle(_qBorderPen, r.X, r.Y, r.Width, r.Height);
                if (!qb.Used)
                    g.FillRectangle(Brushes.SaddleBrown, r.X + 14f, r.Y + 8f, 8f, 16f);
            }

            foreach (var h in _hazards)
            {
                if (h.Right < viewLeft || h.Left > viewRight) continue;
                g.FillRectangle(Brushes.DarkSlateGray, h.X, h.Y + h.Height - 6f, h.Width, 6f);
                for (float x = h.X; x < h.Right - 2f; x += 14f)
                {
                    float w = Math.Min(14f, h.Right - x);
                    g.FillPolygon(Brushes.OrangeRed, new[]
                    {
                        new PointF(x, h.Bottom - 4f),
                        new PointF(x + w * 0.5f, h.Top),
                        new PointF(x + w, h.Bottom - 4f)
                    });
                }
            }

            foreach (var c in _coins)
                if (!c.Collected && c.Rect.Right >= viewLeft && c.Rect.Left <= viewRight)
                    g.FillEllipse(Brushes.Gold, c.Rect);

            foreach (var pu in _powerUps)
            {
                if (pu.Collected || pu.Rect.Right < viewLeft || pu.Rect.Left > viewRight) continue;
                g.FillEllipse(pu.Type == PowerUpType.Star ? Brushes.Yellow : Brushes.Cyan, pu.Rect);
                g.DrawEllipse(pu.Type == PowerUpType.Star ? _starPen : _shieldPen, pu.Rect);
            }

            g.FillRectangle(Brushes.White, _goal.X, _goal.Y, 10f, _goal.Height);
            g.FillRectangle(Brushes.LimeGreen, _goal.X + 10f, _goal.Y, 34f, 26f);

            foreach (var en in _enemies)
                if (en.Alive && en.Rect.Right >= viewLeft && en.Rect.Left <= viewRight)
                    g.FillRectangle(en.Hopper ? Brushes.DarkRed : Brushes.Crimson, en.Rect);

            bool blinkHide = _invulnTimer > 0f && ((int)(_invulnTimer * 16f) % 2 == 0);
            if (!blinkHide)
            {
                Brush bodyBrush = _starTimer > 0f
                    ? (((int)(_starTimer * 14f) % 2 == 0) ? Brushes.Gold : Brushes.OrangeRed)
                    : Brushes.DodgerBlue;

                g.FillRectangle(bodyBrush, _px, _py, Pw, Ph);
                float eyeX = _facing > 0 ? _px + Pw - 11f : _px + 3f;
                g.FillRectangle(Brushes.White, eyeX, _py + 8f, 8f, 8f);

                if (_hasShield)
                    g.DrawEllipse(_shieldPen, _px - 6f, _py - 6f, Pw + 12f, Ph + 12f);
            }

            foreach (var pt in _particles)
            {
                _particleBrush.Color = pt.Color;
                g.FillRectangle(_particleBrush, pt.X, pt.Y, pt.Size, pt.Size);
            }

            g.Restore(state);

            float progress = Math.Max(0f, Math.Min(1f, _px / Math.Max(1f, _goal.X)));
            g.FillRectangle(Brushes.DimGray, 200f, 10f, 400f, 8f);
            g.FillRectangle(Brushes.LimeGreen, 200f, 10f, 400f * progress, 8f);

            string buffs = (_hasShield ? " [ЩИТ]" : "") + (_starTimer > 0f ? $" [ЗВЕЗДА {_starTimer:0.0}s]" : "");
            _lastHudText = $"Очки: {_score}  Рекорд: {_bestScore}  Жизни: {_lives}{buffs}";
            g.DrawString(_lastHudText, _hudFont, Brushes.White, 14f, 22f);

            if (_gameOver)
                g.DrawString("GAME OVER — нажми R", _hudFont, Brushes.Yellow, 250f, 250f);
            else if (_won)
            {
                string msg = _currentLevel < 3
                    ? "УРОВЕНЬ ПРОЙДЕН! — N (след.) или R (рестарт)"
                    : $"ИГРА ПРОЙДЕНА! Счёт: {_score} — R (рестарт)";
                g.DrawString(msg, _hudFont, Brushes.Lime, 150f, 250f);
            }

            if (_paused && !_gameOver && !_won)
            {
                g.FillRectangle(_pauseOverlayBrush, 0, 0, ClientSize.Width, ClientSize.Height);
                g.DrawString("ПАУЗА", _pauseTitleFont, Brushes.White, 330f, 180f);
                g.DrawString("Enter / Space — Продолжить", _pauseHintFont, Brushes.Lime, 225f, 255f);
                g.DrawString("M — Вернуться в меню уровней", _pauseHintFont, Brushes.Yellow, 225f, 295f);
                g.DrawString("R — Рестарт уровня", _pauseHintFont, Brushes.Cyan, 225f, 335f);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.Escape && !_gameOver && !_won)
            {
                _paused = !_paused;
                _left = _right = _jumpHeld = false;
                _lastFrameSeconds = _stopwatch.Elapsed.TotalSeconds;
                Invalidate();
                return;
            }

            if (_paused)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { _paused = false; _lastFrameSeconds = _stopwatch.Elapsed.TotalSeconds; Invalidate(); }
                else if (e.KeyCode == Keys.R) ResetLevel(_currentLevel);
                else if (e.KeyCode == Keys.M) Close();
                return;
            }

            if (e.KeyCode == Keys.A || e.KeyCode == Keys.Left) _left = true;
            if (e.KeyCode == Keys.D || e.KeyCode == Keys.Right) _right = true;

            if (e.KeyCode == Keys.Space && !_jumpHeld && !_gameOver && !_won)
            {
                _jumpBufferTimer = JumpBufferDuration;
                TryJump();
            }

            if (e.KeyCode == Keys.R) ResetLevel(_currentLevel);
            if (e.KeyCode == Keys.N && _won && _currentLevel < 3) ResetLevel(_currentLevel + 1);
            if (e.KeyCode == Keys.M) Close();
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.A || e.KeyCode == Keys.Left) _left = false;
            if (e.KeyCode == Keys.D || e.KeyCode == Keys.Right) _right = false;
            if (e.KeyCode == Keys.Space) _jumpHeld = false;
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            _left = _right = _jumpHeld = false;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            _timer.Dispose();
            _stopwatch.Stop();

            _bgCache?.Dispose();
            _hudFont.Dispose();
            _pauseTitleFont.Dispose();
            _pauseHintFont.Dispose();
            _starPen.Dispose();
            _shieldPen.Dispose();
            _qBorderPen.Dispose();
            _pauseOverlayBrush.Dispose();
            _hillBackBrush.Dispose();
            _hillFrontBrush.Dispose();
            _particleBrush.Dispose();

            base.OnFormClosed(e);
        }
    }
}
