using UnityEngine;

namespace Polybius.Combat
{
    public enum EnemyIntentTriggerTiming
    {
        OnEnemyTurnStart,
        OnEnemyTurnEnd,
        OnPlayerTurnEnd,
        OnPlayerCardPlayed,
        OnDeath
    }

    public enum EnemyIntentEffectType
    {
        DamagePlayer = 0,
        GainBlock = 1,
        HealSelf = 2,
        DamageSelf = 3,
        SpawnEnemies = 4,
        DiscardPlayerCards = 5,
        DoNothing = 6
    }

    [CreateAssetMenu(fileName = "EnemyIntent", menuName = "Combat/Enemy Intent")]
    public class EnemyIntentDefinition : ScriptableObject
    {
        public string intentId;
        public LocalizedString displayNameLoc;
        public EnemyIntentEffectType effectType;
        public EnemyIntentTriggerTiming triggerTiming = EnemyIntentTriggerTiming.OnEnemyTurnStart;
        public int baseAmount = 6;
        public int baseHitCount = 1;
        public bool isChargeAttack;
        public int chargeTurns;
        public int requiredPlayerCardCountThisTurn = 1;
        public GameObject[] enemiesToSpawn;
        public EnemyIntentDefinition[] exclusiveIntents;
        public int maxSuccessfulTriggers;
        public LocalizedString descriptionTextLoc;

        public string DisplayName =>
            string.IsNullOrEmpty(displayNameLoc.Value) ? name : displayNameLoc.Value;
    }
}
