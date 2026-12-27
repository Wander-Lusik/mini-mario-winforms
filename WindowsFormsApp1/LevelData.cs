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
        public RectangleF Rect;
        public float HomeX, HomeY;
        public float MinX, MaxX, SpeedX;
        public float AggroRange;
        public int Hp, MaxHp, CoinReward;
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

            float worldLength = level == 10 ? 2550f : 2050f + (level - 1) * 200f;
            float arenaStart = level == 10 ? worldLength - 680f : worldLength + 9999f;
            float playEnd = Math.Min(worldLength - 220f, arenaStart - 150f);

            var def = new LevelDefinition
            {
                Goal = new RectangleF(worldLength, 430f, 44f, 90f)
            };

            int gapCount = level <= 2 ? 1 : (level <= 6 ? 2 : 3);
            float gapW = 76f + level * 3f;
            float segSpan = Math.Max(500f, (playEnd - 120f) / (gapCount + 1));

            float cursor = 0f;
            for (int g = 0; g <= gapCount; g++)
            {
                float segEnd = (g == gapCount) ? worldLength + 280f : Math.Min(playEnd, (g + 1) * segSpan);
                float segW = Math.Max(220f, segEnd - cursor);
                def.Platforms.Add(new RectangleF(cursor, 520f, segW, 120f));

                if (g < gapCount && segEnd + gapW < arenaStart - 60f)
                {
                    float bx = segEnd + 8f;
                    def.MovingPlatforms.Add(new MovingPlatform
                    {
                        Rect = new RectangleF(bx, 472f, 116f, 20f),
                        BaseX = bx,
                        BaseY = 472f,
                        RangeX = level >= 5 ? 26f : 14f,
                        RangeY = level >= 8 ? 10f : 0f,
                        Speed = 1.15f + level * 0.04f,
                        Phase = g * 1.4f
                    });
                    cursor = segEnd + gapW;
                }
                else
                {
                    cursor = segEnd;
                }
            }

            if (level >= 4)
            {
                PropKind propKind = level <= 7 ? PropKind.Pillar : PropKind.Arch;
                for (float px = 140f; px < worldLength - 160f; px += 320f)
                {
                    def.Props.Add(new SceneryProp
                    {
                        Rect = new RectangleF(px, 520f - 185f, 54f, 185f),
                        Kind = propKind
                    });
                }
            }

            float cpX = worldLength * 0.48f;
            def.Checkpoints.Add(new CheckpointFlag { FlagRect = new RectangleF(cpX, 440f, 32f, 80f), SpawnX = cpX, SpawnY = 420f });

            int obsCount = Math.Min(8, 3 + level / 2);
            for (int i = 0; i < obsCount; i++)
            {
                float ox = 320f + i * ((playEnd - 440f) / Math.Max(1, obsCount));
                if (IsNearGapOrCheckpoint(ox, def.Platforms, cpX)) continue;

                ObstacleKind kind;
                float ow, oh;
                if (level <= 3 && i % 2 == 0)
                {
                    kind = ObstacleKind.Tree;
                    ow = 34f;
                    oh = 128f + rng.Next(0, 26);
                }
                else if (level >= 4 && i % 3 == 2)
                {
                    kind = ObstacleKind.Tree;
                    ow = 34f;
                    oh = 124f + rng.Next(0, 22);
                }
                else if (level >= 4 && i % 2 == 1)
                {
                    kind = ObstacleKind.Crate;
                    ow = 54f;
                    oh = 50f;
                }
                else
                {
                    kind = ObstacleKind.Log;
                    ow = 76f;
                    oh = 34f;
                }

                def.Obstacles.Add(new WorldObstacle
                {
                    Rect = new RectangleF(ox, 520f - oh, ow, oh),
                    Kind = kind
                });
            }

            var upperPlats = new List<RectangleF>();
            int slot = 0;
            for (float x = 310f; x < playEnd - 180f; x += 500f)
            {
                float y = 350f + (slot % 2) * 52f;
                bool preferCrumble = level >= 4 && level <= 7 && slot % 2 == 1;
                bool preferMoving = level >= 6 && slot % 3 == 2;

                if (preferMoving)
                {
                    def.MovingPlatforms.Add(new MovingPlatform
                    {
                        Rect = new RectangleF(x, y + 18f, 132f, 20f),
                        BaseX = x,
                        BaseY = y + 18f,
                        RangeX = 46f,
                        RangeY = 0f,
                        Speed = 1.2f,
                        Phase = slot
                    });
                }
                else if (preferCrumble)
                {
                    def.CrumblePlatforms.Add(new CrumblePlatform
                    {
                        Rect = new RectangleF(x, y + 24f, 126f, 20f),
                        Timer = 0.62f
                    });
                }
                else
                {
                    var p = new RectangleF(x, y, 188f, 22f);
                    def.Platforms.Add(p);
                    upperPlats.Add(p);
                }

                def.QuestionBlocks.Add(new QuestionBlock
                {
                    Rect = new RectangleF(x + 66f, y - 92f, 36f, 36f),
                    Reward = slot == 0 ? PowerUpType.Shield : (slot == 2 ? PowerUpType.Star : (PowerUpType?)null)
                });
                def.Coins.Add(new CoinItem
                {
                    Rect = new RectangleF(x + 18f, y - 42f, 22f, 22f),
                    Secret = slot % 3 == 1
                });
                slot++;
            }

            if (level >= 2)
                def.Hazards.Add(new RectangleF(840f, 502f, 44f, 18f));
            if (level >= 5 && upperPlats.Count > 0)
                def.Hazards.Add(new RectangleF(upperPlats[0].X + 68f, upperPlats[0].Y - 18f, 42f, 18f));
            if (level >= 8)
                def.Hazards.Add(new RectangleF(playEnd - 320f, 502f, 48f, 18f));

            if (upperPlats.Count > 0)
            {
                var p0 = upperPlats[0];
                def.Springs.Add(new SpringPad { Rect = new RectangleF(p0.Right - 52f, p0.Y - 16f, 44f, 16f), BounceVy = -17f });
            }

            // Фиксированные наземные мобы с радиусом агро и ХП
            int groundCount = Math.Min(7, 2 + level / 3);
            float gSpacing = Math.Max(290f, (playEnd - 480f) / Math.Max(1, groundCount));
            for (int i = 0; i < groundCount; i++)
            {
                float ex = 480f + i * gSpacing;
                if (Math.Abs(ex - cpX) < 130f) ex += 150f;
                if (ex > playEnd - 80f) continue;

                bool shooter = level >= 5 && i % 4 == 0;
                bool hopper = level >= 3 && i % 3 == 1;
                int hp = shooter ? 3 : (hopper || level >= 6 ? 2 : 2);

                def.Enemies.Add(new Enemy
                {
                    Rect = new RectangleF(ex, 482f, 38f, 38f),
                    HomeX = ex,
                    HomeY = 482f,
                    MinX = Math.Max(160f, ex - 150f),
                    MaxX = Math.Min(playEnd, ex + 150f),
                    SpeedX = 2.15f + level * 0.08f,
                    AggroRange = shooter ? 340f : 250f,
                    Hp = hp,
                    MaxHp = hp,
                    CoinReward = shooter ? 6 : (hopper ? 4 : 3),
                    Alive = true,
                    Hopper = hopper,
                    HopTimer = 1.1f,
                    Shooter = shooter,
                    ShootTimer = 1.8f
                });
            }

            // Фиксированные летающие мобы с радиусом агро и ХП
            int flyerCount = level == 1 ? 0 : (level <= 5 ? 1 + level / 3 : Math.Min(3, 2 + level / 6));
            for (int i = 0; i < flyerCount; i++)
            {
                float fx = 640f + i * 540f;
                if (fx > playEnd - 120f) break;
                float fy = 240f + (i % 2) * 46f;
                int hp = level >= 6 ? 3 : 2;
                def.Enemies.Add(new Enemy
                {
                    Rect = new RectangleF(fx, fy, 40f, 32f),
                    HomeX = fx,
                    HomeY = fy,
                    MinX = Math.Max(180f, fx - 170f),
                    MaxX = Math.Min(playEnd, fx + 170f),
                    SpeedX = 1.85f + level * 0.06f,
                    AggroRange = 300f,
                    Hp = hp,
                    MaxHp = hp,
                    CoinReward = 5,
                    Alive = true,
                    Flyer = true,
                    FlyBaseY = fy,
                    FlyAmp = 14f,
                    FlySpeed = 2.1f,
                    FlyPhase = i * 1.5f
                });
            }

            if (level == 10)
            {
                float arenaMin = worldLength - 640f;
                float arenaMax = worldLength - 80f;
                def.HasBoss = true;
                def.BossMaxHp = 8;
                def.BossHp = 8;
                def.BossMinX = arenaMin;
                def.BossMaxX = arenaMax;
                def.BossSpeedX = 2.15f;
                def.BossAttackTimer = 1.7f;
                def.BossTelegraphTimer = 0f;
                def.BossRect = new RectangleF(arenaMax - 120f, 424f, 96f, 96f);
            }

            return def;
        }

        private static bool IsNearGapOrCheckpoint(float x, List<RectangleF> floors, float cpX)
        {
            if (Math.Abs(x - cpX) < 140f) return true;
            foreach (var f in floors)
            {
                if (f.Height < 100f) continue;
                if (x >= f.Left + 30f && x <= f.Right - 95f) return false;
            }
            return true;
        }
    }
}
