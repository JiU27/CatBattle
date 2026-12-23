using UnityEngine;

namespace CatHeroes
{
    [CreateAssetMenu(menuName = "Cat Heroes/Card Data")]
    public sealed class CardData : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public HeroId Owner;
        public bool TeamCard;
        public ElementType Element;
        public int Cost;
        public int Count;
        public int Value;
        public CardTargetKind Target;
        public CardEffectKind Effect;
        public bool CountsAsAttack;
        public bool ApplyBurn;
        public bool DrawAfter;
        public bool CleanseBurn;
        [TextArea] public string Description;
        public CardPresentationData Presentation;
    }
}
