using System;
using System.Collections.Generic;
using System.Drawing;

namespace WindowsFormsApp1
{
    public enum PowerUpType { Shield, Star }
    public enum PropKind { Tree, Pillar, Arch }
    public enum ObstacleKind { Log, Crate, Tree }

    public struct SceneryProp
    {
        public RectangleF Rect;
        public PropKind Kind;
    }

    public struct WorldObstacle
    {
        public RectangleF Rect;
        public ObstacleKind Kind;
    }

    public struct Projectile
    {
        public int Damage;
        public RectangleF Rect;
        public float Vx;
        public float Life;
        public bool FromBoss;
    }

    public struct Particle
    {
        public float X, Y, Vx, Vy, Size, Life, MaxLife;
        public Color Color;
    }

    public struct PowerUp
    {
        public RectangleF Rect;
        public PowerUpType Type;
        public bool Collected;
    }

    public struct Enemy
    {
        public int PatrolDir;
        public float StateTimer;
        public float AttackCooldown;
        public bool IsWindingUp;
        public float DashVx;

        public RectangleF Rect;
        public float HomeX, HomeY;
        public float MinX, MaxX, SpeedX;
        public float AggroRange;
        public int Hp, MaxHp, CoinReward, XpReward;
        public bool Alive, Hopper, Shooter, Flyer, Aggroed;
        public float HopTimer, ShootTimer, HurtTimer;
        public float FlyBaseY, FlyAmp, FlySpeed, FlyPhase;
    }

    public struct QuestionBlock
    {
        public RectangleF Rect;
        public bool Used;
        public float BumpOffset;
        public PowerUpType? Reward;
    }

    public struct CrumblePlatform
    {
        public RectangleF Rect;
        public bool Triggered, Broken;
        public float Timer;
    }

    public struct MovingPlatform
    {
        public RectangleF Rect;
        public float BaseX, BaseY, RangeX, RangeY, Speed, Phase, Dx, Dy;
    }

    public struct SpringPad
    {
        public RectangleF Rect;
        public float BounceVy;
    }

    public struct CheckpointFlag
    {
        public RectangleF FlagRect;
        public float SpawnX, SpawnY;
        public bool Activated;
    }

    public struct CoinItem
    {
        public RectangleF Rect;
        public bool Secret, Collected;
    }

    public sealed class LevelDefinition
    {
        public RectangleF Goal;
        public List<SceneryProp> Props = new List<SceneryProp>();
        public List<WorldObstacle> Obstacles = new List<WorldObstacle>();
        public List<RectangleF> Platforms = new List<RectangleF>();
        public List<RectangleF> Hazards = new List<RectangleF>();
        public List<CoinItem> Coins = new List<CoinItem>();
        public List<QuestionBlock> QuestionBlocks = new List<QuestionBlock>();
        public List<PowerUp> PowerUps = new List<PowerUp>();
        public List<Enemy> Enemies = new List<Enemy>();
        public List<CrumblePlatform> CrumblePlatforms = new List<CrumblePlatform>();
        public List<MovingPlatform> MovingPlatforms = new List<MovingPlatform>();
        public List<SpringPad> Springs = new List<SpringPad>();
        public List<CheckpointFlag> Checkpoints = new List<CheckpointFlag>();

        public bool HasBoss;
        public bool BossSummoned;
        public RectangleF BossRect;
        public int BossHp;
        public int BossMaxHp;
        public float BossMinX;
        public float BossMaxX;
        public float BossSpeedX;
        public float BossAttackTimer;
        public float BossTelegraphTimer;
        public float BossHurtTimer;
    }

    public static partial class LevelData
    {
        public static LevelDefinition Create(int level) => CreateExtended(level);

        public static LevelDefinition CreateExtended(int level)
        {
            level = Math.Max(1, Math.Min(GameProgress.MaxLevels, level));
            var rng = new Random(3000 + level * 157);

            float worldLength = level == 10 ? 3400f : 2600f + (level - 1) * 240f;
            var def = new LevelDefinition
            {
                Goal = new RectangleF(worldLength, 420f, 44f, 100f)
            };

            DeadCellsLevelGenerator.Build(level, def);
            worldLength = def.Goal.X;

            float hpScale = 1f + (level - 1) * 0.22f;
            for (int i = 0; i < def.Enemies.Count; i++)
            {
                var en = def.Enemies[i];

                int baseMaxHp = Math.Max(1, en.MaxHp > 0 ? en.MaxHp : en.Hp);
                int scaledMaxHp = Math.Max(baseMaxHp + (level - 1) * 4, (int)Math.Round(baseMaxHp * hpScale));
                en.MaxHp = scaledMaxHp;
                en.Hp = scaledMaxHp;

                int baseCoins = Math.Max(1, en.CoinReward);
                en.CoinReward = baseCoins + (level - 1) / 2;

                en.XpReward = (en.Flyer ? 32 : (en.Shooter ? 28 : 22)) + (level - 1) * 6;

                def.Enemies[i] = en;
            }

            if (def.HasBoss && def.BossMaxHp > 0)
            {
                int scaledBossHp = Math.Max(def.BossMaxHp, (int)Math.Round(def.BossMaxHp * (1f + (level - 1) * 0.18f)));
                def.BossMaxHp = scaledBossHp;
                def.BossHp = scaledBossHp;
            }

            PropKind propKind = level <= 3 ? PropKind.Tree : (level <= 7 ? PropKind.Pillar : PropKind.Arch);
            for (float px = 140f; px < worldLength - 120f; px += 340f)
            {
                def.Props.Add(new SceneryProp
                {
                    Rect = new RectangleF(px, 520f - 185f, 54f, 185f),
                    Kind = propKind
                });
            }

            if (def.Checkpoints.Count == 0)
            {
                float cpX = worldLength * 0.5f;
                def.Checkpoints.Add(new CheckpointFlag
                {
                    FlagRect = new RectangleF(cpX, 440f, 32f, 80f),
                    SpawnX = cpX,
                    SpawnY = 420f
                });
            }

            int secretCount = 2 + (level / 3);
            for (int i = 0; i < secretCount; i++)
            {
                float sx = 520f + i * ((worldLength - 900f) / Math.Max(1, secretCount));
                float sy = 250f + (rng.Next(0, 2) * 65f);
                def.Coins.Add(new CoinItem
                {
                    Rect = new RectangleF(sx, sy, 22f, 22f),
                    Secret = true
                });
            }

            return def;
        }
    }
}
