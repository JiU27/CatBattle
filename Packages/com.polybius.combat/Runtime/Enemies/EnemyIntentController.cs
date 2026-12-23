using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    public class EnemyIntentController : MonoBehaviour
    {
        public readonly List<EnemyIntentRuntime> activeIntents = new List<EnemyIntentRuntime>();

        private readonly Dictionary<EnemyIntentDefinition, int> _successTriggerCounts =
            new Dictionary<EnemyIntentDefinition, int>();

        public void ClearAllIntents()
        {
            activeIntents.Clear();
        }

        public void ClearNonChargingIntents()
        {
            for (int i = activeIntents.Count - 1; i >= 0; i--)
            {
                var rt = activeIntents[i];
                if (rt == null || !rt.IsStillCharging)
                    activeIntents.RemoveAt(i);
            }
        }

        public void AddIntentsForThisTurn(
            IList<EnemyIntentDefinition> defs,
            IList<IntentAmountOverride> amountOverrides,
            EnemyCombatant owner)
        {
            if (defs == null) return;
            for (int i = 0; i < defs.Count; i++)
            {
                var def = defs[i];
                if (def == null) continue;
                var over = amountOverrides != null && i < amountOverrides.Count ? amountOverrides[i] : null;
                activeIntents.Add(new EnemyIntentRuntime(def, owner, over));
            }
        }

        public void ExecuteEnemyTurnStart()
        {
            var owner = GetComponent<EnemyCombatant>();
            owner?.ResetBlock();

            for (int i = activeIntents.Count - 1; i >= 0; i--)
            {
                if (i >= activeIntents.Count) continue;
                activeIntents[i]?.OnEnemyTurnStart();
            }
        }

        public void HandleTiming(EnemyIntentTriggerTiming timing)
        {
            for (int i = activeIntents.Count - 1; i >= 0; i--)
            {
                var rt = activeIntents[i];
                if (rt?.definition == null) continue;
                if (rt.definition.triggerTiming != timing) continue;
                rt.ApplyEffect();
            }
        }

        public void OnPlayerCardPlayed()
        {
            for (int i = activeIntents.Count - 1; i >= 0; i--)
                activeIntents[i]?.OnPlayerCardPlayedThisTurn();
        }

        public void OnOwnerDeath()
        {
            HandleTiming(EnemyIntentTriggerTiming.OnDeath);
            ClearAllIntents();
        }

        public bool CancelOneIntent()
        {
            for (int i = activeIntents.Count - 1; i >= 0; i--)
            {
                var rt = activeIntents[i];
                if (rt?.definition == null) continue;
                if (rt.definition.triggerTiming != EnemyIntentTriggerTiming.OnEnemyTurnStart) continue;
                RemoveIntent(rt);
                CombatLog.Info($"取消了意图：{rt.BuildPreviewText()}");
                return true;
            }
            return false;
        }

        public void RemoveIntent(EnemyIntentRuntime rt)
        {
            if (rt != null)
                activeIntents.Remove(rt);
        }

        public bool IsIntentExhausted(EnemyIntentDefinition def)
        {
            if (def == null || def.maxSuccessfulTriggers <= 0) return false;
            _successTriggerCounts.TryGetValue(def, out int count);
            return count >= def.maxSuccessfulTriggers;
        }

        public void RegisterIntentTriggered(EnemyIntentDefinition def)
        {
            if (def == null) return;
            _successTriggerCounts.TryGetValue(def, out int count);
            _successTriggerCounts[def] = count + 1;
        }

        public string BuildPreviewSummary()
        {
            if (activeIntents.Count == 0) return Loc.T("无意图", "No intent");
            var parts = new List<string>();
            foreach (var rt in activeIntents)
            {
                if (rt != null)
                    parts.Add(rt.BuildPreviewText());
            }
            return string.Join(" | ", parts);
        }
    }
}
