using System;
using System.Reflection;

namespace WindowsFormsApp1
{
    public static class CombatSystem
    {
        public static int GetMeleeDamage(bool starActive, bool fortifyActive, bool parryWindowActive)
        {
            int baseDmg = 24;
            int rankBonus = ReadProgressInt("WeaponRank", "WeaponTier", "AttackRank", "SwordTier") * 6;
            int flatBonus = ReadProgressInt("UpgradeDamage", "DamageBonus", "BonusDamage", "AttackBonus")
                            + HeroProgression.BonusMeleeDamage;

            float mult = 1f;
            mult += ReadProgressInt("WeaponRank", "WeaponTier", "AttackRank", "SwordTier") * 0.16f;
            mult += ReadProgressInt("UpgradeLevel", "AttackLevel") * 0.08f;

            if (fortifyActive) mult += 0.25f;
            if (starActive) mult += 0.35f;
            if (parryWindowActive) mult += 0.30f;

            return Math.Max(1, (int)Math.Round((baseDmg + rankBonus + flatBonus) * mult));
        }

        public static int GetFireballDamage(bool fortifyActive)
        {
            int baseDmg = 32;
            int rankBonus = ReadProgressInt("WeaponRank", "WeaponTier", "AttackRank", "SwordTier") * 5;
            int flatBonus = ReadProgressInt("UpgradeDamage", "DamageBonus", "BonusDamage", "FireballBonus")
                            + HeroProgression.BonusFireballDamage;

            float mult = 1f;
            mult += ReadProgressInt("WeaponRank", "WeaponTier", "AttackRank", "SwordTier") * 0.14f;
            if (fortifyActive) mult += 0.25f;

            return Math.Max(1, (int)Math.Round((baseDmg + rankBonus + flatBonus) * mult));
        }

        public static int GetDashDamage(bool starActive)
        {
            int baseDmg = starActive ? 28 : 14;
            int rankBonus = ReadProgressInt("WeaponRank", "WeaponTier", "AttackRank", "SwordTier") * 4;
            float mult = 1f + ReadProgressInt("ArmorRank", "ArmorTier") * 0.10f;

            if (starActive) mult += 0.30f;

            return Math.Max(1, (int)Math.Round((baseDmg + rankBonus) * mult));
        }

        public static int ComputeIncomingDamage(int baseDamage, bool fortifyActive, bool starActive, bool dashActive)
        {
            if (starActive || dashActive) return 0;

            int armorRank = Math.Max(0, GameProgress.ArmorRank);
            float armorReduction = Math.Min(0.75f, armorRank * 0.12f);
            float mult = 1f - armorReduction;

            if (fortifyActive) mult *= 0.65f;

            return Math.Max(1, (int)Math.Round(baseDamage * mult));
        }

        private static int ReadProgressInt(params string[] memberNames)
        {
            Type t = typeof(GameProgress);
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;

            for (int i = 0; i < memberNames.Length; i++)
            {
                string name = memberNames[i];
                PropertyInfo prop = t.GetProperty(name, flags);
                if (prop != null && prop.PropertyType == typeof(int))
                    return (int)prop.GetValue(null);

                FieldInfo field = t.GetField(name, flags);
                if (field != null && field.FieldType == typeof(int))
                    return (int)field.GetValue(null);
            }

            return 0;
        }
    }
}
