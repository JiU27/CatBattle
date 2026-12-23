using System;
using UnityEngine;

namespace Polybius.Combat
{
    public class PlayerCombatant : MonoBehaviour
    {
        public static PlayerCombatant Instance { get; private set; }

        public int maxHP = 80;
        public int currentHP;
        public int currentBlock;

        public event Action<int, int> OnHPChanged;
        public event Action<int> OnBlockChanged;
        public event Action OnDead;

        public bool IsDead => currentHP <= 0;

        private void Awake()
        {
            Instance = this;
            if (currentHP <= 0)
                currentHP = maxHP;
            NotifyHP();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ResetForBattle(int hp, int max)
        {
            maxHP = Mathf.Max(1, max);
            currentHP = Mathf.Clamp(hp, 0, maxHP);
            currentBlock = 0;
            NotifyHP();
            OnBlockChanged?.Invoke(currentBlock);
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
            CombatLog.Info($"玩家获得 {amount} 点格挡，当前 {currentBlock}");
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead) return;
            currentHP = Mathf.Min(maxHP, currentHP + amount);
            NotifyHP();
            CombatLog.Info($"玩家恢复 {amount} 点生命，当前 {currentHP}/{maxHP}");
        }

        public void TakeDamage(int amount, EnemyCombatant attacker = null)
        {
            if (amount <= 0 || IsDead) return;

            amount = CombatHooks.ApplyPlayerIncomingDamage(amount, attacker);
            if (amount <= 0) return;

            if (currentBlock > 0)
            {
                int blocked = Mathf.Min(currentBlock, amount);
                currentBlock -= blocked;
                amount -= blocked;
                OnBlockChanged?.Invoke(currentBlock);
                CombatLog.Info($"格挡吸收了 {blocked} 点伤害，剩余格挡 {currentBlock}");
            }

            if (amount <= 0) return;

            currentHP = Mathf.Max(0, currentHP - amount);
            NotifyHP();
            CombatLog.Info($"玩家受到 {amount} 点伤害，当前 {currentHP}/{maxHP}");

            if (currentHP <= 0)
                OnDead?.Invoke();
        }

        private void NotifyHP()
        {
            OnHPChanged?.Invoke(currentHP, maxHP);
        }
    }
}
