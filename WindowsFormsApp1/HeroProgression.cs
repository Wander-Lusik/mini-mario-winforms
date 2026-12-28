using System;
using System.IO;

namespace WindowsFormsApp1
{
    public static class HeroProgression
    {
        public const int MaxHeroLevel = 5;
        private static readonly string SavePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hero_stats.txt");

        public static int Level { get; private set; } = 1;
        public static int Xp { get; private set; } = 0;
        public static int SkillPoints { get; private set; } = 0;

        public static int StrengthRank { get; private set; } = 0;
        public static int VitalityRank { get; private set; } = 0;
        public static int AgilityRank { get; private set; } = 0;

        public static bool UnlockedShieldSkill => Level >= 2;
        public static bool UnlockedFireballSkill => Level >= 3;
        public static bool UnlockedFortifySkill => Level >= 4;
        public static bool UnlockedMasterDash => Level >= 5;

        public static int MinAllowedStage => Math.Min(GameProgress.MaxLevels, (Level - 1) * 2 + 1);
        public static int MaxAllowedStage => Math.Min(GameProgress.MaxLevels, Level * 2);

        public static int RequiredHeroLevelForStage(int stage)
        {
            int s = Math.Max(1, Math.Min(GameProgress.MaxLevels, stage));
            return Math.Min(MaxHeroLevel, (s + 1) / 2);
        }

        public static bool CanPlayStage(int stage)
        {
            return stage >= MinAllowedStage && stage <= MaxAllowedStage;
        }

        public static int ClampStageToHeroLevel(int stage)
        {
            if (stage < MinAllowedStage) return MinAllowedStage;
            if (stage > MaxAllowedStage) return MaxAllowedStage;
            return stage;
        }

        public static int XpToNextLevel
        {
            get
            {
                if (Level >= MaxHeroLevel) return 0;
                return 100 + (Level - 1) * 80 + (Level - 1) * (Level - 1) * 10;
            }
        }

        public static int BonusMaxHp => VitalityRank * 15;
        public static int BonusMeleeDamage => StrengthRank * 4;
        public static int BonusFireballDamage => StrengthRank * 3;
        public static float DashCooldownFactor => Math.Max(0.55f, 1f - AgilityRank * 0.08f);

        public static bool AddXp(int amount)
        {
            if (amount <= 0 || Level >= MaxHeroLevel) return false;

            Xp += amount;
            bool leveledUp = false;

            while (Level < MaxHeroLevel && Xp >= XpToNextLevel)
            {
                Xp -= XpToNextLevel;
                Level++;
                SkillPoints += 2;
                leveledUp = true;
            }

            if (Level >= MaxHeroLevel) Xp = 0;
            Save();
            return leveledUp;
        }

        public static bool UpgradeStrength()
        {
            if (SkillPoints <= 0) return false;
            SkillPoints--;
            StrengthRank++;
            Save();
            return true;
        }

        public static bool UpgradeVitality()
        {
            if (SkillPoints <= 0) return false;
            SkillPoints--;
            VitalityRank++;
            Save();
            return true;
        }

        public static bool UpgradeAgility()
        {
            if (SkillPoints <= 0) return false;
            SkillPoints--;
            AgilityRank++;
            Save();
            return true;
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return;
                var lines = File.ReadAllLines(SavePath);
                if (lines.Length >= 6)
                {
                    Level = Math.Max(1, Math.Min(MaxHeroLevel, int.Parse(lines[0])));
                    Xp = Math.Max(0, int.Parse(lines[1]));
                    SkillPoints = Math.Max(0, int.Parse(lines[2]));
                    StrengthRank = Math.Max(0, int.Parse(lines[3]));
                    VitalityRank = Math.Max(0, int.Parse(lines[4]));
                    AgilityRank = Math.Max(0, int.Parse(lines[5]));
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                File.WriteAllLines(SavePath, new[]
                {
                    Level.ToString(),
                    Xp.ToString(),
                    SkillPoints.ToString(),
                    StrengthRank.ToString(),
                    VitalityRank.ToString(),
                    AgilityRank.ToString()
                });
            }
            catch { }
        }

        public static void Reset()
        {
            Level = 1;
            Xp = 0;
            SkillPoints = 0;
            StrengthRank = 0;
            VitalityRank = 0;
            AgilityRank = 0;
            Save();
        }
    }
}
