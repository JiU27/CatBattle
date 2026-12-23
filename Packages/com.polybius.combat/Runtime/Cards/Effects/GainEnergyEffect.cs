using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [CreateAssetMenu(fileName = "GainEnergyEffect", menuName = "Combat/Card Effects/Gain Energy")]
    public class GainEnergyEffect : CardEffect
    {
        public int baseAmount = 1;

        public override RuntimeCardEffect CreateRuntime(
            List<ValueOverride> overrides = null,
            EffectTrigger trigger = EffectTrigger.OnPlay,
            CardCondition condition = null,
            List<ValueOverride> conditionOverrides = null)
        {
            var rt = new RuntimeCardEffect(this, trigger, condition, conditionOverrides);
            rt.Set("energy", baseAmount);
            ApplyOverrides(rt, overrides);
            return rt;
        }

        public override string GetDescriptionFragment(RuntimeCardEffect runtime)
        {
            int amount = runtime.Get("energy");
            return Loc.T($"获得 {amount} 点能量", $"Gain {amount} Energy");
        }

        public override void Execute(CardEffectContext ctx)
        {
            int amount = ctx.runtime.Get("energy");
            if (amount > 0)
                EnergyPool.Instance?.Gain(amount);
        }
    }
}
