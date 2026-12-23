using System;
using UnityEngine;

namespace Polybius.Combat
{
    public class EnemyCombatant : MonoBehaviour
    {
        public string enemyId;
        public int maxHP = 40;
        public int currentHP;
        public int currentBlock;

        public event Action<int, int> OnHPChanged;
        public event Action<int> OnBlockChanged;
        public event Action OnDead;

        public bool IsDead => currentHP <= 0;
        public float HpPercent => maxHP > 0 ? (float)currentHP / maxHP : 0f;

        private bool _deadNotified;

        private void Awake()
        {
            if (currentHP <= 0)
                currentHP = maxHP;
            EnemyRoster.Instance?.Register(this);
            NotifyHP();
        }

        private void OnEnable()
        {
            EnemyRoster.Instance?.Register(this);
        }

        private void OnDestroy()
        {
            EnemyRoster.Instance?.Unregister(this);
        }

        public void ResetBlock()
        {
            if (currentBlock == 0) return;
            currentBlock = 0;
            OnBlockChanged?.Invoke(currentBlock);
        }

        public void GainBlock(int amount)
        {
            if (amount <= 0 || IsDead) return;
            currentBlock += amount;
            OnBlockChanged?.Invoke(currentBlock);
            CombatLog.Info($"{name} 获得 {amount} 点格挡，当前 {currentBlock}");
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead) return;
            currentHP = Mathf.Min(maxHP, currentHP + amount);
            NotifyHP();
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || IsDead) return;

            if (currentBlock > 0)
            {
                int blocked = Mathf.Min(currentBlock, amount);
                currentBlock -= blocked;
                amount -= blocked;
                OnBlockChanged?.Invoke(currentBlock);
            }

            if (amount <= 0) return;

            currentHP = Mathf.Max(0, currentHP - amount);
            NotifyHP();
            CombatLog.Info($"{name} 受到 {amount} 点伤害，当前 {currentHP}/{maxHP}");

            if (currentHP <= 0 && !_deadNotified)
            {
                _deadNotified = true;
                GetComponent<EnemyIntentController>()?.OnOwnerDeath();
                OnDead?.Invoke();
                EnemyRoster.Instance?.NotifyEnemyDied(this);
            }
        }

        private void NotifyHP()
        {
            OnHPChanged?.Invoke(currentHP, maxHP);
        }
    }
}
