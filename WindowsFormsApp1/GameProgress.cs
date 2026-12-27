using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace WindowsFormsApp1
{
    public static class GameProgress
    {
        public const int MaxLevels = 10;
        private static readonly string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mario_progress.txt");

        public static int BestScore { get; private set; }
        public static int UnlockedLevel { get; private set; } = 1;
        public static int Coins { get; set; }
        public static int ExtraHearts { get; set; }       // заряды аптечек [1]
        public static int ShieldCharges { get; set; }     // заряды щита [2]
        public static int FortifyCharges { get; set; }    // заряды бафа снижения урона [3]
        public static int FireballCharges { get; set; }   // заряды выстрела [F]

        // Постоянные перки и броня
        public static int ArmorRank { get; set; }         // 0..3: постоянное снижение урона
        public static int AdrenalineRank { get; set; }    // 0..3: откат рывка E
        public static int DashThornsRank { get; set; }    // 0..3: урон слэша/рывка и rally
        public static int GreedRank { get; set; }         // 0..3: бонус монет

        public static int[] LevelStars { get; private set; } = new int[MaxLevels + 1];
        public static bool[] LevelCompleted { get; private set; } = new bool[MaxLevels + 1];
        public static int[] LevelBestScores { get; private set; } = new int[MaxLevels + 1];

        public static float ArmorDamageMultiplier => Math.Max(0.55f, 1f - ArmorRank * 0.12f);
        public static float DashCooldownMultiplier => Math.Max(0.55f, 1f - AdrenalineRank * 0.14f);
        public static int CoinBonusPerPickup => GreedRank;

        public static void Load()
        {
            ResetInMemory();
            if (!File.Exists(FilePath)) return;

            try
            {
                foreach (string rawLine in File.ReadAllLines(FilePath))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;

                    string[] parts = line.Split('=');
                    if (parts.Length != 2) continue;
                    string key = parts[0].Trim();
                    string val = parts[1].Trim();

                    if (key == "BestScore" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int bs))
                        BestScore = Math.Max(0, bs);
                    else if (key == "UnlockedLevel" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ul))
                        UnlockedLevel = Math.Max(1, Math.Min(MaxLevels, ul));
                    else if (key == "Coins" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int coins))
                        Coins = Math.Max(0, coins);
                    else if (key == "ExtraHearts" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int hearts))
                        ExtraHearts = Math.Max(0, hearts);
                    else if (key == "ShieldCharges" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int shields))
                        ShieldCharges = Math.Max(0, shields);
                    else if (key == "FortifyCharges" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int fort))
                        FortifyCharges = Math.Max(0, fort);
                    else if (key == "FireballCharges" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int fireballs))
                        FireballCharges = Math.Max(0, fireballs);
                    else if (key == "ArmorRank" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int arm))
                        ArmorRank = Math.Max(0, Math.Min(3, arm));
                    else if (key == "AdrenalineRank" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int adr))
                        AdrenalineRank = Math.Max(0, Math.Min(3, adr));
                    else if (key == "DashThornsRank" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int dt))
                        DashThornsRank = Math.Max(0, Math.Min(3, dt));
                    else if (key == "GreedRank" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int gr))
                        GreedRank = Math.Max(0, Math.Min(3, gr));
                    else if (key.StartsWith("L") && key.Contains("_"))
                    {
                        string[] kv = key.Substring(1).Split('_');
                        if (kv.Length == 2 && int.TryParse(kv[0], out int lvl) && lvl >= 1 && lvl <= MaxLevels)
                        {
                            if (kv[1] == "Done" && bool.TryParse(val, out bool done))
                                LevelCompleted[lvl] = done;
                            else if (kv[1] == "Stars" && int.TryParse(val, out int stars))
                                LevelStars[lvl] = Math.Max(0, Math.Min(3, stars));
                            else if (kv[1] == "Score" && int.TryParse(val, out int score))
                                LevelBestScores[lvl] = Math.Max(0, score);
                        }
                    }
                }
            }
            catch
            {
                // Игнорируем битый файл сохранения
            }
        }

        public static void Save()
        {
            try
            {
                var lines = new List<string>
                {
                    $"BestScore={BestScore}",
                    $"UnlockedLevel={UnlockedLevel}",
                    $"Coins={Coins}",
                    $"ExtraHearts={ExtraHearts}",
                    $"ShieldCharges={ShieldCharges}",
                    $"FortifyCharges={FortifyCharges}",
                    $"FireballCharges={FireballCharges}",
                    $"ArmorRank={ArmorRank}",
                    $"AdrenalineRank={AdrenalineRank}",
                    $"DashThornsRank={DashThornsRank}",
                    $"GreedRank={GreedRank}"
                };

                for (int l = 1; l <= MaxLevels; l++)
                {
                    lines.Add($"L{l}_Done={LevelCompleted[l]}");
                    lines.Add($"L{l}_Stars={LevelStars[l]}");
                    lines.Add($"L{l}_Score={LevelBestScores[l]}");
                }

                File.WriteAllLines(FilePath, lines);
            }
            catch
            {
                // Игнорируем ошибки доступа к диску
            }
        }

        public static void AddCoins(int amount)
        {
            Coins = Math.Max(0, Coins + amount);
            Save();
        }

        public static bool TryBuyItem(string item, int price)
        {
            if (price < 0 || Coins < price) return false;

            switch (item)
            {
                case "heart":
                    Coins -= price;
                    ExtraHearts++;
                    break;
                case "shield":
                    Coins -= price;
                    ShieldCharges++;
                    break;
                case "fortify":
                    Coins -= price;
                    FortifyCharges++;
                    break;
                case "fireball":
                    Coins -= price;
                    FireballCharges++;
                    break;
                case "armor":
                    if (ArmorRank >= 3) return false;
                    Coins -= price;
                    ArmorRank++;
                    break;
                case "adrenaline":
                    if (AdrenalineRank >= 3) return false;
                    Coins -= price;
                    AdrenalineRank++;
                    break;
                case "thorns":
                    if (DashThornsRank >= 3) return false;
                    Coins -= price;
                    DashThornsRank++;
                    break;
                case "greed":
                    if (GreedRank >= 3) return false;
                    Coins -= price;
                    GreedRank++;
                    break;
                default:
                    return false;
            }

            Save();
            return true;
        }

        public static bool UseHeart() { if (ExtraHearts <= 0) return false; ExtraHearts--; Save(); return true; }
        public static bool UseShield() { if (ShieldCharges <= 0) return false; ShieldCharges--; Save(); return true; }
        public static bool UseFortify() { if (FortifyCharges <= 0) return false; FortifyCharges--; Save(); return true; }
        public static bool UseFireball() { if (FireballCharges <= 0) return false; FireballCharges--; Save(); return true; }

        public static void RecordLevelScore(int level, int score, bool completed, int secretCoins, int totalSecrets)
        {
            level = Math.Max(1, Math.Min(MaxLevels, level));
            if (score > BestScore) BestScore = score;
            if (score > LevelBestScores[level]) LevelBestScores[level] = score;

            if (completed)
            {
                LevelCompleted[level] = true;
                int stars = 1;
                if (score >= 180) stars = 2;
                if (totalSecrets > 0 && secretCoins >= totalSecrets) stars = 3;
                else if (score >= 280) stars = 3;
                if (stars > LevelStars[level]) LevelStars[level] = stars;

                if (level < MaxLevels && UnlockedLevel < level + 1)
                    UnlockedLevel = level + 1;
            }

            Save();
        }

        public static void Reset()
        {
            ResetInMemory();
            Save();
        }

        private static void ResetInMemory()
        {
            BestScore = 0;
            UnlockedLevel = 1;
            Coins = 0;
            ExtraHearts = 0;
            ShieldCharges = 0;
            FortifyCharges = 0;
            FireballCharges = 0;
            ArmorRank = 0;
            AdrenalineRank = 0;
            DashThornsRank = 0;
            GreedRank = 0;
            LevelStars = new int[MaxLevels + 1];
            LevelCompleted = new bool[MaxLevels + 1];
            LevelBestScores = new int[MaxLevels + 1];
        }
    }
}
