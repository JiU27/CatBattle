using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [CreateAssetMenu(fileName = "SelfDamageEffect", menuName = "Combat/Card Effects/Self Damage")]
    public class SelfDamageEffect : CardEffect
    {
        public int baseDamage = 3;

        public override RuntimeCardEffect CreateRuntime(
            List<ValueOverride> overrides = null,
            EffectTrigger trigger = EffectTrigger.OnPlay,
            CardCondition condition = null,
            List<ValueOverride> conditionOverrides = null)
        {
            var rt = new RuntimeCardEffect(this, trigger, condition, conditionOverrides);
            rt.Set("damage", baseDamage);
            ApplyOverrides(rt, overrides);
            return rt;
        }

        public override string GetDescriptionFragment(RuntimeCardEffect runtime)
        {
            int dmg = runtime.Get("damage");
            return Loc.T($"对自己造成 {dmg} 点伤害", $"Take {dmg} damage");
        }

        public override void Execute(CardEffectContext ctx)
        {
            int dmg = ctx.runtime.Get("damage");
            if (dmg > 0)
                PlayerCombatant.Instance?.TakeDamage(dmg);
        }
    }
}
