using System;
using UnityEngine;

namespace Polybius.Combat
{
    public class TurnController : MonoBehaviour
    {
        public static TurnController Instance { get; private set; }

        public TurnState state { get; private set; } = TurnState.Busy;
        public int cardsPlayedThisTurn;
        public int cardsPerTurn = 5;
        public int turnIndex;

        public event Action<TurnState> OnTurnStateChanged;
        public event Action OnPlayerTurnStarted;
        public event Action OnEnemyTurnStarted;

        public DeckRuntime deck;
        public EnergyPool energy;
        public PlayerCombatant player;

        private TurnState _stateBeforeHold = TurnState.PlayerTurn;
        private bool _held;

        private void Awake()
        {
            Instance = this;
            if (deck == null) deck = GetComponent<DeckRuntime>();
            if (energy == null) energy = GetComponent<EnergyPool>();
            if (player == null) player = GetComponent<PlayerCombatant>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool CanPlayerAct() => state == TurnState.PlayerTurn && !_held;

        public void StartPlayerTurn()
        {
            if (player != null && player.IsDead) return;
            if (EnemyRoster.Instance != null && EnemyRoster.Instance.CombatCleared) return;

            SetState(TurnState.Busy);
            turnIndex++;
            cardsPlayedThisTurn = 0;
            player?.ResetBlock();
            energy?.StartTurn();
            deck?.DrawMultiple(cardsPerTurn);
            SetState(TurnState.PlayerTurn);
            CombatLog.Info($"==== 玩家回合 {turnIndex} ====");
            OnPlayerTurnStarted?.Invoke();
        }

        public void EndPlayerTurn()
        {
            if (state != TurnState.PlayerTurn) return;
            if (EnemyRoster.Instance != null && EnemyRoster.Instance.CombatCleared) return;

            NotifyTiming(EnemyIntentTriggerTiming.OnPlayerTurnEnd);
            deck?.DiscardHand();
            RunEnemyTurn();
        }

        public void RegisterCardPlayed(CardInstance card)
        {
            cardsPlayedThisTurn++;
            var roster = EnemyRoster.Instance;
            if (roster == null) return;
            foreach (var enemy in roster.GetLivingEnemies())
                enemy.GetComponent<EnemyIntentController>()?.OnPlayerCardPlayed();
        }

        public void ReplanEnemyIntents()
        {
            var roster = EnemyRoster.Instance;
            if (roster == null) return;

            foreach (var enemy in roster.activeEnemies)
            {
                if (enemy == null || enemy.IsDead) continue;
                enemy.GetComponent<EnemyIntentController>()?.ClearNonChargingIntents();
                enemy.GetComponent<EnemyIntentPlanner>()?.PlanNextIntent();
            }
        }

        public void Hold()
        {
            if (_held) return;
            _held = true;
            _stateBeforeHold = state == TurnState.Busy ? TurnState.PlayerTurn : state;
            SetState(TurnState.Busy);
        }

        public void Resume()
        {
            if (!_held) return;
            _held = false;
            if (player != null && player.IsDead) return;
            if (EnemyRoster.Instance != null && EnemyRoster.Instance.CombatCleared) return;
            SetState(_stateBeforeHold == TurnState.EnemyTurn ? TurnState.PlayerTurn : _stateBeforeHold);
        }

        private void RunEnemyTurn()
        {
            SetState(TurnState.EnemyTurn);
            CombatLog.Info("---- 敌人回合 ----");
            OnEnemyTurnStarted?.Invoke();

            var roster = EnemyRoster.Instance;
            if (roster != null)
            {
                var snapshot = roster.GetLivingEnemies();
                foreach (var enemy in snapshot)
                {
                    if (enemy == null || enemy.IsDead) continue;
                    enemy.GetComponent<EnemyIntentController>()?.ExecuteEnemyTurnStart();
                    if (player != null && player.IsDead)
                        return;
                }

                foreach (var enemy in roster.GetLivingEnemies())
                    enemy.GetComponent<EnemyIntentController>()?.HandleTiming(EnemyIntentTriggerTiming.OnEnemyTurnEnd);
            }

            if (player != null && player.IsDead)
                return;

            ReplanEnemyIntents();
            StartPlayerTurn();
        }

        private static void NotifyTiming(EnemyIntentTriggerTiming timing)
        {
            var roster = EnemyRoster.Instance;
            if (roster == null) return;
            foreach (var enemy in roster.GetLivingEnemies())
                enemy.GetComponent<EnemyIntentController>()?.HandleTiming(timing);
        }

        private void SetState(TurnState next)
        {
            state = next;
            OnTurnStateChanged?.Invoke(state);
        }
    }
}
