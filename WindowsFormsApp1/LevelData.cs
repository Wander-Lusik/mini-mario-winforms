using System.Collections.Generic;
using System.Drawing;

namespace WindowsFormsApp1
{
    internal enum PowerUpType { Star, Shield }

    internal struct Enemy
    {
        public RectangleF Rect;
        public float SpeedX;
        public float MinX, MaxX;
        public bool Alive;
        public bool Hopper, Shooter;
        public float HopTimer, ShootTimer;
    }

    internal struct Projectile
    {
        public RectangleF Rect;
        public float Vx;
        public float Life;
    }

    internal struct Coin
    {
        public RectangleF Rect;
        public bool Collected;
        public bool Secret;
    }

    internal struct PowerUp
    {
        public RectangleF Rect;
        public PowerUpType Type;
        public bool Collected;
    }

    internal struct MovingPlatform
    {
        public RectangleF Rect;
        public float BaseX, BaseY, RangeX, RangeY, Speed, Phase, Dx, Dy;
    }

    internal struct CrumblePlatform
    {
        public RectangleF Rect;
        public bool Triggered, Broken;
        public float Timer;
    }

    internal struct SpringPad { public RectangleF Rect; public float BounceVy; }
    internal struct Checkpoint { public RectangleF FlagRect; public float SpawnX, SpawnY; public bool Activated; }
    internal struct QuestionBlock { public RectangleF Rect; public PowerUpType? Reward; public bool Used; public float BumpOffset; }
    internal struct Particle { public float X, Y, Vx, Vy, Size, Life, MaxLife; public Color Color; }

    internal sealed class LevelDefinition
    {
        public List<RectangleF> Platforms { get; } = new List<RectangleF>();
        public List<MovingPlatform> MovingPlatforms { get; } = new List<MovingPlatform>();
        public List<CrumblePlatform> CrumblePlatforms { get; } = new List<CrumblePlatform>();
        public List<SpringPad> Springs { get; } = new List<SpringPad>();
        public List<Checkpoint> Checkpoints { get; } = new List<Checkpoint>();
        public List<QuestionBlock> QuestionBlocks { get; } = new List<QuestionBlock>();
        public List<RectangleF> Hazards { get; } = new List<RectangleF>();
        public List<Enemy> Enemies { get; } = new List<Enemy>();
        public List<Coin> Coins { get; } = new List<Coin>();
        public List<PowerUp> PowerUps { get; } = new List<PowerUp>();
        public RectangleF Goal { get; set; }
    }

    internal static class LevelData
    {
        public static LevelDefinition Create(int level)
        {
            var d = new LevelDefinition();

            if (level == 1)
            {
                d.Platforms.Add(new RectangleF(0, 520, 900, 80));
                d.Platforms.Add(new RectangleF(1020, 520, 900, 80));
                d.Platforms.Add(new RectangleF(2040, 520, 1200, 80));
                d.Platforms.Add(new RectangleF(620, 260, 36, 260));
                d.Platforms.Add(new RectangleF(760, 340, 36, 180));
                d.Platforms.Add(new RectangleF(260, 420, 150, 26));
                d.Platforms.Add(new RectangleF(480, 340, 140, 26));
                d.Platforms.Add(new RectangleF(796, 410, 104, 26));
                d.Platforms.Add(new RectangleF(1160, 430, 180, 26));
                d.Platforms.Add(new RectangleF(1420, 350, 180, 26));
                d.Platforms.Add(new RectangleF(2220, 420, 190, 26));

                d.CrumblePlatforms.Add(new CrumblePlatform { Rect = new RectangleF(920, 460, 85, 22) });
                d.CrumblePlatforms.Add(new CrumblePlatform { Rect = new RectangleF(1935, 450, 90, 22) });

                d.MovingPlatforms.Add(new MovingPlatform { Rect = new RectangleF(1700, 420, 130, 22), BaseX = 1700, BaseY = 420, RangeX = 140, Speed = 1.6f });
                d.Springs.Add(new SpringPad { Rect = new RectangleF(2450, 502, 48, 18), BounceVy = -19.5f });
                d.Checkpoints.Add(new Checkpoint { FlagRect = new RectangleF(1110, 430, 12, 90), SpawnX = 1110, SpawnY = 470 });
                d.QuestionBlocks.Add(new QuestionBlock { Rect = new RectangleF(520, 240, 36, 36), Reward = null });
                d.QuestionBlocks.Add(new QuestionBlock { Rect = new RectangleF(1480, 250, 36, 36), Reward = PowerUpType.Star });
                d.Hazards.Add(new RectangleF(390, 496, 60, 24));
                d.Hazards.Add(new RectangleF(1580, 496, 70, 24));
                d.Hazards.Add(new RectangleF(2620, 496, 80, 24));

                d.Coins.Add(new Coin { Rect = new RectangleF(320, 375, 22, 22) });
                d.Coins.Add(new Coin { Rect = new RectangleF(1235, 385, 22, 22) });
                d.Coins.Add(new Coin { Rect = new RectangleF(695, 290, 22, 22), Secret = true });
                d.Coins.Add(new Coin { Rect = new RectangleF(1500, 300, 22, 22), Secret = true });
                d.Coins.Add(new Coin { Rect = new RectangleF(2300, 375, 22, 22), Secret = true });

                d.PowerUps.Add(new PowerUp { Rect = new RectangleF(830, 372, 28, 28), Type = PowerUpType.Shield });
                d.Enemies.Add(new Enemy { Rect = new RectangleF(500, 482, 38, 38), SpeedX = 1.8f, MinX = 460, MaxX = 610, Alive = true });
                d.Enemies.Add(new Enemy { Rect = new RectangleF(1200, 482, 38, 38), SpeedX = 2.2f, MinX = 1060, MaxX = 1560, Alive = true, Hopper = true, HopTimer = 1.2f });
                d.Enemies.Add(new Enemy { Rect = new RectangleF(2850, 482, 38, 38), SpeedX = -1.2f, MinX = 2780, MaxX = 2980, Alive = true, Shooter = true, ShootTimer = 1.5f });
                d.Goal = new RectangleF(3080, 380, 42, 140);
            }
            else if (level == 2)
            {
                d.Platforms.Add(new RectangleF(0, 520, 750, 80));
                d.Platforms.Add(new RectangleF(920, 520, 800, 80));
                d.Platforms.Add(new RectangleF(1920, 520, 1300, 80));
                d.Platforms.Add(new RectangleF(430, 250, 36, 270));
                d.Platforms.Add(new RectangleF(1260, 260, 36, 260));
                d.Platforms.Add(new RectangleF(280, 410, 140, 26));
                d.Platforms.Add(new RectangleF(466, 320, 150, 26));
                d.Platforms.Add(new RectangleF(1080, 400, 160, 26));
                d.Platforms.Add(new RectangleF(1296, 310, 160, 26));
                d.Platforms.Add(new RectangleF(2150, 400, 170, 26));
                d.Platforms.Add(new RectangleF(2460, 310, 180, 26));

                d.CrumblePlatforms.Add(new CrumblePlatform { Rect = new RectangleF(790, 470, 95, 22) });
                d.MovingPlatforms.Add(new MovingPlatform { Rect = new RectangleF(1740, 430, 120, 22), BaseX = 1740, BaseY = 430, RangeY = 95, Speed = 2.0f });
                d.Springs.Add(new SpringPad { Rect = new RectangleF(660, 502, 48, 18), BounceVy = -20f });
                d.Checkpoints.Add(new Checkpoint { FlagRect = new RectangleF(1980, 430, 12, 90), SpawnX = 1980, SpawnY = 470 });
                d.QuestionBlocks.Add(new QuestionBlock { Rect = new RectangleF(540, 210, 36, 36), Reward = PowerUpType.Shield });
                d.QuestionBlocks.Add(new QuestionBlock { Rect = new RectangleF(2520, 210, 36, 36), Reward = PowerUpType.Star });
                d.Hazards.Add(new RectangleF(220, 496, 65, 24));
                d.Hazards.Add(new RectangleF(1420, 496, 85, 24));
                d.Hazards.Add(new RectangleF(2360, 496, 90, 24));

                d.Coins.Add(new Coin { Rect = new RectangleF(340, 365, 22, 22) });
                d.Coins.Add(new Coin { Rect = new RectangleF(530, 275, 22, 22), Secret = true });
                d.Coins.Add(new Coin { Rect = new RectangleF(1430, 265, 22, 22), Secret = true });
                d.Coins.Add(new Coin { Rect = new RectangleF(2530, 265, 22, 22), Secret = true });

                d.Enemies.Add(new Enemy { Rect = new RectangleF(520, 482, 38, 38), SpeedX = 2.5f, MinX = 475, MaxX = 720, Alive = true, Hopper = true, HopTimer = 1.1f });
                d.Enemies.Add(new Enemy { Rect = new RectangleF(1050, 482, 38, 38), SpeedX = 2.9f, MinX = 950, MaxX = 1245, Alive = true });
                d.Enemies.Add(new Enemy { Rect = new RectangleF(2860, 482, 38, 38), SpeedX = -1.4f, MinX = 2760, MaxX = 3000, Alive = true, Shooter = true, ShootTimer = 1.3f });
                d.Goal = new RectangleF(3100, 380, 42, 140);
            }
            else
            {
                d.Platforms.Add(new RectangleF(0, 520, 650, 80));
                d.Platforms.Add(new RectangleF(860, 520, 680, 80));
                d.Platforms.Add(new RectangleF(1760, 520, 1380, 80));
                d.Platforms.Add(new RectangleF(380, 230, 36, 290));
                d.Platforms.Add(new RectangleF(1180, 240, 36, 280));
                d.Platforms.Add(new RectangleF(2240, 240, 36, 280));
                d.Platforms.Add(new RectangleF(260, 390, 120, 26));
                d.Platforms.Add(new RectangleF(416, 290, 120, 26));
                d.Platforms.Add(new RectangleF(1020, 370, 130, 26));
                d.Platforms.Add(new RectangleF(1216, 270, 130, 26));
                d.Platforms.Add(new RectangleF(2020, 380, 140, 26));
                d.Platforms.Add(new RectangleF(2276, 280, 140, 26));
                d.Platforms.Add(new RectangleF(2620, 360, 140, 26));

                d.CrumblePlatforms.Add(new CrumblePlatform { Rect = new RectangleF(710, 470, 95, 22) });
                d.MovingPlatforms.Add(new MovingPlatform { Rect = new RectangleF(1560, 410, 120, 22), BaseX = 1560, BaseY = 410, RangeX = 110, RangeY = 70, Speed = 2.2f });
                d.Springs.Add(new SpringPad { Rect = new RectangleF(580, 502, 48, 18), BounceVy = -20.5f });
                d.Checkpoints.Add(new Checkpoint { FlagRect = new RectangleF(1820, 430, 12, 90), SpawnX = 1820, SpawnY = 470 });
                d.QuestionBlocks.Add(new QuestionBlock { Rect = new RectangleF(460, 190, 36, 36), Reward = PowerUpType.Shield });
                d.QuestionBlocks.Add(new QuestionBlock { Rect = new RectangleF(1280, 170, 36, 36), Reward = PowerUpType.Star });
                d.Hazards.Add(new RectangleF(180, 496, 70, 24));
                d.Hazards.Add(new RectangleF(960, 496, 80, 24));
                d.Hazards.Add(new RectangleF(1920, 496, 95, 24));
                d.Hazards.Add(new RectangleF(2500, 496, 95, 24));

                d.Coins.Add(new Coin { Rect = new RectangleF(310, 345, 22, 22) });
                d.Coins.Add(new Coin { Rect = new RectangleF(470, 245, 22, 22), Secret = true });
                d.Coins.Add(new Coin { Rect = new RectangleF(1275, 225, 22, 22), Secret = true });
                d.Coins.Add(new Coin { Rect = new RectangleF(2680, 315, 22, 22), Secret = true });

                d.Enemies.Add(new Enemy { Rect = new RectangleF(460, 482, 38, 38), SpeedX = 3.4f, MinX = 425, MaxX = 620, Alive = true, Hopper = true, HopTimer = 1.0f });
                d.Enemies.Add(new Enemy { Rect = new RectangleF(1050, 482, 38, 38), SpeedX = 3.8f, MinX = 1045, MaxX = 1170, Alive = true });
                d.Enemies.Add(new Enemy { Rect = new RectangleF(2820, 482, 38, 38), SpeedX = -1.5f, MinX = 2740, MaxX = 2960, Alive = true, Shooter = true, ShootTimer = 1.2f });
                d.Goal = new RectangleF(3040, 380, 42, 140);
            }

            return d;
        }
    }
}
