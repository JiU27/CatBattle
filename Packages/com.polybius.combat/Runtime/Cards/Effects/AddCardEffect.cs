using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [CreateAssetMenu(fileName = "AddCardEffect", menuName = "Combat/Card Effects/Add Card")]
    public class AddCardEffect : CardEffect
    {
        public CardData cardToAdd;
        public int baseCount = 1;
        public AddCardDestination destination = AddCardDestination.Hand;
        public DrawPileInsertion drawPileInsertion = DrawPileInsertion.Random;

        public override RuntimeCardEffect CreateRuntime(
            List<ValueOverride> overrides = null,
            EffectTrigger trigger = EffectTrigger.OnPlay,
            CardCondition condition = null,
            List<ValueOverride> conditionOverrides = null)
        {
            var rt = new RuntimeCardEffect(this, trigger, condition, conditionOverrides);
            rt.Set("count", Mathf.Max(0, baseCount));
            ApplyOverrides(rt, overrides);
            return rt;
        }

        public override string GetDescriptionFragment(RuntimeCardEffect runtime)
        {
            int count = runtime.Get("count");
            string cardName = cardToAdd != null ? cardToAdd.DisplayName : "???";
            string place = destination == AddCardDestination.Hand
                ? Loc.T("手牌", "your hand")
                : destination == AddCardDestination.DiscardPile
                    ? Loc.T("弃牌堆", "the discard pile")
                    : Loc.T("抽牌堆", "the draw pile");
            return Loc.T($"将 {count} 张 {cardName} 加入{place}", $"Add {count} {cardName} to {place}");
        }

        public override void Execute(CardEffectContext ctx)
        {
            int count = ctx.runtime != null ? ctx.runtime.Get("count") : baseCount;
            var deck = ctx.deck != null ? ctx.deck : DeckRuntime.Instance;
            if (count <= 0 || cardToAdd == null || deck == null) return;

            for (int i = 0; i < count; i++)
                deck.AddCard(cardToAdd, destination, drawPileInsertion);
        }
    }
}
