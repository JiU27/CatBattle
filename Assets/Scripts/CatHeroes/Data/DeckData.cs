using UnityEngine;

namespace CatHeroes
{
    [CreateAssetMenu(menuName = "Cat Heroes/Deck Data")]
    public sealed class DeckData : ScriptableObject
    {
        public CardData[] Cards;
    }
}
