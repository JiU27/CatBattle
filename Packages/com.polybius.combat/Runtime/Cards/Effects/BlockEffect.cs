using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [CreateAssetMenu(fileName = "BlockEffect", menuName = "Combat/Card Effects/Block")]
    public class BlockEffect : CardEffect
    {
        public int baseBlockAmount = 5;

        public override RuntimeCardEffect CreateRuntime(
            List<ValueOverride> overrides = null,
            EffectTrigger trigger = EffectTrigger.OnPlay,
            CardCondition condition = null,
            List<ValueOverride> conditionOverrides = null)
        {
            var rt = new RuntimeCardEffect(this, trigger, condition, conditionOverrides);
            rt.Set("block", baseBlockAmount);
            ApplyOverrides(rt, overrides);
            return rt;
        }

        public override string GetDescriptionFragment(RuntimeCardEffect runtime)
        {
            int block = runtime.Get("block");
            return Loc.T($"获得 {block} 点格挡", $"Gain {block} Block");
        }

        public override void Execute(CardEffectContext ctx)
        {
            int block = ctx.runtime.Get("block");
            if (block > 0)
                PlayerCombatant.Instance?.GainBlock(block);
        }
    }
}
