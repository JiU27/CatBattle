using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [CreateAssetMenu(fileName = "HealEffect", menuName = "Combat/Card Effects/Heal")]
    public class HealEffect : CardEffect
    {
        public int baseHealAmount = 5;

        public override RuntimeCardEffect CreateRuntime(
            List<ValueOverride> overrides = null,
            EffectTrigger trigger = EffectTrigger.OnPlay,
            CardCondition condition = null,
            List<ValueOverride> conditionOverrides = null)
        {
            var rt = new RuntimeCardEffect(this, trigger, condition, conditionOverrides);
            rt.Set("heal", baseHealAmount);
            ApplyOverrides(rt, overrides);
            return rt;
        }

        public override string GetDescriptionFragment(RuntimeCardEffect runtime)
        {
            int heal = runtime.Get("heal");
            return Loc.T($"恢复 {heal} 点生命", $"Restore {heal} HP");
        }

        public override void Execute(CardEffectContext ctx)
        {
            int heal = ctx.runtime.Get("heal");
            if (heal > 0)
                PlayerCombatant.Instance?.Heal(heal);
        }
    }
}
