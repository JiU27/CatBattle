using System;
using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    /// <summary>
    /// Battle entry point. Put this on the same object as the other combat components,
    /// assign a starting deck, then call <see cref="BeginBattle"/>.
    /// </summary>
    public class CombatDirector : MonoBehaviour
    {
        public static CombatDirector Instance { get; private set; }

        [Header("Setup")]
        public List<CardData> startingDeck = new List<CardData>();
        public int playerMaxHP = 80;
        public int cardsPerTurn = 5;
        public int maxEnergy = 3;
        public long seed = 12345;
        public int battleIndex = 1;
        public bool autoStart = true;

        [Header("Optional enemy prefabs")]
        public GameObject[] enemyPrefabs;
        public Transform enemySpawnRoot;

        public TurnController turns;
        public DeckRuntime deck;
        public EnergyPool energy;
        public PlayerCombatant player;
        public EnemyRoster roster;
        public CardEffectResolver resolver;

        public event Action OnBattleWon;
        public event Action OnBattleLost;

        /// <summary>
        /// Optional hand-discard picker. count + callback(chosen cards).
        /// If unset, discard effects fall back to random discard.
        /// </summary>
        public Action<int, Action<List<CardInstance>>> DiscardChooser;

        private bool _battleStarted;
        private bool _battleEnded;

        private void Awake()
        {
            Instance = this;
            BindComponents();
        }

        private void Start()
        {
            if (autoStart)
                BeginBattle();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void BeginBattle()
        {
            if (_battleStarted) return;
            BindComponents();
            _battleStarted = true;
            _battleEnded = false;

            CombatRng.Initialize(seed);
            CombatRng.BeginBattle(battleIndex);

            if (player != null)
            {
                player.ResetForBattle(playerMaxHP, playerMaxHP);
                player.OnDead -= HandlePlayerDead;
                player.OnDead += HandlePlayerDead;
            }

            if (energy != null)
                energy.maxEnergy = maxEnergy;

            if (turns != null)
                turns.cardsPerTurn = cardsPerTurn;

            SpawnConfiguredEnemies();
            roster?.CollectSceneEnemies();

            if (roster != null)
            {
                roster.OnAllEnemiesDead -= HandleVictory;
                roster.OnAllEnemiesDead += HandleVictory;
            }

            deck?.Setup(startingDeck);
            turns?.ReplanEnemyIntents();
            turns?.StartPlayerTurn();
            CombatLog.Info("战斗开始");
        }

        public bool TryPlayCard(CardInstance card, EnemyCombatant target = null)
        {
            if (_battleEnded || resolver == null) return false;
            if (!resolver.TryPlay(card, target, out var reason))
            {
                CombatLog.Info($"出牌失败：{card?.DisplayName} ({reason})");
                return false;
            }

            deck?.RemoveFromHand(card);
            turns?.Hold();
            resolver.ExecutePlayEffects(card, target, () =>
            {
                turns?.RegisterCardPlayed(card);
                deck?.MovePlayedCardToPile(card);
                turns?.Resume();
                CheckBattleEnd();
            });
            return true;
        }

        public bool TryPlayCardFromHand(int handIndex, EnemyCombatant target = null)
        {
            if (deck == null || handIndex < 0 || handIndex >= deck.hand.Count)
                return false;
            return TryPlayCard(deck.hand[handIndex], target);
        }

        public void EndPlayerTurn()
        {
            if (_battleEnded) return;
            turns?.EndPlayerTurn();
            CheckBattleEnd();
        }

        public void HoldForSequence()
        {
            turns?.Hold();
        }

        public void ResumeAfterSequence()
        {
            turns?.Resume();
        }

        private void BindComponents()
        {
            if (turns == null) turns = GetComponent<TurnController>() ?? gameObject.AddComponent<TurnController>();
            if (deck == null) deck = GetComponent<DeckRuntime>() ?? gameObject.AddComponent<DeckRuntime>();
            if (energy == null) energy = GetComponent<EnergyPool>() ?? gameObject.AddComponent<EnergyPool>();
            if (player == null) player = GetComponent<PlayerCombatant>() ?? gameObject.AddComponent<PlayerCombatant>();
            if (roster == null) roster = GetComponent<EnemyRoster>() ?? gameObject.AddComponent<EnemyRoster>();
            if (resolver == null) resolver = GetComponent<CardEffectResolver>() ?? gameObject.AddComponent<CardEffectResolver>();

            turns.deck = deck;
            turns.energy = energy;
            turns.player = player;
            resolver.deck = deck;
            resolver.energy = energy;
            resolver.turns = turns;
        }

        private void SpawnConfiguredEnemies()
        {
            if (enemyPrefabs == null) return;
            Transform root = enemySpawnRoot != null ? enemySpawnRoot : transform;
            for (int i = 0; i < enemyPrefabs.Length; i++)
            {
                if (enemyPrefabs[i] == null) continue;
                var go = Instantiate(enemyPrefabs[i], root);
                go.transform.localPosition = new Vector3(i * 2f, 0f, 0f);
            }
        }

        private void HandleVictory()
        {
            if (_battleEnded) return;
            _battleEnded = true;
            turns?.Hold();
            CombatLog.Info("战斗胜利");
            OnBattleWon?.Invoke();
        }

        private void HandlePlayerDead()
        {
            if (_battleEnded) return;
            _battleEnded = true;
            turns?.Hold();
            CombatLog.Info("战斗失败");
            OnBattleLost?.Invoke();
        }

        private void CheckBattleEnd()
        {
            if (_battleEnded) return;
            if (player != null && player.IsDead)
                HandlePlayerDead();
            else if (roster != null && roster.CombatCleared)
                HandleVictory();
        }
    }
}
