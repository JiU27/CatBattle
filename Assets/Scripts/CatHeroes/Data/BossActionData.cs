using UnityEngine;

namespace CatHeroes
{
    [CreateAssetMenu(menuName = "Cat Heroes/Boss Action")]
    public sealed class BossActionData : ScriptableObject
    {
        public BossActionKind Kind;
        public string DisplayName;
        public Sprite IntentIcon;
        public Sprite Pose;
    }
}
