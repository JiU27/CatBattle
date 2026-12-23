using UnityEngine;

namespace CatHeroes
{
    [CreateAssetMenu(menuName = "Cat Heroes/Boss Data")]
    public sealed class BossData : ScriptableObject
    {
        public string DisplayName;
        public ElementType Element;
        public int MaxHp;
        public int ShieldCap;
        public int BasicDamage;
        public int HeavyDamage;
        public int ChargeShield;
        public float ChargeBonus;
        public BossActionKind[] Cycle;
        public Sprite Idle;
        public Sprite Basic;
        public Sprite Charge;
        public Sprite Heavy;
        public Sprite Hurt;
    }
}
