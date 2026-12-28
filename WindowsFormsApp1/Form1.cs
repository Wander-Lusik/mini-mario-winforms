using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class Form1 : Form
    {
        private sealed class PauseButton
        {
            public string Text;
            public RectangleF Rect;
            public bool Hovered;
            public Action OnClick;
        }

        private const int TargetFps = 60;
        private const int MaxLevels = GameProgress.MaxLevels;
        private const int MaxHp = 100;
        private const float VirtualWidth = 800f;
        private const float VirtualHeight = 600f;
        private const float ShieldDuration = 4.5f;
        private const float FortifyDuration = 8.0f;
        private const float DashDuration = 0.34f;
        private const float DashCooldownDuration = 0.95f;
        private const float AttackDuration = 0.16f;
        private const float AttackCooldownDuration = 0.28f;

        private readonly Timer _timer;
        private readonly Stopwatch _stopwatch = new Stopwatch();
        private readonly Random _rng = new Random();
        private double _lastFrameSeconds;

        private bool _isFullscreen;
        private FormBorderStyle _prevBorder = FormBorderStyle.Sizable;
        private FormWindowState _prevState = FormWindowState.Normal;
        private bool _closingFromUi;

        private float _px, _py, _vx, _vy, _respawnX, _respawnY;
        private const float Pw = 34f, Ph = 42f;
        private bool _onGround, _left, _right, _jumpHeld, _hasShield, _paused, _gameOver, _won, _campaignFinished;
        private int _facing = 1, _wallSlideSide, _lastWallSide, _score, _hp = MaxHp, _rallyHp, _currentLevel = 1, _secretCoins, _totalSecrets, _comboCount;
        private float _coyoteTimer, _jumpBufferTimer, _wallJumpLockTimer, _cameraX, _shakeTimer, _shakeMagnitude, _invulnTimer, _starTimer, _shieldTimer, _fortifyTimer, _rallyTimer, _hitStopTimer, _animTimer;
        private float _dashTimer, _dashCooldown, _dashDir;
        private float _attackTimer, _attackCooldown, _parryWindowTimer;

        private LevelDefinition _level;
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly List<Projectile> _playerProjectiles = new List<Projectile>();
        private readonly List<Particle> _particles = new List<Particle>();
        private readonly List<PauseButton> _pauseButtons = new List<PauseButton>();
        private bool _pauseLayoutBuilt;

        private readonly Font _hudFont = new Font("Consolas", 12.5f, FontStyle.Bold);
        private readonly Font _smallFont = new Font("Consolas", 10f, FontStyle.Bold);
        private readonly Font _titleFont = new Font("Consolas", 26f, FontStyle.Bold);
        private readonly Font _pauseBtnFont = new Font("Georgia", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Pen _starPen = new Pen(Color.OrangeRed, 2f);
        private readonly Pen _shieldPen = new Pen(Color.Cyan, 3f);
        private readonly Pen _fortifyPen = new Pen(Color.LimeGreen, 2.5f);
        private readonly Pen _qBorderPen = new Pen(Color.FromArgb(30, 22, 20), 2f);
        private readonly Pen _slashPen = new Pen(Color.White, 4f);
        private readonly Pen _stoneOutlinePen = new Pen(Color.FromArgb(20, 16, 26), 1.5f);
        private readonly Pen _mossTrimPen = new Pen(Color.FromArgb(64, 118, 96), 3f);
        private readonly Pen _pauseGlowPen = new Pen(Color.FromArgb(155, 68, 224, 210), 4f);
        private readonly Pen _pauseBorderPen = new Pen(Color.FromArgb(18, 14, 16), 2.5f);
        private readonly SolidBrush _overlayBrush = new SolidBrush(Color.FromArgb(185, 8, 6, 14));
        private readonly SolidBrush _stoneBodyBrush = new SolidBrush(Color.FromArgb(46, 38, 44));
        private readonly SolidBrush _stoneTopBrush = new SolidBrush(Color.FromArgb(74, 64, 72));
        private readonly SolidBrush _hudTextBrush = new SolidBrush(Color.FromArgb(238, 232, 224));
        private readonly SolidBrush _particleBrush = new SolidBrush(Color.White);
        private CastleBackground _castleBg;

        private int _frames, _fps;
        private double _fpsTimer;

        public Form1(int level = 1)
        {
            InitializeComponent();
            DoubleBuffered = true;
            KeyPreview = true;
            ClientSize = new Size(800, 600);

            GameProgress.Load();
            GameSettings.Load();
            ResetLevel(level);

            _stopwatch.Start();
            _lastFrameSeconds = _stopwatch.Elapsed.TotalSeconds;
            _timer = new Timer { Interval = 1 };
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        private void Form1_Load(object sender, EventArgs e) { }
        private void Form1_Load_1(object sender, EventArgs e) { }

        private void PlaySound(Action action)
        {
            if (GameSettings.Sound) action();
        }

        private RectangleF GetViewportRect()
        {
            float cw = Math.Max(1f, ClientSize.Width);
            float ch = Math.Max(1f, ClientSize.Height);
            float scale = Math.Min(cw / VirtualWidth, ch / VirtualHeight);
            float vw = VirtualWidth * scale;
            float vh = VirtualHeight * scale;
            return new RectangleF((cw - vw) * 0.5f, (ch - vh) * 0.5f, vw, vh);
        }

        private PointF ScreenToVirtual(Point p)
        {
            RectangleF vp = GetViewportRect();
            float scale = vp.Width / VirtualWidth;
            return new PointF((p.X - vp.X) / scale, (p.Y - vp.Y) / scale);
        }

        private void ToggleFullscreen()
        {
            _isFullscreen = !_isFullscreen;
            if (_isFullscreen)
            {
                _prevBorder = FormBorderStyle;
                _prevState = WindowState;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                FormBorderStyle = _prevBorder;
                WindowState = _prevState;
            }
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (ClientSize.Width > 0 && ClientSize.Height > 0) Invalidate();
        }

        private void EnsurePauseButtons()
        {
            if (_pauseLayoutBuilt) return;
            _pauseLayoutBuilt = true;

            float w = 290f;
            float h = 48f;
            float x = (VirtualWidth - w) * 0.5f;
            float startY = 215f;
            float gap = 14f;

            _pauseButtons.Clear();
            _pauseButtons.Add(new PauseButton
            {
                Text = "ПРОДОЛЖИТЬ",
                Rect = new RectangleF(x, startY + 0 * (h + gap), w, h),
                OnClick = () =>
                {
                    _paused = false;
                    _left = _right = _jumpHeld = false;
                    _lastFrameSeconds = _stopwatch.Elapsed.TotalSeconds;
                    Cursor = Cursors.Default;
                }
            });
            _pauseButtons.Add(new PauseButton
            {
                Text = "РЕСТАРТ",
                Rect = new RectangleF(x, startY + 1 * (h + gap), w, h),
                OnClick = () =>
                {
                    ResetLevel(_currentLevel);
                    Cursor = Cursors.Default;
                }
            });
            _pauseButtons.Add(new PauseButton
            {
                Text = "УРОВНИ",
                Rect = new RectangleF(x, startY + 2 * (h + gap), w, h),
                OnClick = () =>
                {
                    _closingFromUi = true;
                    Close();
                }
            });
            _pauseButtons.Add(new PauseButton
            {
                Text = "ВЫХОД",
                Rect = new RectangleF(x, startY + 3 * (h + gap), w, h),
                OnClick = () =>
                {
                    _closingFromUi = true;
                    Application.ExitThread();
                }
            });
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_paused && !_gameOver && !_won)
            {
                EnsurePauseButtons();
                PointF pt = ScreenToVirtual(e.Location);
                bool anyHover = false;
                for (int i = 0; i < _pauseButtons.Count; i++)
                {
                    var b = _pauseButtons[i];
                    b.Hovered = b.Rect.Contains(pt);
                    if (b.Hovered) anyHover = true;
                }
                Cursor = anyHover ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (_paused && !_gameOver && !_won)
            {
                EnsurePauseButtons();
                PointF pt = ScreenToVirtual(e.Location);
                for (int i = 0; i < _pauseButtons.Count; i++)
                {
                    var b = _pauseButtons[i];
                    if (b.Rect.Contains(pt))
                    {
                        PlaySound(GameAudio.PlayCoin);
                        b.OnClick?.Invoke();
                        return;
                    }
                }
                return;
            }

            TryMeleeAttack();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_closingFromUi && e.CloseReason == CloseReason.UserClosing)
            {
                _closingFromUi = true;
                Application.ExitThread();
            }
            base.OnFormClosing(e);
        }

        private void ResetLevel(int level)
        {
            _currentLevel = Math.Max(1, Math.Min(MaxLevels, level));
            _level = LevelData.CreateExtended(_currentLevel);

            _castleBg?.Dispose();
            int bgTheme = ((_currentLevel - 1) % 3) + 1;
            _castleBg = new CastleBackground(bgTheme);

            _projectiles.Clear();
            _playerProjectiles.Clear();
            _particles.Clear();

            _respawnX = 80f; _respawnY = 420f;
            _px = _respawnX; _py = _respawnY;
            _vx = _vy = _cameraX = _shakeTimer = _invulnTimer = _starTimer = _shieldTimer = _fortifyTimer = _rallyTimer = _hitStopTimer = _dashTimer = _dashCooldown = _attackTimer = _attackCooldown = _parryWindowTimer = 0f;
            _onGround = _hasShield = _paused = _gameOver = _won = _campaignFinished = false;
            _facing = 1; _score = 0; _hp = MaxHp; _rallyHp = 0; _comboCount = 0; _secretCoins = 0; _totalSecrets = 0;
            foreach (var c in _level.Coins) if (c.Secret) _totalSecrets++;

            Text = $"Mini Mario (Dead Cells Mode) — Уровень {_currentLevel}/{MaxLevels} | Рекорд: {GameProgress.BestScore} | FPS: {_fps}";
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

        private void RespawnAtCheckpoint()
        {
            _px = _respawnX;
            _py = _respawnY;
            _vx = _vy = 0f;
            _cameraX = Math.Max(0f, _px - VirtualWidth * 0.35f);
            _wallSlideSide = _lastWallSide = 0;
            _invulnTimer = 1.6f;

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                if (Math.Abs(_projectiles[i].Rect.X - _px) < 420f)
                    _projectiles.RemoveAt(i);
            }
        }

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

        private void AddScore(int pts)
        {
            _score += pts;
            GameProgress.RecordLevelScore(_currentLevel, _score, false, _secretCoins, _totalSecrets);
        }

        private void TriggerRallyHeal(int amount = 10)
        {
            if (_rallyHp <= 0 || _hp >= MaxHp) return;
            int heal = Math.Min(amount, Math.Min(_rallyHp, MaxHp - _hp));
            _hp += heal;
            _rallyHp -= heal;
            SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.LimeGreen, 8, 3f);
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
                AddScore((en.Flyer ? 65 : 50) + _comboCount * 10);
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

        private void TriggerShake(float dur, float mag, float hitStop = 0f)
        {
            _hitStopTimer = Math.Max(_hitStopTimer, hitStop);
            if (!GameSettings.ScreenShake) return;
            _shakeTimer = Math.Max(_shakeTimer, dur);
            _shakeMagnitude = Math.Max(_shakeMagnitude, mag);
        }

        private void ApplyDamage(float knockbackX, int baseDamage = 25)
        {
            if (_starTimer > 0f || _invulnTimer > 0f || _dashTimer > 0f) return;
            PlaySound(GameAudio.PlayHit);

            if (_hasShield)
            {
                ClearShield();
                _invulnTimer = 0.9f;
                _vy = -8.5f;
                _px += knockbackX * 1.2f;
                TriggerShake(0.15f, 6f, 0.05f);
                SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Cyan, 10);
                return;
            }

            float mul = GameProgress.ArmorDamageMultiplier * (_fortifyTimer > 0f ? 0.5f : 1f);
            int dmg = Math.Max(3, (int)Math.Round(baseDamage * mul));

            _hp = Math.Max(0, _hp - dmg);
            _rallyHp = Math.Min(MaxHp - _hp, _rallyHp + (int)Math.Round(dmg * 0.65f));
            _rallyTimer = 2.4f;
            _comboCount = 0;
            _invulnTimer = 1.2f;
            _vy = -8.5f;
            _px += knockbackX;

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
            PlaySound(GameAudio.PlayDash);

            var slashRect = new RectangleF(
                _facing > 0 ? _px + Pw - 4f : _px - 56f,
                _py - 8f,
                60f,
                Ph + 16f
            );

            bool hitSomething = false;

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var pj = _projectiles[i];
                if (slashRect.IntersectsWith(pj.Rect))
                {
                    _playerProjectiles.Add(new Projectile { Rect = pj.Rect, Vx = _facing * 12.5f, Life = 2.5f, FromBoss = false });
                    _projectiles.RemoveAt(i);
                    hitSomething = true;
                    AddScore(45);
                    TriggerRallyHeal(10);
                    SpawnParticles(pj.Rect.X, pj.Rect.Y, Color.Cyan, 10, 4.5f);
                }
            }

            int slashDmg = GameProgress.DashThornsRank >= 3 ? 2 : 1;
            for (int i = 0; i < _level.Enemies.Count; i++)
            {
                var en = _level.Enemies[i];
                if (!en.Alive || !slashRect.IntersectsWith(en.Rect)) continue;
                DamageEnemy(i, slashDmg, _facing, fromDashThorns: false);
                hitSomething = true;
            }

            if (_level.HasBoss && _level.BossHp > 0 && _level.BossHurtTimer <= 0f && slashRect.IntersectsWith(_level.BossRect))
            {
                _level.BossHp--;
                _level.BossHurtTimer = 0.35f;
                _comboCount++;
                hitSomething = true;
                AddScore(110);
                TriggerRallyHeal(8);
                SpawnParticles(slashRect.X + 30f, slashRect.Y + 24f, Color.Gold, 12, 5f);
                if (_level.BossHp <= 0) CompleteLevel();
            }

            if (hitSomething) TriggerShake(0.08f, 4.5f, 0.03f);
        }

        private void TryDash()
        {
            if (_dashCooldown > 0f || _dashTimer > 0f || _gameOver || _won || _paused) return;
            _dashDir = (_right ? 1 : 0) - (_left ? 1 : 0);
            if (_dashDir == 0) _dashDir = _facing;
            _facing = (int)_dashDir;
            _dashTimer = DashDuration;
            _dashCooldown = DashCooldownDuration * GameProgress.DashCooldownMultiplier;
            _vy = 0f;
            PlaySound(GameAudio.PlayDash);
            SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Aqua, 8, 3f);
        }

        private void TryJump()
        {
            if (_onGround || _coyoteTimer > 0f)
            {
                _vy = -13.5f; _onGround = false; _coyoteTimer = _jumpBufferTimer = 0f; _jumpHeld = true;
                PlaySound(GameAudio.PlayJump);
                SpawnParticles(_px + Pw * 0.5f, _py + Ph, Color.WhiteSmoke, 4, 2.2f);
                return;
            }
            int wallSide = _wallSlideSide != 0 ? _wallSlideSide : _lastWallSide;
            if (wallSide != 0)
            {
                _vy = -13f; _vx = -wallSide * 8.2f; _facing = -wallSide; _wallJumpLockTimer = 0.16f; _jumpBufferTimer = 0f; _wallSlideSide = _lastWallSide = 0; _jumpHeld = true;
                PlaySound(GameAudio.PlayJump);
                SpawnParticles(_px + (wallSide > 0 ? Pw : 0f), _py + Ph * 0.5f, Color.White, 5, 2.5f);
            }
        }

        private void CompleteLevel()
        {
            if (_won) return;
            _won = true;
            _campaignFinished = _currentLevel == MaxLevels;
            GameProgress.AddCoins(10 + GameProgress.CoinBonusPerPickup * 2);
            AddScore(100);
            GameProgress.RecordLevelScore(_currentLevel, _score, true, _secretCoins, _totalSecrets);
            PlaySound(GameAudio.PlayWin);
            SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Lime, 18, 5.5f);
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (IsDisposed || WindowState == FormWindowState.Minimized) return;
            double now = _stopwatch.Elapsed.TotalSeconds;
            double rawDt = now - _lastFrameSeconds;
            _lastFrameSeconds = now;
            float dt = (float)Math.Min(rawDt, 0.05);

            _frames++; _fpsTimer += rawDt;
            if (_fpsTimer >= 1.0)
            {
                _fps = (int)Math.Round(_frames / _fpsTimer);
                _frames = 0; _fpsTimer = 0.0;
                Text = $"Mini Mario (Dead Cells Mode) — Уровень {_currentLevel}/{MaxLevels} | Рекорд: {GameProgress.BestScore} | FPS: {_fps}";
            }

            UpdateGame(dt);
            Invalidate();
            Update();
        }

        private void UpdateGame(float dt)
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
            _animTimer += dt;
            if (_invulnTimer > 0f) _invulnTimer = Math.Max(0f, _invulnTimer - dt);
            if (_starTimer > 0f) _starTimer = Math.Max(0f, _starTimer - dt);
            if (_fortifyTimer > 0f) _fortifyTimer = Math.Max(0f, _fortifyTimer - dt);
            if (_attackTimer > 0f) _attackTimer = Math.Max(0f, _attackTimer - dt);
            if (_attackCooldown > 0f) _attackCooldown = Math.Max(0f, _attackCooldown - dt);
            if (_parryWindowTimer > 0f) _parryWindowTimer = Math.Max(0f, _parryWindowTimer - dt);
            if (_rallyTimer > 0f)
            {
                _rallyTimer = Math.Max(0f, _rallyTimer - dt);
                if (_rallyTimer == 0f) _rallyHp = 0;
            }
            if (_hasShield)
            {
                _shieldTimer = Math.Max(0f, _shieldTimer - dt);
                if (_shieldTimer == 0f) _hasShield = false;
            }
            if (_dashCooldown > 0f) _dashCooldown = Math.Max(0f, _dashCooldown - dt);
            if (_wallJumpLockTimer > 0f) _wallJumpLockTimer = Math.Max(0f, _wallJumpLockTimer - dt);
            if (_coyoteTimer > 0f) _coyoteTimer = Math.Max(0f, _coyoteTimer - dt);
            if (_jumpBufferTimer > 0f) _jumpBufferTimer = Math.Max(0f, _jumpBufferTimer - dt);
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
                if (_onGround && Math.Abs((_py + Ph) - mp.Rect.Top) < 6f && _px + Pw > mp.Rect.Left && _px < mp.Rect.Right) { _px += mp.Dx; _py += mp.Dy; }
            }

            int dir = (_right ? 1 : 0) - (_left ? 1 : 0);
            if (_dashTimer > 0f)
            {
                _dashTimer = Math.Max(0f, _dashTimer - dt);
                _vx = _dashDir * 12.2f;
                SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Aqua, 1, 1.0f);
            }
            else
            {
                if (_wallJumpLockTimer <= 0f) { _vx = dir * 5.2f; if (dir != 0) _facing = dir; }
                _vy = Math.Min(15f, _vy + 0.65f * step);
            }

            _wallSlideSide = 0;
            _px = Math.Max(0f, _px + _vx * step);
            var rx = new RectangleF(_px, _py, Pw, Ph);
            foreach (var p in _level.Platforms) { if (rx.IntersectsWith(p)) { if (_vx > 0) { _px = p.Left - Pw; _wallSlideSide = 1; } else if (_vx < 0) { _px = p.Right; _wallSlideSide = -1; } rx.X = _px; } }
            foreach (var obs in _level.Obstacles) { if (rx.IntersectsWith(obs.Rect)) { if (_vx > 0) { _px = obs.Rect.Left - Pw; if (obs.Kind == ObstacleKind.Tree) _wallSlideSide = 1; } else if (_vx < 0) { _px = obs.Rect.Right; if (obs.Kind == ObstacleKind.Tree) _wallSlideSide = -1; } rx.X = _px; } }
            foreach (var qb in _level.QuestionBlocks) { if (rx.IntersectsWith(qb.Rect)) { if (_vx > 0) { _px = qb.Rect.Left - Pw; _wallSlideSide = 1; } else if (_vx < 0) { _px = qb.Rect.Right; _wallSlideSide = -1; } rx.X = _px; } }

            if (_wallSlideSide == 0 && !_onGround)
            {
                var lp = new RectangleF(_px - 2f, _py + 4f, 2f, Ph - 8f);
                var rp = new RectangleF(_px + Pw, _py + 4f, 2f, Ph - 8f);
                foreach (var p in _level.Platforms) { if (lp.IntersectsWith(p)) { _wallSlideSide = -1; break; } if (rp.IntersectsWith(p)) { _wallSlideSide = 1; break; } }
            }
            if (!_onGround && _wallSlideSide != 0 && _vy > 2.4f) { _vy = 2.4f; _lastWallSide = _wallSlideSide; }

            float prevVy = _vy; bool wasGround = _onGround;
            _py += _vy * step; _onGround = false;
            var ry = new RectangleF(_px, _py, Pw, Ph);

            foreach (var p in _level.Platforms) { if (ry.IntersectsWith(p)) { if (_vy > 0) { _py = p.Top - Ph; _vy = 0; _onGround = true; _lastWallSide = 0; } else if (_vy < 0) { _py = p.Bottom; _vy = 0; } ry.Y = _py; } }
            foreach (var obs in _level.Obstacles) { if (ry.IntersectsWith(obs.Rect)) { if (_vy > 0) { _py = obs.Rect.Top - Ph; _vy = 0; _onGround = true; _lastWallSide = 0; } else if (_vy < 0) { _py = obs.Rect.Bottom; _vy = 0; } ry.Y = _py; } }
            foreach (var mp in _level.MovingPlatforms) { if (ry.IntersectsWith(mp.Rect)) { if (_vy > 0) { _py = mp.Rect.Top - Ph; _vy = 0; _onGround = true; _lastWallSide = 0; } else if (_vy < 0) { _py = mp.Rect.Bottom; _vy = 0; } ry.Y = _py; } }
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
                        else { AddScore(20); GameProgress.AddCoins(2 + GameProgress.CoinBonusPerPickup); PlaySound(GameAudio.PlayCoin); }
                        SpawnParticles(qb.Rect.X + 18f, qb.Rect.Y, Color.Gold, 6);
                    }
                }
                ry.Y = _py;
            }

            if (wasGround && !_onGround && _vy >= 0f) _coyoteTimer = 0.12f;
            if (_jumpBufferTimer > 0f && (_onGround || _coyoteTimer > 0f || _wallSlideSide != 0)) TryJump();

            if (_py > VirtualHeight + 80f)
            {
                ApplyDamage(0f, 30);
                if (_gameOver) return;
                RespawnAtCheckpoint();
                return;
            }

            var pr = new RectangleF(_px, _py, Pw, Ph);
            foreach (var sp in _level.Springs) if (pr.IntersectsWith(sp.Rect) && _vy >= 0f) { _vy = sp.BounceVy; _onGround = false; PlaySound(GameAudio.PlayJump); SpawnParticles(sp.Rect.X + 24f, sp.Rect.Y, Color.LimeGreen, 6, 4f); }
            for (int i = 0; i < _level.Checkpoints.Count; i++) { var cp = _level.Checkpoints[i]; if (!cp.Activated && pr.IntersectsWith(cp.FlagRect)) { cp.Activated = true; _level.Checkpoints[i] = cp; _respawnX = cp.SpawnX; _respawnY = cp.SpawnY; AddScore(40); SpawnParticles(cp.FlagRect.X + 6f, cp.FlagRect.Y + 10f, Color.Lime, 8); } }
            foreach (var h in _level.Hazards) if (pr.IntersectsWith(h)) { ApplyDamage((pr.X + Pw * 0.5f) < (h.X + h.Width * 0.5f) ? -24f : 24f, 22); break; }
            for (int i = 0; i < _level.Coins.Count; i++)
            {
                var c = _level.Coins[i];
                if (!c.Collected && pr.IntersectsWith(c.Rect))
                {
                    c.Collected = true;
                    _level.Coins[i] = c;
                    if (c.Secret) _secretCoins++;
                    GameProgress.AddCoins((c.Secret ? 5 : 1) + GameProgress.CoinBonusPerPickup);
                    AddScore(c.Secret ? 35 : 10);
                    PlaySound(GameAudio.PlayCoin);
                    SpawnParticles(c.Rect.X + 11f, c.Rect.Y + 11f, c.Secret ? Color.Magenta : Color.Gold, 6, 3f);
                }
            }
            for (int i = 0; i < _level.PowerUps.Count; i++) { var pu = _level.PowerUps[i]; if (!pu.Collected && pr.IntersectsWith(pu.Rect)) { pu.Collected = true; _level.PowerUps[i] = pu; if (pu.Type == PowerUpType.Star) _starTimer = 6f; else ActivateShield(); AddScore(25); PlaySound(GameAudio.PlayCoin); } }

            for (int i = 0; i < _level.Enemies.Count; i++)
            {
                var en = _level.Enemies[i];
                if (!en.Alive) continue;
                if (en.HurtTimer > 0f) en.HurtTimer = Math.Max(0f, en.HurtTimer - dt);

                float dx = (_px + Pw * 0.5f) - (en.Rect.X + en.Rect.Width * 0.5f);
                float dy = (_py + Ph * 0.5f) - (en.Rect.Y + en.Rect.Height * 0.5f);
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                en.Aggroed = dist <= en.AggroRange;

                if (en.Aggroed)
                {
                    float moveDir = Math.Abs(dx) > 6f ? Math.Sign(dx) : 0f;
                    en.Rect.X = Math.Max(en.MinX, Math.Min(en.MaxX - en.Rect.Width, en.Rect.X + moveDir * en.SpeedX * step));
                    if (en.Flyer)
                    {
                        float targetY = Math.Max(140f, Math.Min(470f, _py - 6f));
                        en.FlyBaseY += (targetY - en.FlyBaseY) * Math.Min(1f, dt * 2.2f);
                        en.FlyPhase += en.FlySpeed * dt;
                        en.Rect.Y = en.FlyBaseY + (float)Math.Sin(en.FlyPhase) * en.FlyAmp;
                    }
                    else if (en.Hopper)
                    {
                        en.HopTimer -= dt;
                        if (en.HopTimer <= 0f && en.Rect.Y >= 480f) { en.Rect.Y -= 10f; en.HopTimer = 1.25f; }
                        if (en.Rect.Y < 482f) en.Rect.Y = Math.Min(482f, en.Rect.Y + 0.45f * step);
                    }
                }
                else if (en.Flyer)
                {
                    en.FlyPhase += en.FlySpeed * 0.5f * dt;
                    en.Rect.Y = en.FlyBaseY + (float)Math.Sin(en.FlyPhase) * 6f;
                }

                if (en.Shooter && en.Aggroed)
                {
                    en.ShootTimer -= dt;
                    if (en.ShootTimer <= 0f)
                    {
                        en.ShootTimer = 2.0f;
                        float pDir = _px < en.Rect.X ? -1f : 1f;
                        _projectiles.Add(new Projectile { Rect = new RectangleF(en.Rect.X + (pDir > 0 ? 38f : -12f), en.Rect.Y + 14f, 12, 12), Vx = pDir * 5.0f, Life = 3.5f, FromBoss = false });
                    }
                }

                _level.Enemies[i] = en;

                if (pr.IntersectsWith(en.Rect))
                {
                    bool stomped = prevVy > 0f && (pr.Bottom - prevVy * step) <= en.Rect.Top + 14f;
                    if (_starTimer > 0f || _dashTimer > 0f || stomped)
                    {
                        int dmg = (_dashTimer > 0f && GameProgress.DashThornsRank > 0) ? 2 : 1;
                        if (stomped && _starTimer <= 0f && _dashTimer <= 0f) _vy = -10.5f;
                        DamageEnemy(i, dmg, pr.X < en.Rect.X ? -1f : 1f, fromDashThorns: _dashTimer > 0f);
                        TriggerShake(0.09f, 4.5f, 0.03f);
                    }
                    else ApplyDamage(pr.X < en.Rect.X ? -28f : 28f, en.Shooter ? 24 : 20);
                }
            }

            if (_level.HasBoss && _level.BossHp > 0)
            {
                bool enraged = _level.BossHp <= _level.BossMaxHp / 2;
                if (enraged && !_level.BossSummoned)
                {
                    _level.BossSummoned = true;
                    float leftMin = _level.BossMinX + 20f;
                    float rightMax = _level.BossMaxX - 20f;
                    _level.Enemies.Add(new Enemy { Rect = new RectangleF(leftMin + 30f, 482f, 38f, 38f), HomeX = leftMin + 30f, HomeY = 482f, MinX = leftMin, MaxX = leftMin + 190f, SpeedX = 1.9f, AggroRange = 520f, Hp = 2, MaxHp = 2, CoinReward = 4, Alive = true });
                    _level.Enemies.Add(new Enemy { Rect = new RectangleF(rightMax - 68f, 482f, 38f, 38f), HomeX = rightMax - 68f, HomeY = 482f, MinX = rightMax - 190f, MaxX = rightMax, SpeedX = 1.9f, AggroRange = 520f, Hp = 2, MaxHp = 2, CoinReward = 4, Alive = true });
                    TriggerShake(0.22f, 6f);
                    SpawnParticles(_level.BossRect.X + 48f, _level.BossRect.Y + 48f, Color.Magenta, 16, 5f);
                }

                float speedMul = enraged ? 1.3f : 1.0f;
                _level.BossRect.X += _level.BossSpeedX * speedMul * step;
                if (_level.BossRect.X < _level.BossMinX) { _level.BossRect.X = _level.BossMinX; _level.BossSpeedX = Math.Abs(_level.BossSpeedX); }
                else if (_level.BossRect.Right > _level.BossMaxX) { _level.BossRect.X = _level.BossMaxX - _level.BossRect.Width; _level.BossSpeedX = -Math.Abs(_level.BossSpeedX); }

                if (_level.BossTelegraphTimer > 0f)
                {
                    _level.BossTelegraphTimer = Math.Max(0f, _level.BossTelegraphTimer - dt);
                    if (_level.BossTelegraphTimer == 0f)
                    {
                        float bDir = _px < _level.BossRect.X ? -1f : 1f;
                        _projectiles.Add(new Projectile
                        {
                            Rect = new RectangleF(_level.BossRect.X + (bDir > 0 ? _level.BossRect.Width : -16f), _level.BossRect.Y + 46f, 16, 16),
                            Vx = bDir * (enraged ? 6.4f : 4.9f),
                            Life = 4.0f,
                            FromBoss = true
                        });
                        _level.BossAttackTimer = enraged ? 1.2f : 1.75f;
                    }
                }
                else
                {
                    _level.BossAttackTimer -= dt;
                    if (_level.BossAttackTimer <= 0f && Math.Abs(_px - _level.BossRect.X) < 760f)
                        _level.BossTelegraphTimer = 0.35f;
                }

                if (pr.IntersectsWith(_level.BossRect))
                {
                    bool stomped = prevVy > 0f && (pr.Bottom - prevVy * step) <= _level.BossRect.Top + 20f;
                    if ((stomped || _dashTimer > 0f || _starTimer > 0f) && _level.BossHurtTimer <= 0f)
                    {
                        int dmg = (_dashTimer > 0f && GameProgress.DashThornsRank >= 2) ? 2 : 1;
                        _level.BossHp = Math.Max(0, _level.BossHp - dmg);
                        _level.BossHurtTimer = 0.55f;
                        _vy = -12.5f;
                        AddScore(120);
                        TriggerShake(0.18f, 7f, 0.04f);
                        SpawnParticles(_level.BossRect.X + 48f, _level.BossRect.Y + 20f, Color.OrangeRed, 14, 5f);
                        PlaySound(GameAudio.PlayHit);
                        if (_level.BossHp <= 0) CompleteLevel();
                    }
                    else if (_level.BossHurtTimer <= 0f)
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
                    if (_starTimer > 0f || _dashTimer > 0f || _hasShield) { if (_hasShield && _starTimer <= 0f && _dashTimer <= 0f) { ClearShield(); _invulnTimer = 0.6f; } SpawnParticles(pj.Rect.X, pj.Rect.Y, Color.Cyan, 6); }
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
                bool hit = false;

                for (int k = _projectiles.Count - 1; k >= 0; k--)
                {
                    if (pp.Rect.IntersectsWith(_projectiles[k].Rect))
                    {
                        SpawnParticles(_projectiles[k].Rect.X, _projectiles[k].Rect.Y, Color.Yellow, 6, 3f);
                        _projectiles.RemoveAt(k);
                        hit = true;
                        break;
                    }
                }

                if (!hit)
                {
                    for (int j = 0; j < _level.Enemies.Count; j++)
                    {
                        var en = _level.Enemies[j];
                        if (en.Alive && pp.Rect.IntersectsWith(en.Rect))
                        {
                            DamageEnemy(j, 2, pp.Vx >= 0 ? 1f : -1f);
                            hit = true;
                            break;
                        }
                    }
                }

                if (!hit && _level.HasBoss && _level.BossHp > 0 && pp.Rect.IntersectsWith(_level.BossRect))
                {
                    _level.BossHp--;
                    _level.BossHurtTimer = 0.25f;
                    _level.BossSpeedX = -_level.BossSpeedX;
                    AddScore(100);
                    SpawnParticles(pp.Rect.X, pp.Rect.Y, Color.OrangeRed, 12, 5f);
                    if (_level.BossHp <= 0) CompleteLevel();
                    hit = true;
                }

                if (hit || pp.Life <= 0f) _playerProjectiles.RemoveAt(i);
                else _playerProjectiles[i] = pp;
            }

            if (!_level.HasBoss && pr.IntersectsWith(_level.Goal)) CompleteLevel();

            float targetCam = Math.Max(0f, _px - VirtualWidth * 0.35f);
            _cameraX += (targetCam - _cameraX) * (1f - (float)Math.Pow(0.88, step));
        }

        private void DrawHpBar(Graphics g, float x, float y, float w, float h, int hp, int rallyHp, int maxHp)
        {
            float hpRatio = Math.Max(0f, Math.Min(1f, (float)hp / maxHp));
            float rallyRatio = Math.Max(0f, Math.Min(1f - hpRatio, (float)rallyHp / maxHp));

            g.FillRectangle(Brushes.Black, x, y, w, h);
            if (rallyRatio > 0f)
                g.FillRectangle(Brushes.Gold, x + w * hpRatio, y, w * rallyRatio, h);
            g.FillRectangle(Brushes.Crimson, x, y, w * hpRatio, h);
            g.DrawRectangle(Pens.White, x, y, w, h);
            g.DrawString($"HP {hp}/{maxHp}", _smallFont, _hudTextBrush, x + 8f, y + 1f);
        }

        private void DrawPauseOverlay(Graphics g)
        {
            EnsurePauseButtons();
            g.FillRectangle(_overlayBrush, 0, 0, VirtualWidth, VirtualHeight);

            var panel = new RectangleF(210f, 130f, 380f, 355f);
            using (var br = new LinearGradientBrush(panel, Color.FromArgb(64, 52, 46), Color.FromArgb(34, 27, 26), 90f))
            {
                g.FillRectangle(br, panel);
                g.DrawRectangle(_pauseBorderPen, panel.X, panel.Y, panel.Width, panel.Height);
            }

            g.DrawString("ПАУЗА", _titleFont, _hudTextBrush, 335f, 152f);

            for (int i = 0; i < _pauseButtons.Count; i++)
            {
                var b = _pauseButtons[i];
                var r = b.Rect;
                if (b.Hovered)
                    g.DrawRectangle(_pauseGlowPen, r.X - 2f, r.Y - 2f, r.Width + 4f, r.Height + 4f);

                using (var br = new LinearGradientBrush(
                    r,
                    b.Hovered ? Color.FromArgb(88, 76, 72) : Color.FromArgb(58, 48, 44),
                    b.Hovered ? Color.FromArgb(52, 44, 48) : Color.FromArgb(36, 29, 28),
                    90f))
                {
                    g.FillRectangle(br, r);
                }

                Pen border = b.Hovered ? _pauseGlowPen : _pauseBorderPen;
                g.DrawRectangle(border, r.X, r.Y, r.Width, r.Height);

                SizeF ts = g.MeasureString(b.Text, _pauseBtnFont);
                Brush tb = b.Hovered ? Brushes.Turquoise : _hudTextBrush;
                g.DrawString(b.Text, _pauseBtnFont, tb, r.X + (r.Width - ts.Width) * 0.5f, r.Y + (r.Height - ts.Height) * 0.5f + 1f);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(Color.FromArgb(10, 8, 22));

            RectangleF vp = GetViewportRect();
            float scale = vp.Width / VirtualWidth;

            var rootState = g.Save();
            g.TranslateTransform(vp.X, vp.Y);
            g.ScaleTransform(scale, scale);
            g.IntersectClip(new RectangleF(0f, 0f, VirtualWidth, VirtualHeight));

            g.SmoothingMode = SmoothingMode.None;
            if (_castleBg != null) _castleBg.Draw(g, _cameraX, _animTimer, VirtualWidth);
            else g.Clear(Color.FromArgb(14, 12, 28));

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sx = _shakeTimer > 0f ? (float)(_rng.NextDouble() * 2 - 1) * _shakeMagnitude : 0f;
            float sy = _shakeTimer > 0f ? (float)(_rng.NextDouble() * 2 - 1) * _shakeMagnitude : 0f;
            var worldState = g.Save();
            g.TranslateTransform(-_cameraX + sx, sy);

            float vl = _cameraX - 90f, vr = _cameraX + VirtualWidth + 90f;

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
                g.FillRectangle(_stoneBodyBrush, p);
                g.FillRectangle(_stoneTopBrush, p.X, p.Y, p.Width, 8f);
                g.DrawLine(_mossTrimPen, p.X, p.Y + 1f, p.Right, p.Y + 1f);
                g.DrawRectangle(_stoneOutlinePen, p.X, p.Y, p.Width, p.Height);
            }

            foreach (var obs in _level.Obstacles)
            {
                if (obs.Rect.Right < vl || obs.Rect.Left > vr) continue;
                if (obs.Kind == ObstacleKind.Tree)
                {
                    g.FillRectangle(_stoneBodyBrush, obs.Rect);
                    g.DrawRectangle(_stoneOutlinePen, obs.Rect.X, obs.Rect.Y, obs.Rect.Width, obs.Rect.Height);
                    g.FillEllipse(Brushes.DarkSlateGray, obs.Rect.X - 28f, obs.Rect.Y - 46f, obs.Rect.Width + 56f, 64f);
                    g.FillEllipse(Brushes.SlateGray, obs.Rect.X - 18f, obs.Rect.Y - 58f, obs.Rect.Width + 36f, 44f);
                }
                else if (obs.Kind == ObstacleKind.Log)
                {
                    g.FillRectangle(_stoneBodyBrush, obs.Rect);
                    g.DrawRectangle(_stoneOutlinePen, obs.Rect.X, obs.Rect.Y, obs.Rect.Width, obs.Rect.Height);
                    g.FillEllipse(Brushes.Gray, obs.Rect.Right - 14f, obs.Rect.Y + 3f, 12f, obs.Rect.Height - 6f);
                    g.DrawEllipse(_stoneOutlinePen, obs.Rect.Right - 11f, obs.Rect.Y + 8f, 6f, obs.Rect.Height - 16f);
                }
                else
                {
                    g.FillRectangle(_stoneTopBrush, obs.Rect);
                    g.DrawRectangle(_stoneOutlinePen, obs.Rect.X, obs.Rect.Y, obs.Rect.Width, obs.Rect.Height);
                    g.DrawLine(_stoneOutlinePen, obs.Rect.Left, obs.Rect.Top, obs.Rect.Right, obs.Rect.Bottom);
                }
            }

            foreach (var cp in _level.CrumblePlatforms) { if (cp.Broken || cp.Rect.Right < vl || cp.Rect.Left > vr) continue; float jx = cp.Triggered ? (float)(_rng.NextDouble() * 4 - 2) : 0f; g.FillRectangle(Brushes.DimGray, cp.Rect.X + jx, cp.Rect.Y, cp.Rect.Width, cp.Rect.Height); }
            foreach (var mp in _level.MovingPlatforms) { if (mp.Rect.Right < vl || mp.Rect.Left > vr) continue; g.FillRectangle(Brushes.SlateGray, mp.Rect); g.FillRectangle(Brushes.Turquoise, mp.Rect.X, mp.Rect.Y, mp.Rect.Width, 5f); }
            foreach (var sp in _level.Springs) { if (sp.Rect.Right < vl || sp.Rect.Left > vr) continue; g.FillRectangle(Brushes.MediumSeaGreen, sp.Rect); g.FillRectangle(Brushes.DarkSlateGray, sp.Rect.X, sp.Rect.Bottom - 5f, sp.Rect.Width, 5f); }
            foreach (var cp in _level.Checkpoints) { if (cp.FlagRect.Right < vl || cp.FlagRect.Left > vr) continue; g.FillRectangle(_hudTextBrush, cp.FlagRect.X, cp.FlagRect.Y, 6f, cp.FlagRect.Height); g.FillRectangle(cp.Activated ? Brushes.Turquoise : Brushes.Orange, cp.FlagRect.X + 6f, cp.FlagRect.Y, 26f, 20f); }
            foreach (var qb in _level.QuestionBlocks) { if (qb.Rect.Right < vl || qb.Rect.Left > vr) continue; var r = new RectangleF(qb.Rect.X, qb.Rect.Y - qb.BumpOffset, qb.Rect.Width, qb.Rect.Height); g.FillRectangle(qb.Used ? Brushes.DimGray : Brushes.Goldenrod, r); g.DrawRectangle(_qBorderPen, r.X, r.Y, r.Width, r.Height); if (!qb.Used) g.FillRectangle(Brushes.Black, r.X + 14f, r.Y + 8f, 8f, 16f); }
            foreach (var h in _level.Hazards) { if (h.Right < vl || h.Left > vr) continue; g.FillRectangle(Brushes.Black, h.X, h.Bottom - 6f, h.Width, 6f); for (float x = h.X; x < h.Right - 2f; x += 14f) { float w = Math.Min(14f, h.Right - x); g.FillPolygon(Brushes.Crimson, new[] { new PointF(x, h.Bottom - 4f), new PointF(x + w * 0.5f, h.Top), new PointF(x + w, h.Bottom - 4f) }); } }
            foreach (var c in _level.Coins) if (!c.Collected && c.Rect.Right >= vl && c.Rect.Left <= vr) g.FillEllipse(c.Secret ? Brushes.Magenta : Brushes.Gold, c.Rect);
            foreach (var pu in _level.PowerUps) { if (pu.Collected || pu.Rect.Right < vl || pu.Rect.Left > vr) continue; g.FillEllipse(pu.Type == PowerUpType.Star ? Brushes.Yellow : Brushes.Cyan, pu.Rect); g.DrawEllipse(pu.Type == PowerUpType.Star ? _starPen : _shieldPen, pu.Rect); }

            if (!_level.HasBoss)
            {
                g.FillRectangle(_hudTextBrush, _level.Goal.X, _level.Goal.Y, 10f, _level.Goal.Height);
                g.FillRectangle(Brushes.Turquoise, _level.Goal.X + 10f, _level.Goal.Y, 34f, 26f);
            }

            foreach (var en in _level.Enemies)
            {
                if (!en.Alive || en.Rect.Right < vl || en.Rect.Left > vr) continue;
                if (en.Flyer)
                {
                    float wing = (float)Math.Sin(_animTimer * 22f + en.FlyPhase) * 8f;
                    g.FillEllipse(en.HurtTimer > 0f ? Brushes.White : Brushes.Gold, en.Rect);
                    g.FillEllipse(Brushes.White, en.Rect.X - 8f, en.Rect.Y + 4f + wing, 14f, 12f);
                    g.FillEllipse(Brushes.White, en.Rect.Right - 6f, en.Rect.Y + 4f - wing, 14f, 12f);
                    g.FillRectangle(Brushes.Black, en.Rect.X + 11f, en.Rect.Y + 11f, 5f, 5f);
                    g.FillRectangle(Brushes.Black, en.Rect.X + 24f, en.Rect.Y + 11f, 5f, 5f);
                }
                else
                {
                    float bob = _onGround ? 0f : (float)Math.Sin(_animTimer * 12f) * 3f;
                    Brush eb = en.HurtTimer > 0f ? Brushes.White : (en.Shooter ? Brushes.DarkViolet : (en.Hopper ? Brushes.DarkRed : Brushes.Crimson));
                    g.FillRectangle(eb, en.Rect.X, en.Rect.Y + bob, en.Rect.Width, en.Rect.Height);
                    if (en.Aggroed) g.DrawRectangle(Pens.Orange, en.Rect.X - 2f, en.Rect.Y + bob - 2f, en.Rect.Width + 4f, en.Rect.Height + 4f);
                }

                float ratio = Math.Max(0f, (float)en.Hp / Math.Max(1, en.MaxHp));
                g.FillRectangle(Brushes.Black, en.Rect.X, en.Rect.Y - 10f, en.Rect.Width, 5f);
                g.FillRectangle(en.Aggroed ? Brushes.OrangeRed : Brushes.LimeGreen, en.Rect.X, en.Rect.Y - 10f, en.Rect.Width * ratio, 5f);
            }

            if (_level.HasBoss && _level.BossHp > 0)
            {
                Brush bossBrush = _level.BossHurtTimer > 0f ? Brushes.White : (_level.BossTelegraphTimer > 0f ? Brushes.Orange : (_level.BossHp <= _level.BossMaxHp / 2 ? Brushes.DarkRed : Brushes.Maroon));
                g.FillRectangle(bossBrush, _level.BossRect);
                g.DrawRectangle(Pens.Gold, _level.BossRect.X, _level.BossRect.Y, _level.BossRect.Width, _level.BossRect.Height);
                g.FillRectangle(Brushes.Yellow, _level.BossRect.X + 18f, _level.BossRect.Y + 24f, 16f, 16f);
                g.FillRectangle(Brushes.Yellow, _level.BossRect.X + 62f, _level.BossRect.Y + 24f, 16f, 16f);
            }

            foreach (var pj in _projectiles) g.FillEllipse(pj.FromBoss ? Brushes.OrangeRed : Brushes.Yellow, pj.Rect);
            foreach (var pp in _playerProjectiles) g.FillEllipse(Brushes.Orange, pp.Rect);

            if (!(_invulnTimer > 0f && ((int)(_invulnTimer * 16f) % 2 == 0)))
            {
                Color accent = _fortifyTimer > 0f
                    ? Color.LimeGreen
                    : (_hasShield ? Color.Cyan : (_starTimer > 0f ? Color.Gold : (_dashTimer > 0f ? Color.Aqua : Color.Turquoise)));

                HeroRenderer.Draw(
                    g,
                    _px,
                    _py,
                    _facing,
                    _vx,
                    _vy,
                    _onGround,
                    _dashTimer > 0f,
                    _wallSlideSide != 0,
                    _animTimer,
                    accent
                );

                if (_hasShield) g.DrawEllipse(_shieldPen, _px - 6f, _py - 6f, Pw + 12f, Ph + 12f);
                if (_fortifyTimer > 0f) g.DrawRectangle(_fortifyPen, _px - 3f, _py - 3f, Pw + 6f, Ph + 6f);
            }

            if (_attackTimer > 0f)
            {
                float startAngle = _facing > 0 ? -65f : 115f;
                var arcRect = new RectangleF(_facing > 0 ? _px - 10f : _px - 54f, _py - 12f, 98f, Ph + 24f);
                _slashPen.Color = _parryWindowTimer > 0f ? Color.Cyan : Color.White;
                g.DrawArc(_slashPen, arcRect, startAngle, 130f);
            }

            foreach (var pt in _particles) { _particleBrush.Color = pt.Color; g.FillRectangle(_particleBrush, pt.X, pt.Y, pt.Size, pt.Size); }
            g.Restore(worldState);

            float progress = Math.Max(0f, Math.Min(1f, _px / Math.Max(1f, _level.Goal.X)));
            g.FillRectangle(Brushes.Black, 200f, 10f, 400f, 8f);
            g.FillRectangle(Brushes.Turquoise, 200f, 10f, 400f * progress, 8f);

            DrawHpBar(g, 14f, 24f, 160f, 22f, _hp, _rallyHp, MaxHp);
            string buffs = (_hasShield ? $" [ЩИТ {_shieldTimer:0.0}s]" : "") + (_fortifyTimer > 0f ? $" [СТОЙКОСТЬ {_fortifyTimer:0.0}s]" : "") + (_starTimer > 0f ? $" [ЗВЕЗДА {_starTimer:0.0}s]" : "");
            string comboText = _comboCount > 1 ? $"  x{_comboCount}" : "";
            g.DrawString($"L{_currentLevel}/{MaxLevels}  Очки: {_score}{comboText}  Броня:-{GameProgress.ArmorRank * 12}%{buffs}", _hudFont, _hudTextBrush, 184f, 24f);
            g.DrawString($"Монеты: {GameProgress.Coins}  [J/X/ЛКМ] Удар  [1] ➕x{GameProgress.ExtraHearts}  [2] 🛡️x{GameProgress.ShieldCharges}  [3] 🔰x{GameProgress.FortifyCharges}  [F] 🔥x{GameProgress.FireballCharges}", _smallFont, Brushes.Gold, 14f, 52f);

            if (_level.HasBoss && _level.BossHp > 0)
            {
                float hpRatio = Math.Max(0f, (float)_level.BossHp / Math.Max(1, _level.BossMaxHp));
                g.FillRectangle(Brushes.DarkSlateGray, 200f, 76f, 400f, 14f);
                g.FillRectangle(Brushes.Crimson, 200f, 76f, 400f * hpRatio, 14f);
                g.DrawString($"БОСС: {_level.BossHp}/{_level.BossMaxHp}", _smallFont, Brushes.Gold, 352f, 75f);
            }

            if (_gameOver)
            {
                g.FillRectangle(_overlayBrush, 0, 0, VirtualWidth, VirtualHeight);
                g.DrawString("GAME OVER", _titleFont, Brushes.Yellow, 295f, 210f);
                g.DrawString("R — Рестарт   |   M — В меню", _hudFont, _hudTextBrush, 250f, 270f);
            }
            else if (_won)
            {
                g.FillRectangle(_overlayBrush, 0, 0, VirtualWidth, VirtualHeight);
                g.DrawString(_campaignFinished ? "БОСС ПОВЕРЖЕН! ИГРА ПРОЙДЕНА!" : $"УРОВЕНЬ {_currentLevel} ПРОЙДЕН!", _titleFont, Brushes.Lime, _campaignFinished ? 115f : 220f, 195f);
                g.DrawString($"Счёт: {_score}   Звёзды: {_secretCoins}/{_totalSecrets}", _hudFont, Brushes.Gold, 275f, 250f);
                g.DrawString(_campaignFinished ? "R — Заново   |   M — В меню" : "N — Дальше   |   R — Рестарт   |   M — В меню", _hudFont, _hudTextBrush, 185f, 295f);
            }
            else if (_paused)
            {
                DrawPauseOverlay(g);
            }

            g.Restore(rootState);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.F11) { ToggleFullscreen(); e.Handled = true; return; }
            if (e.KeyCode == Keys.Escape && !_gameOver && !_won)
            {
                _paused = !_paused;
                _left = _right = _jumpHeld = false;
                if (!_paused) Cursor = Cursors.Default;
                _lastFrameSeconds = _stopwatch.Elapsed.TotalSeconds;
                Invalidate();
                return;
            }
            if (_paused)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { _paused = false; Cursor = Cursors.Default; _lastFrameSeconds = _stopwatch.Elapsed.TotalSeconds; }
                else if (e.KeyCode == Keys.R) ResetLevel(_currentLevel);
                else if (e.KeyCode == Keys.M) { _closingFromUi = true; Close(); }
                return;
            }
            if (e.KeyCode == Keys.A || e.KeyCode == Keys.Left) _left = true;
            if (e.KeyCode == Keys.D || e.KeyCode == Keys.Right) _right = true;
            if (e.KeyCode == Keys.E) TryDash();
            if (e.KeyCode == Keys.J || e.KeyCode == Keys.X) TryMeleeAttack();
            if (e.KeyCode == Keys.D1 && !_gameOver && !_won && _hp < MaxHp && GameProgress.UseHeart())
            {
                _hp = Math.Min(MaxHp, _hp + 35);
                _rallyHp = Math.Min(_rallyHp, MaxHp - _hp);
                SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Lime, 10, 3f);
            }
            if (e.KeyCode == Keys.D2 && !_gameOver && !_won && !_hasShield && GameProgress.UseShield())
            {
                ActivateShield();
                SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Cyan, 10, 3f);
            }
            if (e.KeyCode == Keys.D3 && !_gameOver && !_won && GameProgress.UseFortify())
            {
                _fortifyTimer = Math.Max(_fortifyTimer, FortifyDuration);
                SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.LimeGreen, 10, 3f);
            }
            if (e.KeyCode == Keys.F && !_gameOver && !_won && GameProgress.UseFireball())
            {
                _playerProjectiles.Add(new Projectile
                {
                    Rect = new RectangleF(_px + (_facing > 0 ? Pw : -14f), _py + 14f, 14f, 14f),
                    Vx = _facing * 9.5f,
                    Life = 2.2f,
                    FromBoss = false
                });
                PlaySound(GameAudio.PlayDash);
            }
            if (e.KeyCode == Keys.Space && !_jumpHeld && !_gameOver && !_won) { _jumpBufferTimer = 0.12f; TryJump(); }
            if (e.KeyCode == Keys.R) ResetLevel(_currentLevel);
            if (e.KeyCode == Keys.N && _won && _currentLevel < MaxLevels) ResetLevel(_currentLevel + 1);
            if (e.KeyCode == Keys.M) { _closingFromUi = true; Close(); }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.A || e.KeyCode == Keys.Left) _left = false;
            if (e.KeyCode == Keys.D || e.KeyCode == Keys.Right) _right = false;
            if (e.KeyCode == Keys.Space) _jumpHeld = false;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop(); _timer.Dispose(); _stopwatch.Stop(); _castleBg?.Dispose();
            _hudFont.Dispose(); _smallFont.Dispose(); _titleFont.Dispose(); _pauseBtnFont.Dispose();
            _starPen.Dispose(); _shieldPen.Dispose(); _fortifyPen.Dispose(); _qBorderPen.Dispose(); _slashPen.Dispose();
            _stoneOutlinePen.Dispose(); _mossTrimPen.Dispose(); _pauseGlowPen.Dispose(); _pauseBorderPen.Dispose();
            _overlayBrush.Dispose(); _stoneBodyBrush.Dispose(); _stoneTopBrush.Dispose(); _hudTextBrush.Dispose(); _particleBrush.Dispose();
            base.OnFormClosed(e);
        }
    }
}
