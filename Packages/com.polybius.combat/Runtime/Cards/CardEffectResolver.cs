using UnityEngine;

namespace Polybius.Combat
{
    public class CardEffectResolver : MonoBehaviour
    {
        public static CardEffectResolver Instance { get; private set; }
        public static CardInstance CurrentSourceCard;

        public DeckRuntime deck;
        public EnergyPool energy;
        public TurnController turns;

        private void Awake()
        {
            Instance = this;
            if (deck == null) deck = GetComponent<DeckRuntime>();
            if (energy == null) energy = GetComponent<EnergyPool>();
            if (turns == null) turns = GetComponent<TurnController>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool TryPlay(CardInstance card, EnemyCombatant target, out CardPlayBlockReason reason)
        {
            reason = CardPlayBlockReason.Invalid;
            if (card == null || card.template == null)
                return false;

            if (card.IsUnplayable)
            {
                reason = CardPlayBlockReason.Unplayable;
                return false;
            }

            if (turns != null && !turns.CanPlayerAct())
            {
                reason = CardPlayBlockReason.NotPlayerTurn;
                return false;
            }

            if (card.template.NeedsSingleTarget && (target == null || target.IsDead))
            {
                reason = CardPlayBlockReason.NeedTarget;
                return false;
            }

            if (energy != null)
            {
                if (card.IsXCost)
                {
                    int x = energy.CurrentEnergy;
                    if (x > 0) energy.TryPay(x);
                    card.lastXPaid = x;
                }
                else if (!energy.TryPay(card.cost))
                {
                    reason = CardPlayBlockReason.NotEnoughEnergy;
                    return false;
                }
            }

            reason = CardPlayBlockReason.None;
            return true;
        }

        public void ExecutePlayEffects(CardInstance card, EnemyCombatant target, System.Action onComplete)
        {
            if (card == null)
            {
                onComplete?.Invoke();
                return;
            }

            ExecuteFrom(card, target, 0, onComplete);
        }

        private void ExecuteFrom(CardInstance card, EnemyCombatant target, int startIndex, System.Action onComplete)
        {
            CurrentSourceCard = card;

            for (int i = startIndex; i < card.runtimeEffects.Count; i++)
            {
                var runtime = card.runtimeEffects[i];
                if (runtime?.source == null) continue;
                if (runtime.trigger != EffectTrigger.OnPlay) continue;
                if (runtime.IsConditional && runtime.runtimeCondition != null &&
                    !runtime.condition.IsMet(runtime.runtimeCondition))
                    continue;

                var ctx = new CardEffectContext
                {
                    card = card,
                    runtime = runtime,
                    singleTarget = target,
                    targetType = card.TargetType,
                    deck = deck != null ? deck : DeckRuntime.Instance,
                    coroutineRunner = this
                };

                if (runtime.source.IsAsync)
                {
                    int next = i + 1;
                    ctx.onComplete = () => ExecuteFrom(card, target, next, onComplete);
                    runtime.source.Execute(ctx);
                    return;
                }

                runtime.source.Execute(ctx);
            }

            CurrentSourceCard = null;
            onComplete?.Invoke();
        }
    }
}
