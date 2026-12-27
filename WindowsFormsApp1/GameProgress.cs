using System;
using System.IO;

namespace WindowsFormsApp1
{
    public static class GameProgress
    {
        public static int BestScore { get; private set; }
        public static int UnlockedLevel { get; private set; } = 1;
        public static int[] LevelBests { get; } = new int[4]; // индексы 1..3

        private static string FilePath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mario_progress.txt");

        public static void Load()
        {
            BestScore = 0;
            UnlockedLevel = 1;
            for (int i = 1; i <= 3; i++)
                LevelBests[i] = 0;

            try
            {
                if (!File.Exists(FilePath)) return;
                string[] lines = File.ReadAllLines(FilePath);
                if (lines.Length >= 1 && int.TryParse(lines[0], out int best))
                    BestScore = Math.Max(0, best);
                if (lines.Length >= 2 && int.TryParse(lines[1], out int unlocked))
                    UnlockedLevel = Math.Max(1, Math.Min(3, unlocked));

                for (int i = 1; i <= 3; i++)
                {
                    if (lines.Length > i + 1 && int.TryParse(lines[i + 1], out int lvlBest))
                        LevelBests[i] = Math.Max(0, lvlBest);
                }
            }
            catch { }
        }

        public static void RecordLevelScore(int level, int score, bool completed)
        {
            level = Math.Max(1, Math.Min(3, level));
            if (score > LevelBests[level])
                LevelBests[level] = score;
            if (score > BestScore)
                BestScore = score;
            if (completed && level < 3 && UnlockedLevel < level + 1)
                UnlockedLevel = level + 1;

            Save();
        }

        public static void Reset()
        {
            BestScore = 0;
            UnlockedLevel = 1;
            for (int i = 1; i <= 3; i++)
                LevelBests[i] = 0;
            Save();
        }

        public static void Save()
        {
            try
            {
                File.WriteAllLines(FilePath, new[]
                {
                    BestScore.ToString(),
                    UnlockedLevel.ToString(),
                    LevelBests[1].ToString(),
                    LevelBests[2].ToString(),
                    LevelBests[3].ToString()
                });
            }
            catch { }
        }
    }
}
