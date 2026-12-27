using System;
using System.IO;

namespace WindowsFormsApp1
{
    public static class GameProgress
    {
        public static int BestScore { get; private set; }
        public static int UnlockedLevel { get; private set; } = 1;
        public static int[] LevelBests { get; } = new int[4];
        public static int[] LevelStars { get; } = new int[4];
        public static bool[] LevelCompleted { get; } = new bool[4];

        private static string FilePath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mario_progress.txt");

        public static void Load()
        {
            BestScore = 0;
            UnlockedLevel = 1;
            for (int i = 1; i <= 3; i++)
            {
                LevelBests[i] = 0;
                LevelStars[i] = 0;
                LevelCompleted[i] = false;
            }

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
                    int idx = 1 + i;
                    if (lines.Length > idx && int.TryParse(lines[idx], out int b))
                        LevelBests[i] = Math.Max(0, b);
                }
                for (int i = 1; i <= 3; i++)
                {
                    int idx = 4 + i;
                    if (lines.Length > idx && int.TryParse(lines[idx], out int s))
                        LevelStars[i] = Math.Max(0, Math.Min(3, s));
                }
                for (int i = 1; i <= 3; i++)
                {
                    int idx = 7 + i;
                    if (lines.Length > idx && int.TryParse(lines[idx], out int c))
                        LevelCompleted[i] = c != 0;
                }
            }
            catch { }
        }

        public static void RecordLevelScore(int level, int score, bool completed, int secretCoins, int totalSecrets)
        {
            level = Math.Max(1, Math.Min(3, level));
            if (score > LevelBests[level])
                LevelBests[level] = score;
            if (score > BestScore)
                BestScore = score;

            if (completed)
            {
                LevelCompleted[level] = true;
                int stars = 1;
                if (totalSecrets > 0 && secretCoins >= Math.Max(1, (int)Math.Ceiling(totalSecrets * 0.66))) stars = 2;
                if (totalSecrets > 0 && secretCoins >= totalSecrets) stars = 3;
                if (stars > LevelStars[level])
                    LevelStars[level] = stars;

                if (level < 3 && UnlockedLevel < level + 1)
                    UnlockedLevel = level + 1;
            }

            Save();
        }

        public static void Reset()
        {
            BestScore = 0;
            UnlockedLevel = 1;
            for (int i = 1; i <= 3; i++)
            {
                LevelBests[i] = 0;
                LevelStars[i] = 0;
                LevelCompleted[i] = false;
            }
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
                    LevelBests[1].ToString(), LevelBests[2].ToString(), LevelBests[3].ToString(),
                    LevelStars[1].ToString(), LevelStars[2].ToString(), LevelStars[3].ToString(),
                    LevelCompleted[1] ? "1" : "0",
                    LevelCompleted[2] ? "1" : "0",
                    LevelCompleted[3] ? "1" : "0"
                });
            }
            catch { }
        }
    }
}
