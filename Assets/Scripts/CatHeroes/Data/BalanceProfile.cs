using UnityEngine;

namespace CatHeroes
{
    [CreateAssetMenu(menuName = "Cat Heroes/Balance Profile")]
    public sealed class BalanceProfile : ScriptableObject
    {
        public string Id = "Baseline";
        public string Notes;
        public int BossHpOverride;
        public int WarriorHpOverride;
        public int AssassinHpOverride;
        public int PriestHpOverride;
    }
}
