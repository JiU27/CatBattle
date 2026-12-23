using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    public abstract class CardEffect : ScriptableObject
    {
        public abstract void Execute(CardEffectContext ctx);

        public abstract RuntimeCardEffect CreateRuntime(
            List<ValueOverride> overrides = null,
            EffectTrigger trigger = EffectTrigger.OnPlay,
            CardCondition condition = null,
            List<ValueOverride> conditionOverrides = null);

        public abstract string GetDescriptionFragment(RuntimeCardEffect runtime);

        public virtual bool IsAttack => false;
        public virtual bool RequiresSingleTarget => false;
        public virtual bool IsAsync => false;

        protected static void ApplyOverrides(RuntimeCardEffect rt, List<ValueOverride> overrides)
        {
            if (overrides == null) return;
            foreach (var ov in overrides)
            {
                if (string.IsNullOrEmpty(ov.key)) continue;
                rt.Set(ov.key, ov.value);
            }
        }
    }

    [System.Serializable]
    public class RuntimeCardEffect
    {
        public CardEffect source;
        public Dictionary<string, int> values = new Dictionary<string, int>();
        public EffectTrigger trigger = EffectTrigger.OnPlay;
        public CardCondition condition;
        public RuntimeCardCondition runtimeCondition;

        public RuntimeCardEffect() { }

        public RuntimeCardEffect(
            CardEffect source,
            EffectTrigger trigger = EffectTrigger.OnPlay,
            CardCondition condition = null,
            List<ValueOverride> conditionOverrides = null)
        {
            this.source = source;
            this.trigger = trigger;
            this.condition = condition;
            if (condition != null)
                runtimeCondition = condition.CreateRuntime(conditionOverrides);
        }

        public bool IsConditional => condition != null;

        public int Get(string key, int fallback = 0)
        {
            if (values == null) return fallback;
            return values.TryGetValue(key, out int v) ? v : fallback;
        }

        public void Set(string key, int value)
        {
            if (values == null) values = new Dictionary<string, int>();
            values[key] = value;
        }
    }

    public class CardEffectContext
    {
        public CardInstance card;
        public RuntimeCardEffect runtime;
        public EnemyCombatant singleTarget;
        public CardTargetType targetType;
        public DeckRuntime deck;
        public MonoBehaviour coroutineRunner;
        public System.Action onComplete;

        public EnemyCombatant ResolveRandomTarget()
        {
            var roster = EnemyRoster.Instance;
            if (roster == null) return null;
            var alive = roster.GetLivingEnemies();
            if (alive.Count == 0) return null;
            return alive[CombatRng.Battle.Range(0, alive.Count)];
        }

        public EnemyCombatant ResolveSingleTarget()
        {
            if (singleTarget != null && !singleTarget.IsDead)
                return singleTarget;
            return ResolveRandomTarget();
        }
    }

    [System.Serializable]
    public class CardEffectSlot
    {
        public CardEffect effect;
        public EffectTrigger trigger = EffectTrigger.OnPlay;
        public CardCondition condition;
        public List<ValueOverride> overrides = new List<ValueOverride>();
        public List<ValueOverride> conditionOverrides = new List<ValueOverride>();
    }
}
