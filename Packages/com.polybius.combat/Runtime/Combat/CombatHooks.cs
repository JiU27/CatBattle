using System;

namespace Polybius.Combat
{
    /// <summary>
    /// Optional extension points for systems you will rebuild later
    /// (buffs, relics, tokens, etc.). Leave unset and combat uses raw numbers.
    /// </summary>
    public static class CombatHooks
    {
        public static Func<int, CardInstance, EnemyCombatant, int> ModifyCardDamage;
        public static Func<int, EnemyCombatant, int> ModifyEnemyAttackDamage;
        public static Func<int, EnemyCombatant, int> ModifyPlayerIncomingDamage;

        public static int ApplyCardDamage(int amount, CardInstance card, EnemyCombatant target)
        {
            return ModifyCardDamage != null ? ModifyCardDamage(amount, card, target) : amount;
        }

        public static int ApplyEnemyAttackDamage(int amount, EnemyCombatant attacker)
        {
            return ModifyEnemyAttackDamage != null ? ModifyEnemyAttackDamage(amount, attacker) : amount;
        }

        public static int ApplyPlayerIncomingDamage(int amount, EnemyCombatant attacker)
        {
            return ModifyPlayerIncomingDamage != null ? ModifyPlayerIncomingDamage(amount, attacker) : amount;
        }

        public static void Clear()
        {
            ModifyCardDamage = null;
            ModifyEnemyAttackDamage = null;
            ModifyPlayerIncomingDamage = null;
        }
    }
}
