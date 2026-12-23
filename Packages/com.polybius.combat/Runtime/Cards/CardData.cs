using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [CreateAssetMenu(fileName = "Card", menuName = "Combat/Card Data")]
    public class CardData : ScriptableObject
    {
        public string id;
        public LocalizedString cardNameLoc;
        public Sprite artwork;
        public CardType cardType = CardType.Skill;
        public CardTargetType targetType = CardTargetType.None;
        public int cost = 1;
        public bool isXCost;
        public bool exhaustOnPlay;
        public bool unplayable;
        public List<CardEffectSlot> effectSlots = new List<CardEffectSlot>();
        public LocalizedString descriptionOverrideLoc;

        public string DisplayName =>
            string.IsNullOrEmpty(cardNameLoc.Value) ? name : cardNameLoc.Value;

        public bool NeedsSingleTarget => targetType == CardTargetType.SingleEnemy;
    }
}
