using UnityEngine;

namespace CatHeroes
{
    [CreateAssetMenu(menuName = "Cat Heroes/Character Visual")]
    public sealed class CharacterVisualData : ScriptableObject
    {
        public Sprite Idle;
        public Sprite Action;
        public Sprite Hurt;
        public Sprite Danger;
        public Sprite Victory;
        public Sprite CutIn;
    }
}
