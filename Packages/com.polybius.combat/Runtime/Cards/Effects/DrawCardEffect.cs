using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [CreateAssetMenu(fileName = "DrawCardEffect", menuName = "Combat/Card Effects/Draw Cards")]
    public class DrawCardEffect : CardEffect
    {
        public int baseDrawCount = 1;

        public override RuntimeCardEffect CreateRuntime(
            List<ValueOverride> overrides = null,
            EffectTrigger trigger = EffectTrigger.OnPlay,
            CardCondition condition = null,
            List<ValueOverride> conditionOverrides = null)
        {
            var rt = new RuntimeCardEffect(this, trigger, condition, conditionOverrides);
            rt.Set("draw", baseDrawCount);
            ApplyOverrides(rt, overrides);
            return rt;
        }

        public override string GetDescriptionFragment(RuntimeCardEffect runtime)
        {
            int draw = runtime.Get("draw");
            return Loc.T($"抽 {draw} 张牌", $"Draw {draw} card(s)");
        }

        public override void Execute(CardEffectContext ctx)
        {
            int draw = ctx.runtime.Get("draw");
            var deck = ctx.deck != null ? ctx.deck : DeckRuntime.Instance;
            if (draw > 0 && deck != null)
                deck.DrawMultiple(draw);
        }
    }
}
