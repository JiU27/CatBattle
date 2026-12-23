using UnityEngine;

namespace CatHeroes
{
    [CreateAssetMenu(menuName = "Cat Heroes/Hero Data")]
    public sealed class HeroData : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public string Role;
        public int MaxHp;
        public int PassiveValue;
        public string PassiveText;
        public CharacterVisualData Visual;
    }
}
