using System;
using System.Drawing;

namespace WindowsFormsApp1
{
    public static class DeadCellsLevelGenerator
    {
        public static LevelDefinition Build(int levelNumber, LevelDefinition baseLevel)
        {
            var lvl = baseLevel ?? new LevelDefinition();
            lvl.Platforms.Clear();
            lvl.Obstacles.Clear();
            lvl.Hazards.Clear();
            lvl.Enemies.Clear();
            lvl.Coins.Clear();
            lvl.Checkpoints.Clear();
            lvl.CrumblePlatforms.Clear();
            lvl.MovingPlatforms.Clear();
            lvl.Springs.Clear();
            lvl.QuestionBlocks.Clear();
            lvl.Props.Clear();

            int seed = levelNumber * 7919 + 104729;
            var rng = new Random(seed);

            int biome = levelNumber <= 3 ? 1 : (levelNumber <= 7 ? 2 : 3);
            int chunks = 6 + Math.Min(5, levelNumber / 2);

            float x = 0f;
            float floorY = 520f;

            // 1. Стартовый двор + первый балкон
            lvl.Platforms.Add(new RectangleF(x, floorY, 420f, 140f));
            lvl.Platforms.Add(new RectangleF(x + 240f, floorY - 135f, 140f, 22f));
            x += 420f;

            // 2. Чередующиеся модули: горизонтальные секции, мосты и вертикальные шахты (wall-jump)
            for (int c = 0; c < chunks; c++)
            {
                bool isBossChunk = (c == chunks - 1) && (levelNumber == 10 || levelNumber % 5 == 0);
                bool isVerticalShaft = !isBossChunk && (c == 1 || c == 4 || (biome >= 2 && c % 3 == 2));

                if (isVerticalShaft)
                {
                    float shaftHeight = biome == 1 ? 155f : (biome == 2 ? 190f : 220f);
                    float upperFloorY = Math.Max(290f, floorY - shaftHeight);
                    float shaftWidth = 152f;
                    float wallThick = 34f;

                    // Нижняя база шахты
                    lvl.Platforms.Add(new RectangleF(x, floorY, shaftWidth + wallThick * 2f + 120f, 140f));

                    // Левая и правая стенки для отскоков (Kind.Tree даёт wall-slide в GameHostForm)
                    lvl.Obstacles.Add(new WorldObstacle
                    {
                        Kind = ObstacleKind.Tree,
                        Rect = new RectangleF(x + 40f, upperFloorY + 46f, wallThick, floorY - upperFloorY - 46f)
                    });
                    lvl.Obstacles.Add(new WorldObstacle
                    {
                        Kind = ObstacleKind.Tree,
                        Rect = new RectangleF(x + 40f + shaftWidth, upperFloorY, wallThick, floorY - upperFloorY)
                    });

                    // Верхний этаж после подъёма
                    float upperX = x + 40f + shaftWidth + wallThick;
                    float upperW = rng.Next(420, 560);
                    lvl.Platforms.Add(new RectangleF(upperX, upperFloorY, upperW, 140f));

                    // Чекпоинт на верхнем ярусе
                    float cpX = upperX + 70f;
                    lvl.Checkpoints.Add(new CheckpointFlag
                    {
                        FlagRect = new RectangleF(cpX, upperFloorY - 80f, 32f, 80f),
                        SpawnX = cpX,
                        SpawnY = upperFloorY - 56f
                    });

                    // Монеты-подсказки по вертикали
                    for (int m = 1; m <= 3; m++)
                    {
                        float my = floorY - (floorY - upperFloorY) * (m * 0.25f);
                        lvl.Coins.Add(new CoinItem
                        {
                            Rect = new RectangleF(x + 40f + shaftWidth * 0.5f - 11f, my, 22f, 22f),
                            Secret = m == 3
                        });
                    }

                    // Враги на верхнем ярусе
                    int upperEnemies = 1 + (biome >= 2 ? 1 : 0);
                    for (int e = 0; e < upperEnemies; e++)
                    {
                        float ex = upperX + 180f + e * 170f;
                        lvl.Enemies.Add(new Enemy
                        {
                            Alive = true,
                            Rect = new RectangleF(ex, upperFloorY - 38f, 38f, 38f),
                            HomeX = ex,
                            HomeY = upperFloorY - 38f,
                            MinX = upperX + 40f,
                            MaxX = upperX + upperW - 30f,
                            SpeedX = 1.7f + biome * 0.3f,
                            AggroRange = 320f,
                            Hp = 2 + biome,
                            MaxHp = 2 + biome,
                            CoinReward = 4,
                            Shooter = biome >= 2 && e == 1,
                            ShootTimer = 1.6f
                        });
                    }

                    // Плавный спуск обратно к базовому floorY через мост/рушащуюся платформу
                    float dropX = upperX + upperW;
                    lvl.CrumblePlatforms.Add(new CrumblePlatform
                    {
                        Rect = new RectangleF(dropX + 20f, upperFloorY + 55f, 120f, 20f),
                        Timer = 0.62f
                    });
                    lvl.MovingPlatforms.Add(new MovingPlatform
                    {
                        Rect = new RectangleF(dropX + 165f, floorY - 45f, 125f, 20f),
                        BaseX = dropX + 165f,
                        BaseY = floorY - 45f,
                        RangeX = 24f,
                        Speed = 1.2f
                    });

                    x = dropX + 310f;
                    continue;
                }

                float segW = rng.Next(480, 660);
                float gapW = isBossChunk ? 0f : (biome == 1 ? 82f : (biome == 2 ? 112f : 132f));

                if (gapW > 0f)
                {
                    lvl.MovingPlatforms.Add(new MovingPlatform
                    {
                        Rect = new RectangleF(x + 10f, floorY - 24f, Math.Max(90f, gapW - 12f), 20f),
                        BaseX = x + 10f,
                        BaseY = floorY - 24f,
                        RangeX = biome >= 2 ? 22f : 12f,
                        Speed = 1.15f + biome * 0.1f,
                        Phase = c
                    });
                    x += gapW;
                }

                lvl.Platforms.Add(new RectangleF(x, floorY, segW, 140f));

                if (isBossChunk)
                {
                    lvl.Platforms.Add(new RectangleF(x + 80f, floorY - 150f, 140f, 22f));
                    lvl.Platforms.Add(new RectangleF(x + segW - 220f, floorY - 150f, 140f, 22f));
                    lvl.HasBoss = true;
                    lvl.BossMaxHp = 10 + levelNumber * 2;
                    lvl.BossHp = lvl.BossMaxHp;
                    lvl.BossMinX = x + 90f;
                    lvl.BossMaxX = x + segW - 90f;
                    lvl.BossRect = new RectangleF(x + segW * 0.5f - 48f, floorY - 96f, 96f, 96f);
                    lvl.BossSpeedX = 2.1f + biome * 0.35f;
                }
                else
                {
                    int spikeCount = biome == 1 ? 2 : (biome == 2 ? 3 : 4);
                    lvl.Hazards.Add(new RectangleF(x + segW * 0.42f, floorY - 16f, spikeCount * 14f, 16f));

                    lvl.Platforms.Add(new RectangleF(x + 110f, floorY - 165f, segW * 0.38f, 22f));
                    lvl.QuestionBlocks.Add(new QuestionBlock
                    {
                        Rect = new RectangleF(x + 170f, floorY - 255f, 36f, 36f),
                        Reward = c % 2 == 0 ? PowerUpType.Shield : PowerUpType.Star
                    });

                    int count = Math.Min(4, 1 + biome);
                    int baseHp = 2 + biome;

                    for (int i = 0; i < count; i++)
                    {
                        float ex = x + 210f + i * ((segW - 260f) / Math.Max(1, count));
                        bool flyer = (i == count - 1) && biome >= 2;
                        bool shooter = !flyer && (i % 2 == 1) && biome >= 2;

                        lvl.Enemies.Add(new Enemy
                        {
                            Alive = true,
                            Rect = new RectangleF(ex, flyer ? floorY - 240f : floorY - 38f, 38f, 38f),
                            HomeX = ex,
                            HomeY = flyer ? floorY - 240f : floorY - 38f,
                            MinX = x + 30f,
                            MaxX = x + segW - 30f,
                            SpeedX = 1.6f + biome * 0.3f,
                            AggroRange = 340f,
                            Hp = baseHp,
                            MaxHp = baseHp,
                            CoinReward = shooter ? 5 : 3,
                            Shooter = shooter,
                            ShootTimer = 1.4f + (float)rng.NextDouble(),
                            Flyer = flyer,
                            FlyBaseY = floorY - 240f,
                            FlyAmp = 24f,
                            FlySpeed = 2.3f
                        });
                    }
                }

                x += segW;
            }

            // 3. Финальная площадка
            lvl.Platforms.Add(new RectangleF(x, floorY, 300f, 140f));
            lvl.Goal = new RectangleF(x + 150f, floorY - 100f, 44f, 100f);

            return lvl;
        }
    }
}
