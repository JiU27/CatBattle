using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatHeroes
{
    public sealed class BattleSession : MonoBehaviour
    {
        public BattleConfig Config;
        public BattleEngine Engine { get; private set; }
        public float Speed = 1f;
        public bool Busy { get; private set; }

        public System.Action StateChanged;
        public System.Action<BattleEvent> EventPlayed;

        Coroutine _runner;

        void Awake()
        {
            if (Config == null)
                Config = GameSession.Config;
            Engine = new BattleEngine();
            Engine.Changed += () => StateChanged?.Invoke();
            Restart();
        }

        public void Restart()
        {
            StopAllCoroutines();
            Busy = false;
            _runner = null;
            var rules = Config != null ? Config.ToRuleset() : BattleRuleset.CreateGddA();
            Engine.Start(rules, rules.Seed);
            Speed = GameSession.AnimSpeed;
            var fx = FindFirstObjectByType<BattleFx>();
            if (fx != null) fx.Clear();
            var stage = FindFirstObjectByType<BattleStage>();
            if (stage != null) stage.ClearPresentation();
            AudioDirector.Ensure().ClearBattle();
            StateChanged?.Invoke();
        }

        public bool TryPlay(int handIndex, int target, out string error)
        {
            if (!Engine.TrySubmit(handIndex, target, out error))
                return false;
            Kick();
            return true;
        }

        public void EndTurn()
        {
            Engine.RequestEndTurn();
            Kick();
        }

        public void ChooseHeal(int hero)
        {
            if (Engine.ChooseHealTarget(hero))
                Kick();
        }

        public void SetSpeed(float speed)
        {
            Speed = Mathf.Approximately(speed, 2f) ? 2f : 1f;
            GameSession.AnimSpeed = Speed;
        }

        public void BackToMenu()
        {
            SceneManager.LoadScene("MainMenu");
        }

        void Kick()
        {
            if (_runner == null)
                _runner = StartCoroutine(RunQueue());
        }

        IEnumerator RunQueue()
        {
            Busy = true;
            while (true)
            {
                if (Engine.Phase == BattlePhase.WaitingHealChoice)
                    break;
                if (Engine.Queue.Count == 0 && !Engine.EndTurnRequested)
                    break;

                int before = Engine.Events.Count;
                bool more = Engine.ResolveNext();
                for (int i = before; i < Engine.Events.Count; i++)
                    EventPlayed?.Invoke(Engine.Events[i]);
                StateChanged?.Invoke();

                float wait = 0.28f / Mathf.Max(0.5f, Speed);
                if (Engine.ComboLock)
                    wait = 0.55f / Mathf.Max(0.5f, Speed);
                yield return new WaitForSeconds(wait);

                if (!more && Engine.Phase != BattlePhase.WaitingHealChoice && Engine.Queue.Count == 0 && !Engine.EndTurnRequested)
                    break;
            }
            Busy = false;
            _runner = null;
            StateChanged?.Invoke();
        }
    }
}
