using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [CreateAssetMenu(fileName = "DamageEffect", menuName = "Combat/Card Effects/Damage")]
    public class DamageEffect : CardEffect
    {
        public int baseDamage = 6;
        public int baseHitCount = 1;

        public override bool IsAttack => true;

        public override RuntimeCardEffect CreateRuntime(
            List<ValueOverride> overrides = null,
            EffectTrigger trigger = EffectTrigger.OnPlay,
            CardCondition condition = null,
            List<ValueOverride> conditionOverrides = null)
        {
            var rt = new RuntimeCardEffect(this, trigger, condition, conditionOverrides);
            rt.Set("damage", baseDamage);
            rt.Set("hitCount", baseHitCount);
            ApplyOverrides(rt, overrides);
            return rt;
        }

        public override string GetDescriptionFragment(RuntimeCardEffect runtime)
        {
            int dmg = runtime.Get("damage");
            int hits = Mathf.Max(1, runtime.Get("hitCount"));
            if (hits > 1)
                return Loc.T($"造成 {dmg} 点伤害 ×{hits}", $"Deal {dmg} damage ×{hits}");
            return Loc.T($"造成 {dmg} 点伤害", $"Deal {dmg} damage");
        }

        public override void Execute(CardEffectContext ctx)
        {
            int damage = ctx.runtime.Get("damage");
            int hits = Mathf.Max(1, ctx.runtime.Get("hitCount"));
            if (damage <= 0) return;

            switch (ctx.targetType)
            {
                case CardTargetType.AllEnemies:
                    HitAll(ctx, damage, hits);
                    break;
                case CardTargetType.RandomEnemy:
                    for (int h = 0; h < hits; h++)
                    {
                        var rnd = ctx.ResolveRandomTarget();
                        if (rnd != null) Hit(ctx, rnd, damage);
                    }
                    break;
                default:
                    var single = ctx.ResolveSingleTarget();
                    if (single != null)
                    {
                        for (int h = 0; h < hits; h++)
                            Hit(ctx, single, damage);
                    }
                    else
                    {
                        HitAll(ctx, damage, hits);
                    }
                    break;
            }
        }

        private static void HitAll(CardEffectContext ctx, int damage, int hits)
        {
            var roster = EnemyRoster.Instance;
            if (roster == null) return;
            var alive = roster.GetLivingEnemies();
            foreach (var enemy in alive)
            {
                for (int h = 0; h < hits; h++)
                    Hit(ctx, enemy, damage);
            }
        }

        private static void Hit(CardEffectContext ctx, EnemyCombatant target, int damage)
        {
            if (target == null || target.IsDead) return;
            int modified = CombatHooks.ApplyCardDamage(damage, ctx.card, target);
            target.TakeDamage(modified);
        }
    }
}
