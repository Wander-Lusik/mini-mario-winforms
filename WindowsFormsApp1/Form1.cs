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
        private const int TargetFps = 60;
        private const float VirtualWidth = 800f;
        private const float VirtualHeight = 600f;

        private readonly Timer _timer;
        private readonly Stopwatch _stopwatch = new Stopwatch();
        private readonly Random _rng = new Random();
        private double _lastFrameSeconds;

        private bool _isFullscreen;
        private FormBorderStyle _prevBorder = FormBorderStyle.Sizable;
        private FormWindowState _prevState = FormWindowState.Normal;

        private float _px, _py, _vx, _vy, _respawnX, _respawnY;
        private const float Pw = 34f, Ph = 42f;
        private bool _onGround, _left, _right, _jumpHeld, _hasShield, _paused, _gameOver, _won, _campaignFinished;
        private int _facing = 1, _wallSlideSide, _lastWallSide, _score, _lives = 3, _currentLevel = 1, _secretCoins, _totalSecrets;
        private float _coyoteTimer, _jumpBufferTimer, _wallJumpLockTimer, _cameraX, _shakeTimer, _shakeMagnitude, _invulnTimer, _starTimer, _hitStopTimer, _animTimer;
        private float _dashTimer, _dashCooldown, _dashDir;

        private LevelDefinition _level;
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly List<Particle> _particles = new List<Particle>();

        private readonly Font _hudFont = new Font("Consolas", 14f, FontStyle.Bold);
        private readonly Font _titleFont = new Font("Consolas", 26f, FontStyle.Bold);
        private readonly Pen _starPen = new Pen(Color.OrangeRed, 2f);
        private readonly Pen _shieldPen = new Pen(Color.Cyan, 3f);
        private readonly Pen _qBorderPen = new Pen(Color.SaddleBrown, 2f);
        private readonly SolidBrush _overlayBrush = new SolidBrush(Color.FromArgb(175, Color.Black));
        private readonly SolidBrush _hillBackBrush = new SolidBrush(Color.FromArgb(110, 175, 225));
        private readonly SolidBrush _hillFrontBrush = new SolidBrush(Color.FromArgb(80, 150, 115));
        private readonly SolidBrush _particleBrush = new SolidBrush(Color.White);
        private Bitmap _bgCache;

        private int _frames, _fps;
        private double _fpsTimer;

        public Form1(int level = 1)
        {
            InitializeComponent();
            DoubleBuffered = true;
            KeyPreview = true;
            ClientSize = new Size(800, 600);

            GameProgress.Load();
            BuildBackgroundCache();
            ResetLevel(level);

            _stopwatch.Start();
            _lastFrameSeconds = _stopwatch.Elapsed.TotalSeconds;
            _timer = new Timer { Interval = 1 };
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }

        private RectangleF GetViewportRect()
        {
            float cw = Math.Max(1f, ClientSize.Width);
            float ch = Math.Max(1f, ClientSize.Height);
            float scale = Math.Min(cw / VirtualWidth, ch / VirtualHeight);
            float vw = VirtualWidth * scale;
            float vh = VirtualHeight * scale;
            float vx = (cw - vw) * 0.5f;
            float vy = (ch - vh) * 0.5f;
            return new RectangleF(vx, vy, vw, vh);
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
            if (ClientSize.Width > 0 && ClientSize.Height > 0)
            {
                Invalidate();
            }
        }

        private void BuildBackgroundCache()
        {
            _bgCache?.Dispose();
            int w = (int)VirtualWidth;
            int h = (int)VirtualHeight;
            _bgCache = new Bitmap(w, h);
            using (var g = Graphics.FromImage(_bgCache))
            {
                g.SmoothingMode = SmoothingMode.None;
                g.Clear(Color.CornflowerBlue);
                g.FillRectangle(_hillBackBrush, 0, 390, w, 130);
                g.FillRectangle(_hillFrontBrush, 0, 465, w, 135);
            }
        }

        private void ResetLevel(int level)
        {
            _currentLevel = Math.Max(1, Math.Min(3, level));
            _level = LevelData.Create(_currentLevel);
            _projectiles.Clear();
            _particles.Clear();

            _respawnX = 80f; _respawnY = 420f;
            _px = _respawnX; _py = _respawnY;
            _vx = _vy = _cameraX = _shakeTimer = _invulnTimer = _starTimer = _hitStopTimer = _dashTimer = _dashCooldown = 0f;
            _onGround = _hasShield = _paused = _gameOver = _won = _campaignFinished = false;
            _facing = 1; _score = 0; _lives = 3; _secretCoins = 0; _totalSecrets = 0;
            foreach (var c in _level.Coins) if (c.Secret) _totalSecrets++;

            Text = $"Mini Mario — Уровень {_currentLevel} | Рекорд: {GameProgress.BestScore} | FPS: {_fps}";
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

        private void TriggerShake(float dur, float mag, float hitStop = 0f)
        {
            _shakeTimer = Math.Max(_shakeTimer, dur);
            _shakeMagnitude = Math.Max(_shakeMagnitude, mag);
            _hitStopTimer = Math.Max(_hitStopTimer, hitStop);
        }

        private void ApplyDamage(float knockbackX)
        {
            if (_starTimer > 0f || _invulnTimer > 0f || _dashTimer > 0f) return;
            GameAudio.PlayHit();
            if (_hasShield)
            {
                _hasShield = false; _invulnTimer = 0.9f; _vy = -8.5f; _px += knockbackX * 1.4f;
                TriggerShake(0.15f, 6f, 0.05f);
                SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Cyan, 10);
                return;
            }
            _lives--; _invulnTimer = 1.5f; _vy = -8.5f; _px += knockbackX;
            TriggerShake(0.2f, 8f, 0.06f);
            SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Crimson, 12);
            if (_lives <= 0) { _lives = 0; _gameOver = true; }
        }

        private void TryDash()
        {
            if (_dashCooldown > 0f || _dashTimer > 0f || _gameOver || _won || _paused) return;
            _dashDir = (_right ? 1 : 0) - (_left ? 1 : 0);
            if (_dashDir == 0) _dashDir = _facing;
            _facing = (int)_dashDir;
            _dashTimer = 0.16f;
            _dashCooldown = 0.85f;
            _vy = 0f;
            GameAudio.PlayDash();
            SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Aqua, 8, 3f);
        }

        private void TryJump()
        {
            if (_onGround || _coyoteTimer > 0f)
            {
                _vy = -13.5f; _onGround = false; _coyoteTimer = _jumpBufferTimer = 0f; _jumpHeld = true;
                GameAudio.PlayJump();
                SpawnParticles(_px + Pw * 0.5f, _py + Ph, Color.WhiteSmoke, 4, 2.2f);
                return;
            }
            int wallSide = _wallSlideSide != 0 ? _wallSlideSide : _lastWallSide;
            if (wallSide != 0)
            {
                _vy = -13f; _vx = -wallSide * 8.2f; _facing = -wallSide; _wallJumpLockTimer = 0.16f; _jumpBufferTimer = 0f; _wallSlideSide = _lastWallSide = 0; _jumpHeld = true;
                GameAudio.PlayJump();
                SpawnParticles(_px + (wallSide > 0 ? Pw : 0f), _py + Ph * 0.5f, Color.White, 5, 2.5f);
            }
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
                Text = $"Mini Mario — Уровень {_currentLevel} | Рекорд: {GameProgress.BestScore} | FPS: {_fps}";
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
            if (_dashCooldown > 0f) _dashCooldown = Math.Max(0f, _dashCooldown - dt);
            if (_wallJumpLockTimer > 0f) _wallJumpLockTimer = Math.Max(0f, _wallJumpLockTimer - dt);
            if (_coyoteTimer > 0f) _coyoteTimer = Math.Max(0f, _coyoteTimer - dt);
            if (_jumpBufferTimer > 0f) _jumpBufferTimer = Math.Max(0f, _jumpBufferTimer - dt);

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
                _vx = _dashDir * 13.5f;
                SpawnParticles(_px + Pw * 0.5f, _py + Ph * 0.5f, Color.Cyan, 1, 1.0f);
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
            foreach (var mp in _level.MovingPlatforms) { if (ry.IntersectsWith(mp.Rect)) { if (_vy > 0) { _py = mp.Rect.Top - Ph; _vy = 0; _onGround = true; _lastWallSide = 0; } else if (_vy < 0) { _py = mp.Rect.Bottom; _vy = 0; } ry.Y = _py; } }
            for (int i = 0; i < _level.CrumblePlatforms.Count; i++)
            {
                var cp = _level.CrumblePlatforms[i];
                if (!cp.Broken && ry.IntersectsWith(cp.Rect) && _vy >= 0)
                {
                    _py = cp.Rect.Top - Ph; _vy = 0; _onGround = true; _lastWallSide = 0; ry.Y = _py;
                    if (!cp.Triggered) { cp.Triggered = true; cp.Timer = 0.5f; _level.CrumblePlatforms[i] = cp; }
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
                        else { AddScore(20); GameAudio.PlayCoin(); }
                        SpawnParticles(qb.Rect.X + 18f, qb.Rect.Y, Color.Gold, 6);
                    }
                }
                ry.Y = _py;
            }

            if (wasGround && !_onGround && _vy >= 0f) _coyoteTimer = 0.11f;
            if (_jumpBufferTimer > 0f && (_onGround || _coyoteTimer > 0f || _wallSlideSide != 0)) TryJump();

            if (_py > VirtualHeight + 80f)
            {
                _lives--; TriggerShake(0.2f, 9f); GameAudio.PlayHit();
                if (_lives <= 0) { _lives = 0; _gameOver = true; return; }
                _px = _respawnX; _py = _respawnY; _vx = _vy = 0f; _cameraX = Math.Max(0f, _px - VirtualWidth * 0.35f); _wallSlideSide = _lastWallSide = 0; _invulnTimer = 1.5f;
                return;
            }

            var pr = new RectangleF(_px, _py, Pw, Ph);
            foreach (var sp in _level.Springs) if (pr.IntersectsWith(sp.Rect) && _vy >= 0f) { _vy = sp.BounceVy; _onGround = false; GameAudio.PlayJump(); SpawnParticles(sp.Rect.X + 24f, sp.Rect.Y, Color.LimeGreen, 6, 4f); }
            for (int i = 0; i < _level.Checkpoints.Count; i++) { var cp = _level.Checkpoints[i]; if (!cp.Activated && pr.IntersectsWith(cp.FlagRect)) { cp.Activated = true; _level.Checkpoints[i] = cp; _respawnX = cp.SpawnX; _respawnY = cp.SpawnY; AddScore(40); SpawnParticles(cp.FlagRect.X + 6f, cp.FlagRect.Y + 10f, Color.Lime, 8); } }
            foreach (var h in _level.Hazards) if (pr.IntersectsWith(h)) { ApplyDamage((pr.X + Pw * 0.5f) < (h.X + h.Width * 0.5f) ? -24f : 24f); break; }
            for (int i = 0; i < _level.Coins.Count; i++) { var c = _level.Coins[i]; if (!c.Collected && pr.IntersectsWith(c.Rect)) { c.Collected = true; _level.Coins[i] = c; if (c.Secret) _secretCoins++; AddScore(c.Secret ? 35 : 10); GameAudio.PlayCoin(); SpawnParticles(c.Rect.X + 11f, c.Rect.Y + 11f, c.Secret ? Color.Magenta : Color.Gold, 6, 3f); } }
            for (int i = 0; i < _level.PowerUps.Count; i++) { var pu = _level.PowerUps[i]; if (!pu.Collected && pr.IntersectsWith(pu.Rect)) { pu.Collected = true; _level.PowerUps[i] = pu; if (pu.Type == PowerUpType.Star) _starTimer = 6f; else _hasShield = true; AddScore(25); GameAudio.PlayCoin(); } }

            for (int i = 0; i < _level.Enemies.Count; i++)
            {
                var en = _level.Enemies[i];
                if (!en.Alive) continue;
                en.Rect.X += en.SpeedX * step;
                if (en.Rect.X < en.MinX) { en.Rect.X = en.MinX; en.SpeedX = Math.Abs(en.SpeedX); }
                else if (en.Rect.Right > en.MaxX) { en.Rect.X = en.MaxX - en.Rect.Width; en.SpeedX = -Math.Abs(en.SpeedX); }
                if (en.Hopper) { en.HopTimer -= dt; if (en.HopTimer <= 0f && en.Rect.Y >= 480f) { en.Rect.Y -= 8f; en.HopTimer = 1.6f; } if (en.Rect.Y < 482f) en.Rect.Y = Math.Min(482f, en.Rect.Y + 0.35f * step); }
                if (en.Shooter)
                {
                    en.ShootTimer -= dt;
                    if (en.ShootTimer <= 0f)
                    {
                        en.ShootTimer = 2.1f;
                        float pDir = _px < en.Rect.X ? -1f : 1f;
                        _projectiles.Add(new Projectile { Rect = new RectangleF(en.Rect.X + (pDir > 0 ? 38f : -12f), en.Rect.Y + 14f, 12, 12), Vx = pDir * 5.2f, Life = 3.5f });
                    }
                }
                if (pr.IntersectsWith(en.Rect))
                {
                    bool stomped = prevVy > 0f && (pr.Bottom - prevVy * step) <= en.Rect.Top + 12f;
                    if (_starTimer > 0f || _dashTimer > 0f || stomped)
                    {
                        en.Alive = false;
                        if (stomped && _starTimer <= 0f && _dashTimer <= 0f) _vy = -10.5f;
                        AddScore(50); TriggerShake(0.09f, 4.5f, 0.03f); SpawnParticles(en.Rect.X + 19f, en.Rect.Y + 19f, Color.Crimson, 9, 4.5f);
                    }
                    else ApplyDamage(pr.X < en.Rect.X ? -28f : 28f);
                }
                _level.Enemies[i] = en;
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var pj = _projectiles[i];
                pj.Rect.X += pj.Vx * step; pj.Life -= dt;
                if (pj.Life <= 0f) { _projectiles.RemoveAt(i); continue; }
                if (pr.IntersectsWith(pj.Rect))
                {
                    if (_starTimer > 0f || _dashTimer > 0f || _hasShield) { if (_hasShield && _starTimer <= 0f && _dashTimer <= 0f) { _hasShield = false; _invulnTimer = 0.6f; } SpawnParticles(pj.Rect.X, pj.Rect.Y, Color.Cyan, 6); }
                    else ApplyDamage(pj.Vx > 0 ? 22f : -22f);
                    _projectiles.RemoveAt(i); continue;
                }
                _projectiles[i] = pj;
            }

            if (pr.IntersectsWith(_level.Goal))
            {
                _won = true;
                _campaignFinished = _currentLevel == 3;
                AddScore(100);
                GameProgress.RecordLevelScore(_currentLevel, _score, true, _secretCoins, _totalSecrets);
                GameAudio.PlayWin();
                SpawnParticles(_level.Goal.X + 20f, _level.Goal.Y + 30f, Color.Lime, 14, 5.5f);
            }

            float targetCam = Math.Max(0f, _px - VirtualWidth * 0.35f);
            _cameraX += (targetCam - _cameraX) * (1f - (float)Math.Pow(0.88, step));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(Color.Black);

            RectangleF vp = GetViewportRect();
            float scale = vp.Width / VirtualWidth;

            var rootState = g.Save();
            g.TranslateTransform(vp.X, vp.Y);
            g.ScaleTransform(scale, scale);
            g.IntersectClip(new RectangleF(0f, 0f, VirtualWidth, VirtualHeight));

            g.SmoothingMode = SmoothingMode.None;
            if (_bgCache != null) g.DrawImageUnscaled(_bgCache, 0, 0); else g.Clear(Color.CornflowerBlue);

            float sx = _shakeTimer > 0f ? (float)(_rng.NextDouble() * 2 - 1) * _shakeMagnitude : 0f;
            float sy = _shakeTimer > 0f ? (float)(_rng.NextDouble() * 2 - 1) * _shakeMagnitude : 0f;
            var worldState = g.Save();
            g.TranslateTransform(-_cameraX + sx, sy);

            float vl = _cameraX - 80f, vr = _cameraX + VirtualWidth + 80f;
            foreach (var p in _level.Platforms) { if (p.Right < vl || p.Left > vr) continue; g.FillRectangle(Brushes.SaddleBrown, p); g.FillRectangle(Brushes.ForestGreen, p.X, p.Y, p.Width, 8f); }
            foreach (var cp in _level.CrumblePlatforms) { if (cp.Broken || cp.Rect.Right < vl || cp.Rect.Left > vr) continue; float jx = cp.Triggered ? (float)(_rng.NextDouble() * 4 - 2) : 0f; g.FillRectangle(Brushes.SandyBrown, cp.Rect.X + jx, cp.Rect.Y, cp.Rect.Width, cp.Rect.Height); }
            foreach (var mp in _level.MovingPlatforms) { if (mp.Rect.Right < vl || mp.Rect.Left > vr) continue; g.FillRectangle(Brushes.SlateGray, mp.Rect); g.FillRectangle(Brushes.LightSkyBlue, mp.Rect.X, mp.Rect.Y, mp.Rect.Width, 5f); }
            foreach (var sp in _level.Springs) { if (sp.Rect.Right < vl || sp.Rect.Left > vr) continue; g.FillRectangle(Brushes.LimeGreen, sp.Rect); g.FillRectangle(Brushes.DarkGreen, sp.Rect.X, sp.Rect.Bottom - 5f, sp.Rect.Width, 5f); }
            foreach (var cp in _level.Checkpoints) { if (cp.FlagRect.Right < vl || cp.FlagRect.Left > vr) continue; g.FillRectangle(Brushes.White, cp.FlagRect.X, cp.FlagRect.Y, 6f, cp.FlagRect.Height); g.FillRectangle(cp.Activated ? Brushes.Lime : Brushes.Orange, cp.FlagRect.X + 6f, cp.FlagRect.Y, 26f, 20f); }
            foreach (var qb in _level.QuestionBlocks) { if (qb.Rect.Right < vl || qb.Rect.Left > vr) continue; var r = new RectangleF(qb.Rect.X, qb.Rect.Y - qb.BumpOffset, qb.Rect.Width, qb.Rect.Height); g.FillRectangle(qb.Used ? Brushes.Gray : Brushes.Gold, r); g.DrawRectangle(_qBorderPen, r.X, r.Y, r.Width, r.Height); if (!qb.Used) g.FillRectangle(Brushes.SaddleBrown, r.X + 14f, r.Y + 8f, 8f, 16f); }
            foreach (var h in _level.Hazards) { if (h.Right < vl || h.Left > vr) continue; g.FillRectangle(Brushes.DarkSlateGray, h.X, h.Bottom - 6f, h.Width, 6f); for (float x = h.X; x < h.Right - 2f; x += 14f) { float w = Math.Min(14f, h.Right - x); g.FillPolygon(Brushes.OrangeRed, new[] { new PointF(x, h.Bottom - 4f), new PointF(x + w * 0.5f, h.Top), new PointF(x + w, h.Bottom - 4f) }); } }
            foreach (var c in _level.Coins) if (!c.Collected && c.Rect.Right >= vl && c.Rect.Left <= vr) g.FillEllipse(c.Secret ? Brushes.Magenta : Brushes.Gold, c.Rect);
            foreach (var pu in _level.PowerUps) { if (pu.Collected || pu.Rect.Right < vl || pu.Rect.Left > vr) continue; g.FillEllipse(pu.Type == PowerUpType.Star ? Brushes.Yellow : Brushes.Cyan, pu.Rect); g.DrawEllipse(pu.Type == PowerUpType.Star ? _starPen : _shieldPen, pu.Rect); }

            g.FillRectangle(Brushes.White, _level.Goal.X, _level.Goal.Y, 10f, _level.Goal.Height);
            g.FillRectangle(Brushes.LimeGreen, _level.Goal.X + 10f, _level.Goal.Y, 34f, 26f);

            foreach (var en in _level.Enemies)
            {
                if (!en.Alive || en.Rect.Right < vl || en.Rect.Left > vr) continue;
                float bob = _onGround ? 0f : (float)Math.Sin(_animTimer * 12f) * 3f;
                Brush eb = en.Shooter ? Brushes.DarkViolet : (en.Hopper ? Brushes.DarkRed : Brushes.Crimson);
                g.FillRectangle(eb, en.Rect.X, en.Rect.Y + bob, en.Rect.Width, en.Rect.Height);
            }
            foreach (var pj in _projectiles) g.FillEllipse(Brushes.Yellow, pj.Rect);

            if (!(_invulnTimer > 0f && ((int)(_invulnTimer * 16f) % 2 == 0)))
            {
                float leg = (_onGround && Math.Abs(_vx) > 0.2f) ? (float)Math.Sin(_animTimer * 18f) * 5f : 0f;
                Brush body = _dashTimer > 0f ? Brushes.Cyan : (_starTimer > 0f ? (((int)(_starTimer * 14f) % 2 == 0) ? Brushes.Gold : Brushes.OrangeRed) : Brushes.DodgerBlue);
                g.FillRectangle(body, _px, _py, Pw, Ph - 6f);
                g.FillRectangle(Brushes.Navy, _px + 4f + leg, _py + Ph - 8f, 10f, 8f);
                g.FillRectangle(Brushes.Navy, _px + Pw - 14f - leg, _py + Ph - 8f, 10f, 8f);
                g.FillRectangle(Brushes.White, _facing > 0 ? _px + Pw - 11f : _px + 3f, _py + 8f, 8f, 8f);
                if (_hasShield) g.DrawEllipse(_shieldPen, _px - 6f, _py - 6f, Pw + 12f, Ph + 12f);
            }

            foreach (var pt in _particles) { _particleBrush.Color = pt.Color; g.FillRectangle(_particleBrush, pt.X, pt.Y, pt.Size, pt.Size); }
            g.Restore(worldState);

            float progress = Math.Max(0f, Math.Min(1f, _px / Math.Max(1f, _level.Goal.X)));
            g.FillRectangle(Brushes.DimGray, 200f, 10f, 400f, 8f);
            g.FillRectangle(Brushes.LimeGreen, 200f, 10f, 400f * progress, 8f);

            string buffs = (_hasShield ? " [ЩИТ]" : "") + (_starTimer > 0f ? $" [ЗВЕЗДА {_starTimer:0.0}s]" : "") + (_dashCooldown <= 0f ? " [DASH]" : "");
            g.DrawString($"Очки: {_score}  Рекорд: {GameProgress.BestScore}  Жизни: {_lives}  Секреты: {_secretCoins}/{_totalSecrets}{buffs}", _hudFont, Brushes.White, 14f, 22f);

            if (_gameOver)
            {
                g.FillRectangle(_overlayBrush, 0, 0, VirtualWidth, VirtualHeight);
                g.DrawString("GAME OVER", _titleFont, Brushes.Yellow, 295f, 210f);
                g.DrawString("R — Рестарт   |   M — В меню", _hudFont, Brushes.White, 250f, 270f);
            }
            else if (_won)
            {
                g.FillRectangle(_overlayBrush, 0, 0, VirtualWidth, VirtualHeight);
                g.DrawString(_campaignFinished ? "ИГРА ПРОЙДЕНА!" : $"УРОВЕНЬ {_currentLevel} ПРОЙДЕН!", _titleFont, Brushes.Lime, 220f, 195f);
                g.DrawString($"Счёт: {_score}   Звёзды: {_secretCoins}/{_totalSecrets}", _hudFont, Brushes.Gold, 275f, 250f);
                g.DrawString(_campaignFinished ? "R — Заново   |   M — В меню" : "N — Дальше   |   R — Рестарт   |   M — В меню", _hudFont, Brushes.White, 185f, 295f);
            }
            else if (_paused)
            {
                g.FillRectangle(_overlayBrush, 0, 0, VirtualWidth, VirtualHeight);
                g.DrawString("ПАУЗА", _titleFont, Brushes.White, 335f, 180f);
                g.DrawString("Enter / Space — Продолжить\nE — Рывок   |   F11 — Полный экран\nR — Рестарт   |   M — В меню уровней", _hudFont, Brushes.Cyan, 225f, 245f);
            }

            g.Restore(rootState);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.F11) { ToggleFullscreen(); e.Handled = true; return; }
            if (e.KeyCode == Keys.Escape && !_gameOver && !_won) { _paused = !_paused; _left = _right = _jumpHeld = false; _lastFrameSeconds = _stopwatch.Elapsed.TotalSeconds; Invalidate(); return; }
            if (_paused) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { _paused = false; _lastFrameSeconds = _stopwatch.Elapsed.TotalSeconds; } else if (e.KeyCode == Keys.R) ResetLevel(_currentLevel); else if (e.KeyCode == Keys.M) Close(); return; }
            if (e.KeyCode == Keys.A || e.KeyCode == Keys.Left) _left = true;
            if (e.KeyCode == Keys.D || e.KeyCode == Keys.Right) _right = true;
            if (e.KeyCode == Keys.E) TryDash();
            if (e.KeyCode == Keys.Space && !_jumpHeld && !_gameOver && !_won) { _jumpBufferTimer = 0.12f; TryJump(); }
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

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop(); _timer.Dispose(); _stopwatch.Stop(); _bgCache?.Dispose();
            _hudFont.Dispose(); _titleFont.Dispose(); _starPen.Dispose(); _shieldPen.Dispose(); _qBorderPen.Dispose();
            _overlayBrush.Dispose(); _hillBackBrush.Dispose(); _hillFrontBrush.Dispose(); _particleBrush.Dispose();
            base.OnFormClosed(e);
        }
    }
}
