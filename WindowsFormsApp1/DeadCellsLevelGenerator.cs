using System;
using System.Collections.Generic;
using System.Drawing;

namespace WindowsFormsApp1
{
    public static class DeadCellsLevelGenerator
    {
        private const float Floor = 520f;
        private const float Step = 110f;   // высота между ярусами

        // Новая раскладка при каждом запуске игры, но та же после смерти
        private static readonly int RunSeed = Environment.TickCount & 0xFFFF;

        private enum Room { Hall, Pit, Shaft, Treasure }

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

            var rng = new Random(RunSeed + levelNumber * 7919);
            int biome = levelNumber <= 3 ? 1 : (levelNumber <= 7 ? 2 : 3);
            int count = 6 + levelNumber / 2;

            float x = Ground(lvl, 0f, 420f);
            var deck = new List<Room>();

            for (int i = 0; i < count; i++)
            {
                // Колода: все типы комнат выпадают поровну в случайном порядке
                if (deck.Count == 0) deck.AddRange(new[] { Room.Hall, Room.Pit, Room.Shaft, Room.Treasure });
                int pick = rng.Next(deck.Count);
                Room room = deck[pick];
                deck.RemoveAt(pick);

                if (room == Room.Hall) x = Hall(lvl, x, biome, rng);
                else if (room == Room.Pit) x = Pit(lvl, x, biome);
                else if (room == Room.Shaft) x = Shaft(lvl, x, biome);
                else x = Treasure(lvl, x, biome);

                if (i % 3 == 2) x = Rest(lvl, x);
            }

            if (levelNumber % 5 == 0) x = Boss(lvl, x, levelNumber, biome);

            lvl.Goal = new RectangleF(x + 150f, Floor - 100f, 44f, 100f);
            Ground(lvl, x, 300f);
            return lvl;
        }

        private static float Ground(LevelDefinition lvl, float x, float width)
        {
            lvl.Platforms.Add(new RectangleF(x, Floor, width, 140f));
            return x + width;
        }

        private static void Ledge(LevelDefinition lvl, float x, float y, float width)
        {
            lvl.Platforms.Add(new RectangleF(x, y, width, 22f));
        }

        private static void Coins(LevelDefinition lvl, float x, float y, int count)
        {
            for (int i = 0; i < count; i++)
                lvl.Coins.Add(new CoinItem { Rect = new RectangleF(x + i * 34f, y - 36f, 22f, 22f) });
        }

        private static void Foe(LevelDefinition lvl, float x, float y, float minX, float maxX,
            int biome, bool shooter = false, bool flyer = false, bool elite = false)
        {
            float size = elite ? 54f : 38f;
            float top = flyer ? y - 220f : y - size;
            int hp = (2 + biome) * (elite ? 3 : 1);

            lvl.Enemies.Add(new Enemy
            {
                Alive = true,
                Rect = new RectangleF(x, top, size, size),
                HomeX = x,
                HomeY = top,
                MinX = minX,
                MaxX = maxX,
                SpeedX = (elite ? 1.2f : 1.6f) + biome * 0.3f,
                AggroRange = 340f,
                Hp = hp,
                MaxHp = hp,
                CoinReward = elite ? 15 : (shooter ? 5 : 3),
                Shooter = shooter,
                ShootTimer = 1.6f,
                Flyer = flyer,
                FlyBaseY = top,
                FlyAmp = 24f,
                FlySpeed = 2.3f
            });
        }

        // Боевой зал в три яруса
        private static float Hall(LevelDefinition lvl, float x, int biome, Random rng)
        {
            float w = 720f;
            Ledge(lvl, x + 90f, Floor - Step, 170f);
            Ledge(lvl, x + 290f, Floor - Step * 2f, 170f);
            Ledge(lvl, x + 490f, Floor - Step, 170f);
            Coins(lvl, x + 325f, Floor - Step * 2f, 3);

            Foe(lvl, x + 260f, Floor, x + 30f, x + w - 40f, biome);
            Foe(lvl, x + 520f, Floor, x + 30f, x + w - 40f, biome);
            Foe(lvl, x + 500f, Floor - Step, x + 490f, x + 620f, biome, shooter: biome >= 2);
            if (biome >= 2) Foe(lvl, x + 360f, Floor, x + 100f, x + 620f, biome, flyer: true);
            if (rng.Next(2) == 0) lvl.Hazards.Add(new RectangleF(x + 390f, Floor - 16f, 42f, 16f));

            return Ground(lvl, x, w);
        }

        // Прыжки над пропастью
        private static float Pit(LevelDefinition lvl, float x, int biome)
        {
            Ground(lvl, x, 100f);
            for (int i = 0; i < 3; i++)
            {
                float px = x + 180f + i * 170f;
                float py = i == 1 ? Floor - Step : Floor - 50f;
                if (i == 1 && biome >= 2)
                    lvl.CrumblePlatforms.Add(new CrumblePlatform { Rect = new RectangleF(px, py, 90f, 20f), Timer = 0.62f });
                else
                    Ledge(lvl, px, py, 90f);
                Coins(lvl, px + 34f, py, 1);
            }
            return Ground(lvl, x + 690f, 100f);
        }

        // Шахта с подъёмом на стене и верхней галереей
        private static float Shaft(LevelDefinition lvl, float x, int biome)
        {
            float top = Math.Max(290f, Floor - (biome == 1 ? 155f : (biome == 2 ? 190f : 220f)));

            lvl.Obstacles.Add(new WorldObstacle { Kind = ObstacleKind.Tree, Rect = new RectangleF(x + 40f, top + 46f, 34f, Floor - top - 126f) });
            lvl.Obstacles.Add(new WorldObstacle { Kind = ObstacleKind.Tree, Rect = new RectangleF(x + 192f, top, 34f, Floor - top) });
            lvl.Platforms.Add(new RectangleF(x + 226f, top, 420f, 140f));

            Coins(lvl, x + 122f, top + 90f, 1);
            Coins(lvl, x + 450f, top, 4);
            Foe(lvl, x + 500f, top, x + 260f, x + 600f, biome, shooter: biome >= 3);

            Ledge(lvl, x + 670f, top + 90f, 110f);
            return Ground(lvl, x, 880f);
        }

        // Сокровищница: элитный страж внизу, награда наверху
        private static float Treasure(LevelDefinition lvl, float x, int biome)
        {
            Ledge(lvl, x + 120f, Floor - Step, 130f);
            Ledge(lvl, x + 300f, Floor - Step * 2f, 220f);
            Coins(lvl, x + 310f, Floor - Step * 2f, 6);
            lvl.QuestionBlocks.Add(new QuestionBlock
            {
                Rect = new RectangleF(x + 540f, Floor - 130f, 36f, 36f),
                Reward = PowerUpType.Shield
            });
            Foe(lvl, x + 420f, Floor, x + 120f, x + 600f, biome, elite: true);
            return Ground(lvl, x, 660f);
        }

        // Безопасная комната с чекпоинтом
        private static float Rest(LevelDefinition lvl, float x)
        {
            lvl.Checkpoints.Add(new CheckpointFlag
            {
                FlagRect = new RectangleF(x + 180f, Floor - 80f, 32f, 80f),
                SpawnX = x + 180f,
                SpawnY = Floor - 56f
            });
            return Ground(lvl, x, 360f);
        }

        private static float Boss(LevelDefinition lvl, float x, int levelNumber, int biome)
        {
            float w = 800f;
            x = Rest(lvl, x);
            Ledge(lvl, x + 80f, Floor - 150f, 140f);
            Ledge(lvl, x + w - 220f, Floor - 150f, 140f);
            lvl.HasBoss = true;
            lvl.BossMaxHp = 10 + levelNumber * 2;
            lvl.BossHp = lvl.BossMaxHp;
            lvl.BossMinX = x + 90f;
            lvl.BossMaxX = x + w - 90f;
            lvl.BossRect = new RectangleF(x + w * 0.5f - 48f, Floor - 96f, 96f, 96f);
            lvl.BossSpeedX = 2.1f + biome * 0.35f;
            return Ground(lvl, x, w);
        }
    }
}