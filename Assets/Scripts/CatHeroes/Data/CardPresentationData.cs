using UnityEngine;

namespace CatHeroes
{
    [CreateAssetMenu(menuName = "Cat Heroes/Card Presentation")]
    public sealed class CardPresentationData : ScriptableObject
    {
        public Sprite Illustration;
        public Sprite Icon;
        public Color Accent = Color.white;
    }
}
