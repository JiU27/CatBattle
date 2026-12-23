using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [CreateAssetMenu(fileName = "CardsPlayedCondition", menuName = "Combat/Card Conditions/Cards Played")]
    public class CardsPlayedCondition : CardCondition
    {
        public int baseRequiredCards = 3;

        public override RuntimeCardCondition CreateRuntime(List<ValueOverride> overrides = null)
        {
            var rt = new RuntimeCardCondition(this);
            rt.Set("required", baseRequiredCards);
            ApplyOverrides(rt, overrides);
            return rt;
        }

        public override bool IsMet(RuntimeCardCondition runtime)
        {
            int required = Mathf.Max(1, runtime.Get("required"));
            return TurnController.Instance != null && TurnController.Instance.cardsPlayedThisTurn >= required;
        }

        public override string GetDescriptionFragment(RuntimeCardCondition runtime)
        {
            int req = runtime.Get("required");
            return Loc.T($"本回合出满 {req} 张牌", $"you have played {req} cards this turn");
        }
    }
}
