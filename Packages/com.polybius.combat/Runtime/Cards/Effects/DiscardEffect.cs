using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [CreateAssetMenu(fileName = "DiscardEffect", menuName = "Combat/Card Effects/Discard")]
    public class DiscardEffect : CardEffect
    {
        public int baseDiscardCount = 1;

        [Tooltip("true = 随机弃牌。false = 交给 CombatDirector.DiscardChooser；没有选择器时仍随机弃牌。")]
        public bool discardRandomly = true;

        public override bool IsAsync => !discardRandomly;

        public override RuntimeCardEffect CreateRuntime(
            List<ValueOverride> overrides = null,
            EffectTrigger trigger = EffectTrigger.OnPlay,
            CardCondition condition = null,
            List<ValueOverride> conditionOverrides = null)
        {
            var rt = new RuntimeCardEffect(this, trigger, condition, conditionOverrides);
            rt.Set("discard", baseDiscardCount);
            ApplyOverrides(rt, overrides);
            return rt;
        }

        public override string GetDescriptionFragment(RuntimeCardEffect runtime)
        {
            int disc = runtime.Get("discard");
            return discardRandomly
                ? Loc.T($"随机弃 {disc} 张牌", $"Discard {disc} random card(s)")
                : Loc.T($"弃 {disc} 张牌", $"Discard {disc} card(s)");
        }

        public override void Execute(CardEffectContext ctx)
        {
            int count = Mathf.Max(0, ctx.runtime.Get("discard"));
            var deck = ctx.deck != null ? ctx.deck : DeckRuntime.Instance;
            if (count <= 0 || deck == null)
            {
                ctx.onComplete?.Invoke();
                return;
            }

            if (!discardRandomly && CombatDirector.Instance != null && CombatDirector.Instance.DiscardChooser != null)
            {
                CombatDirector.Instance.DiscardChooser(count, chosen =>
                {
                    if (chosen != null)
                    {
                        foreach (var card in chosen)
                            deck.DiscardFromHand(card);
                    }
                    ctx.onComplete?.Invoke();
                });
                return;
            }

            deck.DiscardRandomCards(count);
            ctx.onComplete?.Invoke();
        }
    }
}
