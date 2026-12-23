using System;
using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    public class DeckRuntime : MonoBehaviour
    {
        public static DeckRuntime Instance { get; private set; }

        public readonly List<CardInstance> drawPile = new List<CardInstance>();
        public readonly List<CardInstance> hand = new List<CardInstance>();
        public readonly List<CardInstance> discardPile = new List<CardInstance>();
        public readonly List<CardInstance> exhaustPile = new List<CardInstance>();

        public event Action OnPilesChanged;

        public int DrawPileCount => drawPile.Count;
        public int HandCount => hand.Count;
        public int DiscardPileCount => discardPile.Count;
        public int ExhaustPileCount => exhaustPile.Count;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Setup(IList<CardData> startingDeck)
        {
            drawPile.Clear();
            hand.Clear();
            discardPile.Clear();
            exhaustPile.Clear();

            if (startingDeck != null)
            {
                foreach (var data in startingDeck)
                {
                    if (data != null)
                        drawPile.Add(new CardInstance(data));
                }
            }

            Shuffle(drawPile);
            Notify();
        }

        public void DrawMultiple(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!DrawOne())
                    break;
            }
        }

        public bool DrawOne()
        {
            if (drawPile.Count == 0)
            {
                if (discardPile.Count == 0)
                {
                    CombatLog.Info("没有牌可以抽了");
                    return false;
                }
                ReshuffleDiscardIntoDraw();
            }

            var card = drawPile[0];
            drawPile.RemoveAt(0);
            hand.Add(card);
            ResolveTrigger(card, EffectTrigger.OnDraw);
            CombatLog.Info($"抽到 {card.DisplayName}");
            Notify();
            return true;
        }

        public void DiscardHand()
        {
            var snapshot = new List<CardInstance>(hand);
            hand.Clear();
            foreach (var card in snapshot)
            {
                ResolveTrigger(card, EffectTrigger.OnDiscard);
                discardPile.Add(card);
            }
            CombatLog.Info($"弃掉整手牌。抽牌堆 {drawPile.Count}，弃牌堆 {discardPile.Count}");
            Notify();
        }

        public void DiscardRandomCards(int count)
        {
            count = Mathf.Min(count, hand.Count);
            for (int i = 0; i < count; i++)
            {
                if (hand.Count == 0) break;
                int idx = CombatRng.Battle.Range(0, hand.Count);
                DiscardFromHand(hand[idx]);
            }
        }

        public void DiscardFromHand(CardInstance card)
        {
            if (card == null || !hand.Remove(card)) return;
            ResolveTrigger(card, EffectTrigger.OnDiscard);
            discardPile.Add(card);
            Notify();
        }

        public void RemoveFromHand(CardInstance card)
        {
            if (card == null) return;
            hand.Remove(card);
            Notify();
        }

        public void MovePlayedCardToPile(CardInstance card)
        {
            if (card == null) return;
            if (card.ExhaustOnPlay)
                exhaustPile.Add(card);
            else
                discardPile.Add(card);
            Notify();
        }

        public void AddCard(CardData data, AddCardDestination destination, DrawPileInsertion insertion = DrawPileInsertion.Random)
        {
            if (data == null) return;
            var instance = new CardInstance(data);
            switch (destination)
            {
                case AddCardDestination.Hand:
                    hand.Add(instance);
                    break;
                case AddCardDestination.DiscardPile:
                    discardPile.Add(instance);
                    break;
                default:
                    InsertIntoDrawPile(instance, insertion);
                    break;
            }
            Notify();
        }

        public void InsertIntoDrawPile(CardInstance card, DrawPileInsertion insertion)
        {
            if (card == null) return;
            switch (insertion)
            {
                case DrawPileInsertion.Top:
                    drawPile.Insert(0, card);
                    break;
                case DrawPileInsertion.Bottom:
                    drawPile.Add(card);
                    break;
                default:
                    int idx = drawPile.Count == 0 ? 0 : CombatRng.Battle.Range(0, drawPile.Count + 1);
                    drawPile.Insert(idx, card);
                    break;
            }
        }

        private void ReshuffleDiscardIntoDraw()
        {
            drawPile.AddRange(discardPile);
            discardPile.Clear();
            Shuffle(drawPile);
            CombatLog.Info("弃牌堆洗回抽牌堆");
        }

        private static void Shuffle(List<CardInstance> pile)
        {
            for (int i = pile.Count - 1; i > 0; i--)
            {
                int j = CombatRng.Battle.Range(0, i + 1);
                var tmp = pile[i];
                pile[i] = pile[j];
                pile[j] = tmp;
            }
        }

        private static void ResolveTrigger(CardInstance card, EffectTrigger trigger)
        {
            if (card?.runtimeEffects == null) return;
            var ctx = new CardEffectContext
            {
                card = card,
                targetType = card.TargetType,
                deck = Instance,
                coroutineRunner = Instance
            };

            foreach (var rt in card.runtimeEffects)
            {
                if (rt?.source == null || rt.trigger != trigger) continue;
                if (rt.IsConditional && rt.runtimeCondition != null && !rt.condition.IsMet(rt.runtimeCondition))
                    continue;
                ctx.runtime = rt;
                rt.source.Execute(ctx);
            }
        }

        private void Notify()
        {
            OnPilesChanged?.Invoke();
        }
    }

    public enum AddCardDestination
    {
        Hand,
        DrawPile,
        DiscardPile
    }
}
