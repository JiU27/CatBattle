using UnityEngine;

namespace Polybius.Combat
{
    [System.Serializable]
    public class EnemyIntentRuntime
    {
        public EnemyIntentDefinition definition;
        public int amount;
        public int hitCount;
        public int remainingChargeTurns;
        public int requiredPlayerCardCountThisTurn;
        public EnemyCombatant owner;

        public EnemyIntentRuntime(EnemyIntentDefinition def, EnemyCombatant owner, IntentAmountOverride over = null)
        {
            definition = def;
            this.owner = owner;
            if (definition == null) return;

            amount = def.baseAmount;
            hitCount = Mathf.Max(1, def.baseHitCount);
            remainingChargeTurns = def.isChargeAttack ? Mathf.Max(0, def.chargeTurns) : 0;
            requiredPlayerCardCountThisTurn = Mathf.Max(1, def.requiredPlayerCardCountThisTurn);

            if (over != null && over.HasAmount)
                amount = over.amount;
            if (over != null && over.HasHits)
                hitCount = Mathf.Max(1, over.hits);
        }

        public bool IsStillCharging =>
            definition != null && definition.isChargeAttack && remainingChargeTurns > 0;

        public bool TickChargeAndCheckShouldFire()
        {
            if (definition == null) return false;
            if (definition.triggerTiming != EnemyIntentTriggerTiming.OnEnemyTurnStart)
                return false;

            if (definition.isChargeAttack && remainingChargeTurns > 0)
            {
                remainingChargeTurns--;
                if (remainingChargeTurns > 0)
                {
                    CombatLog.Info($"{owner?.name} 蓄力中，还需要 {remainingChargeTurns} 回合");
                    return false;
                }
                CombatLog.Info($"{owner?.name} 蓄力完成");
                return true;
            }

            return true;
        }

        public void OnEnemyTurnStart()
        {
            if (TickChargeAndCheckShouldFire())
                ApplyEffect();
        }

        public void OnPlayerCardPlayedThisTurn()
        {
            if (definition == null) return;
            if (definition.triggerTiming != EnemyIntentTriggerTiming.OnPlayerCardPlayed) return;

            requiredPlayerCardCountThisTurn = Mathf.Max(0, requiredPlayerCardCountThisTurn - 1);
            if (requiredPlayerCardCountThisTurn <= 0)
            {
                ApplyEffect();
                Consume();
            }
        }

        public void ApplyEffect()
        {
            if (definition == null) return;
            bool triggered = false;

            switch (definition.effectType)
            {
                case EnemyIntentEffectType.DamagePlayer:
                    int hits = Mathf.Max(1, hitCount);
                    for (int h = 0; h < hits; h++)
                        triggered |= DealOneHit();
                    break;

                case EnemyIntentEffectType.GainBlock:
                    if (owner != null && !owner.IsDead)
                    {
                        owner.GainBlock(Mathf.Max(0, amount));
                        triggered = true;
                    }
                    break;

                case EnemyIntentEffectType.HealSelf:
                    if (owner != null && !owner.IsDead)
                    {
                        owner.Heal(Mathf.Max(0, amount));
                        triggered = true;
                    }
                    break;

                case EnemyIntentEffectType.DamageSelf:
                    if (owner != null && !owner.IsDead)
                    {
                        owner.TakeDamage(Mathf.Max(0, amount));
                        triggered = true;
                    }
                    break;

                case EnemyIntentEffectType.SpawnEnemies:
                    triggered = SpawnEnemies();
                    break;

                case EnemyIntentEffectType.DiscardPlayerCards:
                    if (DeckRuntime.Instance != null)
                    {
                        DeckRuntime.Instance.DiscardRandomCards(Mathf.Max(1, amount));
                        triggered = true;
                    }
                    break;

                case EnemyIntentEffectType.DoNothing:
                    triggered = true;
                    break;
            }

            if (triggered)
                NotifyTriggered();
        }

        public bool DealOneHit()
        {
            if (PlayerCombatant.Instance == null) return false;
            int damage = CombatHooks.ApplyEnemyAttackDamage(amount, owner);
            PlayerCombatant.Instance.TakeDamage(damage, owner);
            return true;
        }

        public void NotifyTriggered()
        {
            if (owner == null || definition == null) return;
            var controller = owner.GetComponent<EnemyIntentController>();
            if (controller == null) return;
            controller.RegisterIntentTriggered(definition);
            if (controller.IsIntentExhausted(definition))
                Consume();
        }

        public string BuildPreviewText()
        {
            if (definition == null) return string.Empty;

            if (!string.IsNullOrEmpty(definition.descriptionTextLoc.Value))
            {
                return definition.descriptionTextLoc.Value
                    .Replace("{amount}", amount.ToString())
                    .Replace("{hits}", hitCount.ToString())
                    .Replace("{charge}", remainingChargeTurns.ToString())
                    .Replace("{requiredCards}", requiredPlayerCardCountThisTurn.ToString());
            }

            string charge = IsStillCharging
                ? Loc.T($"蓄力 {remainingChargeTurns}：", $"Charge {remainingChargeTurns}: ")
                : string.Empty;

            switch (definition.effectType)
            {
                case EnemyIntentEffectType.DamagePlayer:
                    return hitCount > 1
                        ? charge + Loc.T($"攻击 {amount} ×{hitCount}", $"Attack {amount} ×{hitCount}")
                        : charge + Loc.T($"攻击 {amount}", $"Attack {amount}");
                case EnemyIntentEffectType.GainBlock:
                    return charge + Loc.T($"格挡 {amount}", $"Block {amount}");
                case EnemyIntentEffectType.HealSelf:
                    return charge + Loc.T($"治疗 {amount}", $"Heal {amount}");
                case EnemyIntentEffectType.DamageSelf:
                    return charge + Loc.T($"自伤 {amount}", $"Self damage {amount}");
                case EnemyIntentEffectType.SpawnEnemies:
                    return charge + Loc.T("召唤", "Summon");
                case EnemyIntentEffectType.DiscardPlayerCards:
                    return charge + Loc.T($"弃牌 {amount}", $"Discard {amount}");
                default:
                    return charge + Loc.T("无行动", "Idle");
            }
        }

        private bool SpawnEnemies()
        {
            if (definition.enemiesToSpawn == null || definition.enemiesToSpawn.Length == 0)
                return false;

            foreach (var prefab in definition.enemiesToSpawn)
            {
                if (prefab == null) continue;
                Vector3 pos = owner != null
                    ? owner.transform.position + new Vector3(Random.Range(-1.5f, 1.5f), 0f, 0f)
                    : Vector3.zero;
                var go = Object.Instantiate(prefab, pos, Quaternion.identity);
                var combatant = go.GetComponent<EnemyCombatant>();
                if (combatant != null)
                {
                    EnemyRoster.Instance?.Register(combatant);
                    go.GetComponent<EnemyIntentPlanner>()?.PlanNextIntent();
                }
            }
            return true;
        }

        private void Consume()
        {
            owner?.GetComponent<EnemyIntentController>()?.RemoveIntent(this);
        }
    }
}
