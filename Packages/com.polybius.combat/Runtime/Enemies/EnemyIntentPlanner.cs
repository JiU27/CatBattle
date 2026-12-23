using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    public class EnemyIntentPlanner : MonoBehaviour
    {
        public EnemyBehaviorDefinition behavior;
        public EnemyIntentDefinition[] availableIntents;
        public bool useDeterministicSequence;

        public event System.Action<string, string> OnBehaviorStateChanged;

        private int currentTurnCount;
        private int currentStateIndex;
        private int turnStepIndex;
        private int loopsCompletedInState;
        private EnemyBehaviorDefinition runtimeBehavior;
        private EnemyBehaviorTurn lastPickedTurn;
        private readonly Dictionary<EnemyBehaviorTurn, int> turnLastUsedAt = new Dictionary<EnemyBehaviorTurn, int>();
        private readonly Dictionary<EnemyBehaviorTurn, int> turnConsecutiveUses = new Dictionary<EnemyBehaviorTurn, int>();
        private readonly HashSet<EnemyBehaviorTurn> turnsUsedOnce = new HashSet<EnemyBehaviorTurn>();
        private int picksMadeInCurrentState;

        public void PlanNextIntent()
        {
            var owner = GetComponent<EnemyCombatant>();
            var intents = GetComponent<EnemyIntentController>();
            if (owner == null || intents == null || owner.IsDead) return;

            currentTurnCount++;

            var active = ResolveBehavior();
            if (active == null)
            {
                CombatLog.Warn($"{name} 没有配置 behavior 或 availableIntents");
                return;
            }

            PlanFromBehavior(active, intents, owner);
        }

        private EnemyBehaviorDefinition ResolveBehavior()
        {
            if (behavior != null && behavior.states != null && behavior.states.Count > 0)
                return behavior;

            if (runtimeBehavior == null && availableIntents != null && availableIntents.Length > 0)
                runtimeBehavior = BuildWrapperBehavior();

            return runtimeBehavior;
        }

        private EnemyBehaviorDefinition BuildWrapperBehavior()
        {
            var state = new EnemyBehaviorState
            {
                stateName = "Auto",
                pickRandomly = !useDeterministicSequence
            };

            foreach (var intentDef in availableIntents)
            {
                if (intentDef == null) continue;
                state.turns.Add(new EnemyBehaviorTurn { intents = new[] { intentDef }, weight = 1 });
            }

            if (state.turns.Count == 0) return null;

            var def = ScriptableObject.CreateInstance<EnemyBehaviorDefinition>();
            def.name = name + "_AutoBehavior";
            def.states.Add(state);
            return def;
        }

        private void PlanFromBehavior(EnemyBehaviorDefinition def, EnemyIntentController intentManager, EnemyCombatant owner)
        {
            if (currentStateIndex < 0 || currentStateIndex >= def.states.Count)
                currentStateIndex = 0;

            var state = def.states[currentStateIndex];
            if (state?.transitions != null)
            {
                foreach (var tr in state.transitions)
                {
                    if (tr == null || !EvaluateTransition(tr, owner)) continue;

                    int target = def.FindStateIndex(tr.targetStateName);
                    if (target < 0)
                    {
                        CombatLog.Warn($"转换目标 '{tr.targetStateName}' 不存在（敌人：{name}）");
                        continue;
                    }

                    string from = state.stateName;
                    currentStateIndex = target;
                    turnStepIndex = 0;
                    loopsCompletedInState = 0;
                    picksMadeInCurrentState = 0;
                    state = def.states[currentStateIndex];
                    OnBehaviorStateChanged?.Invoke(from, state.stateName);
                    break;
                }
            }

            if (state == null || state.turns == null || state.turns.Count == 0)
            {
                CombatLog.Warn($"行为状态 '{state?.stateName}' 没有配置 turns（敌人：{name}）");
                return;
            }

            EnemyBehaviorTurn turn;
            if (state.pickRandomly)
            {
                turn = PickRandomTurn(state, intentManager);
                if (turn != null)
                    RecordTurnUse(turn);
            }
            else
            {
                turn = state.turns[turnStepIndex % state.turns.Count];
                turnStepIndex++;
                if (turnStepIndex >= state.turns.Count)
                {
                    turnStepIndex = 0;
                    loopsCompletedInState++;
                }
            }

            var chargingDefs = new List<EnemyIntentDefinition>();
            foreach (var rt in intentManager.activeIntents)
            {
                if (rt?.definition != null && rt.IsStillCharging)
                    chargingDefs.Add(rt.definition);
            }

            var chosen = new List<EnemyIntentDefinition>();
            var chosenOverrides = new List<IntentAmountOverride>();
            if (turn != null)
            {
                foreach (var intentDef in turn.GetAllIntents())
                {
                    if (intentDef == null) continue;
                    if (intentManager.IsIntentExhausted(intentDef)) continue;
                    if (!IsCompatibleWithList(intentDef, chargingDefs)) continue;
                    if (!IsCompatibleWithList(intentDef, chosen)) continue;
                    chosen.Add(intentDef);
                    chosenOverrides.Add(turn.FindOverride(intentDef));
                }
            }

            intentManager.AddIntentsForThisTurn(chosen, chosenOverrides, owner);
            CombatLog.Info($"{name} 下一拍意图：{intentManager.BuildPreviewSummary()}");
        }

        private EnemyBehaviorTurn PickRandomTurn(EnemyBehaviorState state, EnemyIntentController intentManager)
        {
            var candidates = new List<EnemyBehaviorTurn>();
            foreach (var t in state.turns)
            {
                if (!PassesHardRules(t, intentManager)) continue;
                if (!PassesSoftRules(t)) continue;
                candidates.Add(t);
            }

            if (candidates.Count == 0)
            {
                foreach (var t in state.turns)
                {
                    if (PassesHardRules(t, intentManager))
                        candidates.Add(t);
                }
            }

            if (candidates.Count == 0) return null;
            return WeightedRandomTurn(candidates);
        }

        private bool PassesHardRules(EnemyBehaviorTurn t, EnemyIntentController intentManager)
        {
            if (t == null || t.weight <= 0) return false;
            if (t.useOnlyOnce && turnsUsedOnce.Contains(t)) return false;
            if (t.onlyOnFirstPickInState && picksMadeInCurrentState > 0) return false;
            if (t.notOnFirstPickInState && picksMadeInCurrentState == 0) return false;

            foreach (var def in t.GetAllIntents())
            {
                if (def == null) continue;
                if (!intentManager.IsIntentExhausted(def))
                    return true;
            }
            return false;
        }

        private bool PassesSoftRules(EnemyBehaviorTurn t)
        {
            if (t.maxConsecutiveUses > 0 && lastPickedTurn == t)
            {
                turnConsecutiveUses.TryGetValue(t, out int cur);
                if (cur >= t.maxConsecutiveUses)
                    return false;
            }

            if (t.cooldownTurns > 0 && turnLastUsedAt.TryGetValue(t, out int lastTurn))
            {
                if (currentTurnCount <= lastTurn + t.cooldownTurns)
                    return false;
            }

            return !IsTurnExclusiveWithLast(t);
        }

        private bool IsTurnExclusiveWithLast(EnemyBehaviorTurn t)
        {
            if (lastPickedTurn == null || lastPickedTurn == t) return false;

            if (t.exclusiveWithIntents != null)
            {
                foreach (var intentDef in t.exclusiveWithIntents)
                {
                    if (lastPickedTurn.ContainsIntent(intentDef)) return true;
                }
            }

            if (lastPickedTurn.exclusiveWithIntents != null)
            {
                foreach (var intentDef in lastPickedTurn.exclusiveWithIntents)
                {
                    if (t.ContainsIntent(intentDef)) return true;
                }
            }

            return false;
        }

        private void RecordTurnUse(EnemyBehaviorTurn t)
        {
            turnLastUsedAt[t] = currentTurnCount;
            if (lastPickedTurn == t)
            {
                turnConsecutiveUses.TryGetValue(t, out int cur);
                turnConsecutiveUses[t] = cur + 1;
            }
            else
            {
                turnConsecutiveUses[t] = 1;
            }

            lastPickedTurn = t;
            if (t.useOnlyOnce)
                turnsUsedOnce.Add(t);
            picksMadeInCurrentState++;
        }

        private bool EvaluateTransition(EnemyBehaviorTransition tr, EnemyCombatant owner)
        {
            switch (tr.condition)
            {
                case EnemyBehaviorTransitionCondition.HpBelowPercent:
                    return owner != null && owner.HpPercent < tr.threshold;
                case EnemyBehaviorTransitionCondition.LoopsCompleted:
                    return loopsCompletedInState >= Mathf.RoundToInt(tr.threshold);
                case EnemyBehaviorTransitionCondition.TurnCountAtLeast:
                    return currentTurnCount >= Mathf.RoundToInt(tr.threshold);
                case EnemyBehaviorTransitionCondition.AliveEnemiesAtMost:
                    int alive = EnemyRoster.Instance != null ? EnemyRoster.Instance.GetLivingEnemies().Count : 0;
                    return alive <= Mathf.RoundToInt(tr.threshold);
                default:
                    return false;
            }
        }

        private static EnemyBehaviorTurn WeightedRandomTurn(List<EnemyBehaviorTurn> turns)
        {
            int totalWeight = 0;
            foreach (var t in turns)
            {
                if (t != null)
                    totalWeight += Mathf.Max(0, t.weight);
            }

            if (totalWeight <= 0)
                return turns[CombatRng.Battle.Range(0, turns.Count)];

            int roll = CombatRng.Battle.Range(0, totalWeight);
            int cumulative = 0;
            foreach (var t in turns)
            {
                if (t == null) continue;
                cumulative += Mathf.Max(0, t.weight);
                if (roll < cumulative)
                    return t;
            }
            return turns[turns.Count - 1];
        }

        private static bool IsCompatibleWithList(EnemyIntentDefinition candidate, List<EnemyIntentDefinition> list)
        {
            if (candidate == null) return false;
            foreach (var other in list)
            {
                if (IsExclusive(candidate, other))
                    return false;
            }
            return true;
        }

        private static bool IsExclusive(EnemyIntentDefinition a, EnemyIntentDefinition b)
        {
            if (a == null || b == null) return false;
            if (Contains(a.exclusiveIntents, b) || Contains(b.exclusiveIntents, a))
                return true;
            return false;
        }

        private static bool Contains(EnemyIntentDefinition[] list, EnemyIntentDefinition def)
        {
            if (list == null || def == null) return false;
            foreach (var item in list)
            {
                if (item == def) return true;
            }
            return false;
        }
    }
}
