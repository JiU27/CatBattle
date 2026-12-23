using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [CreateAssetMenu(fileName = "CancelIntentEffect", menuName = "Combat/Card Effects/Cancel Enemy Intent")]
    public class CancelIntentEffect : CardEffect
    {
        public override RuntimeCardEffect CreateRuntime(
            List<ValueOverride> overrides = null,
            EffectTrigger trigger = EffectTrigger.OnPlay,
            CardCondition condition = null,
            List<ValueOverride> conditionOverrides = null)
        {
            var rt = new RuntimeCardEffect(this, trigger, condition, conditionOverrides);
            ApplyOverrides(rt, overrides);
            return rt;
        }

        public override string GetDescriptionFragment(RuntimeCardEffect runtime)
        {
            return Loc.T("取消一个敌人意图", "Cancel an enemy intent");
        }

        public override void Execute(CardEffectContext ctx)
        {
            var roster = EnemyRoster.Instance;
            if (roster == null) return;

            EnemyCombatant preferred = ctx.singleTarget;
            if (preferred != null)
            {
                var controller = preferred.GetComponent<EnemyIntentController>();
                if (controller != null && controller.CancelOneIntent())
                    return;
            }

            foreach (var enemy in roster.GetLivingEnemies())
            {
                var controller = enemy.GetComponent<EnemyIntentController>();
                if (controller != null && controller.CancelOneIntent())
                    return;
            }
        }
    }
}
