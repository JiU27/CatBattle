using UnityEngine;

namespace CatHeroes
{
    [CreateAssetMenu(menuName = "Cat Heroes/Status Effect")]
    public sealed class StatusEffectData : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public Sprite Icon;
        public bool PiercesShield;
    }
}
