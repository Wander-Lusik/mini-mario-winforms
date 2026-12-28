using System;

namespace WindowsFormsApp1
{
    public static class CombatSystem
    {
        // Базовый урон ближнего боя с учётом прокачки Адреналина и бафов
        public static int GetMeleeDamage(bool starActive, bool fortifyActive, bool parryWindowActive)
        {
            float dmg = 12f;
            dmg += GameProgress.AdrenalineRank * 6f; // +6 за ранг адреналина

            if (fortifyActive) dmg *= 1.25f;       // +25% в стойкости
            if (parryWindowActive) dmg *= 1.45f;   // контр-окно
            if (starActive) dmg *= 2.0f;          // звезда

            return Math.Max(1, (int)Math.Round(dmg));
        }

        // Урон рывка (если есть ранг Шипов — бьёт, иначе 0)
        public static int GetDashDamage(bool starActive)
        {
            if (GameProgress.DashThornsRank <= 0 && !starActive)
                return 0;

            float dmg = GameProgress.DashThornsRank * 8f;
            if (starActive) dmg += 15f;
            return Math.Max(1, (int)Math.Round(dmg));
        }

        // Урон выстрела [F]
        public static int GetFireballDamage(bool fortifyActive)
        {
            float dmg = 20f + GameProgress.AdrenalineRank * 4f;
            if (fortifyActive) dmg *= 1.2f;
            return Math.Max(1, (int)Math.Round(dmg));
        }

        // Входящий урон по игроку с учётом Брони, Стойкости и Щита
        public static int ComputeIncomingDamage(int rawDamage, bool fortifyActive, bool starActive, bool dashing)
        {
            if (starActive || dashing) return 0;

            float mul = GameProgress.ArmorDamageMultiplier; // уже учитывает -12%/ранг
            if (fortifyActive) mul *= 0.5f;

            return Math.Max(1, (int)Math.Round(rawDamage * mul));
        }
    }
}
