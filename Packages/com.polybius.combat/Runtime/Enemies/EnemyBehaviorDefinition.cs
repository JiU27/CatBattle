using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    public enum EnemyBehaviorTransitionCondition
    {
        HpBelowPercent,
        LoopsCompleted,
        TurnCountAtLeast,
        AliveEnemiesAtMost
    }

    [System.Serializable]
    public class EnemyBehaviorTransition
    {
        public EnemyBehaviorTransitionCondition condition;
        public float threshold = 0.5f;
        public string targetStateName;
    }

    [System.Serializable]
    public class IntentAmountOverride
    {
        public EnemyIntentDefinition intent;
        public int amount;
        public int hits;
        public bool HasAmount => amount > 0;
        public bool HasHits => hits > 0;
    }

    [System.Serializable]
    public class EnemyBehaviorTurn
    {
        public EnemyIntentDefinition[] intents;
        public int weight = 1;
        public int maxConsecutiveUses;
        public int cooldownTurns;
        public bool useOnlyOnce;
        public bool onlyOnFirstPickInState;
        public bool notOnFirstPickInState;
        public EnemyIntentDefinition[] exclusiveWithIntents;
        public IntentAmountOverride[] amountOverrides;

        public IntentAmountOverride FindOverride(EnemyIntentDefinition def)
        {
            if (def == null || amountOverrides == null) return null;
            foreach (var o in amountOverrides)
            {
                if (o != null && o.intent == def)
                    return o;
            }
            return null;
        }

        public IEnumerable<EnemyIntentDefinition> GetAllIntents()
        {
            if (intents == null) yield break;
            foreach (var def in intents)
                yield return def;
        }

        public bool ContainsIntent(EnemyIntentDefinition def)
        {
            if (def == null || intents == null) return false;
            for (int i = 0; i < intents.Length; i++)
            {
                if (intents[i] == def) return true;
            }
            return false;
        }
    }

    [System.Serializable]
    public class EnemyBehaviorState
    {
        public string stateName;
        public bool pickRandomly;
        public List<EnemyBehaviorTurn> turns = new List<EnemyBehaviorTurn>();
        public List<EnemyBehaviorTransition> transitions = new List<EnemyBehaviorTransition>();
    }

    [CreateAssetMenu(fileName = "EnemyBehavior", menuName = "Combat/Enemy Behavior")]
    public class EnemyBehaviorDefinition : ScriptableObject
    {
        public List<EnemyBehaviorState> states = new List<EnemyBehaviorState>();

        public int FindStateIndex(string stateName)
        {
            if (string.IsNullOrEmpty(stateName)) return -1;
            for (int i = 0; i < states.Count; i++)
            {
                if (states[i] != null && states[i].stateName == stateName)
                    return i;
            }
            return -1;
        }
    }
}
