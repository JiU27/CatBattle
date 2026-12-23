using System;
using UnityEngine;

namespace Polybius.Combat
{
    public class EnergyPool : MonoBehaviour
    {
        public static EnergyPool Instance { get; private set; }

        public int maxEnergy = 3;
        public int CurrentEnergy { get; private set; }

        public event Action<int, int> OnEnergyChanged;

        private void Awake()
        {
            Instance = this;
            StartTurn();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void StartTurn()
        {
            CurrentEnergy = maxEnergy;
            NotifyChanged();
        }

        public bool CanPay(int cost) => cost <= CurrentEnergy;

        public bool TryPay(int cost)
        {
            if (!CanPay(cost)) return false;
            CurrentEnergy -= cost;
            NotifyChanged();
            return true;
        }

        public void Gain(int amount)
        {
            if (amount <= 0) return;
            CurrentEnergy += amount;
            NotifyChanged();
        }

        public void SetCurrent(int value)
        {
            CurrentEnergy = Mathf.Max(0, value);
            NotifyChanged();
        }

        private void NotifyChanged()
        {
            OnEnergyChanged?.Invoke(CurrentEnergy, maxEnergy);
        }
    }
}
