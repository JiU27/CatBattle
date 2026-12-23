using System;
using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    [DefaultExecutionOrder(-50)]
    public class EnemyRoster : MonoBehaviour
    {
        public static EnemyRoster Instance { get; private set; }

        public readonly List<EnemyCombatant> activeEnemies = new List<EnemyCombatant>();

        public event Action OnAllEnemiesDead;

        public bool CombatCleared { get; private set; }

        public bool HasLivingEnemies
        {
            get
            {
                for (int i = 0; i < activeEnemies.Count; i++)
                {
                    var enemy = activeEnemies[i];
                    if (enemy != null && !enemy.IsDead) return true;
                }
                return false;
            }
        }

        private bool _hadEnemies;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Register(EnemyCombatant enemy)
        {
            if (enemy == null || activeEnemies.Contains(enemy)) return;
            activeEnemies.Add(enemy);
            _hadEnemies = true;
            CombatCleared = false;
        }

        public void Unregister(EnemyCombatant enemy)
        {
            activeEnemies.Remove(enemy);
        }

        public List<EnemyCombatant> GetLivingEnemies()
        {
            var list = new List<EnemyCombatant>();
            foreach (var enemy in activeEnemies)
            {
                if (enemy != null && !enemy.IsDead)
                    list.Add(enemy);
            }
            return list;
        }

        public void NotifyEnemyDied(EnemyCombatant enemy)
        {
            if (!_hadEnemies || HasLivingEnemies) return;
            CombatCleared = true;
            CombatLog.Info("所有敌人已被击败");
            OnAllEnemiesDead?.Invoke();
        }

        public void CollectSceneEnemies()
        {
#if UNITY_2023_1_OR_NEWER
            var found = FindObjectsByType<EnemyCombatant>(FindObjectsSortMode.None);
#else
            var found = FindObjectsOfType<EnemyCombatant>();
#endif
            foreach (var enemy in found)
                Register(enemy);
        }
    }
}
