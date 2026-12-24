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
        bool _turnEndPresenting;

        void Awake()
        {
            if (Config == null)
                Config = GameSession.Config;
            Engine = new BattleEngine();
            Engine.Changed += OnEngineChanged;
            Restart();
        }

        public void Restart()
        {
            StopAllCoroutines();
            Busy = false;
            _turnEndPresenting = false;
            _runner = null;
            var rules = Config != null ? Config.ToRuleset() : BattleRuleset.CreateGddA();
            Engine.Start(rules, rules.Seed);
            Speed = GameSession.AnimSpeed;
            var fx = FindFirstObjectByType<BattleFx>();
            if (fx != null) fx.Clear();
            var stage = FindFirstObjectByType<BattleStage>();
            if (stage != null) stage.ClearPresentation();
            var hud = FindFirstObjectByType<BattleHud>();
            if (hud != null) hud.ClearPresentation();
            AudioDirector.Ensure().ClearBattle();
            StateChanged?.Invoke();
        }

        public bool PresentationLocked
        {
            get
            {
                return _turnEndPresenting;
            }
        }

        void OnEngineChanged()
        {
            if (!Busy)
                StateChanged?.Invoke();
        }

        public bool TryPlay(int handIndex, int target, out string error)
        {
            if (PresentationLocked)
            {
                error = "演出尚未结束";
                return false;
            }
            if (!Engine.TrySubmit(handIndex, target, out error))
                return false;
            Kick();
            return true;
        }

        public void EndTurn()
        {
            if (PresentationLocked)
                return;
            Engine.RequestEndTurn();
            Kick();
        }

        public void ChooseHeal(int hero)
        {
            if (PresentationLocked)
                return;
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
            var stage = FindFirstObjectByType<BattleStage>();
            var hud = FindFirstObjectByType<BattleHud>();
            while (true)
            {
                if (Engine.Phase == BattlePhase.WaitingHealChoice)
                    break;
                if (Engine.Queue.Count == 0 && !Engine.EndTurnRequested)
                    break;

                if (Engine.Queue.Count == 0 && Engine.EndTurnRequested)
                    _turnEndPresenting = true;
                if (hud != null)
                    hud.FreezeFromEngine();
                int before = Engine.Events.Count;
                bool more = Engine.ResolveNext();
                for (int i = before; i < Engine.Events.Count; i++)
                {
                    var ev = Engine.Events[i];
                    if (hud != null)
                        hud.PresentEvent(ev);
                    EventPlayed?.Invoke(ev);
                    float wait = PresentationWait(ev, stage);
                    if (wait > 0f)
                        yield return new WaitForSeconds(wait);
                    if (stage != null)
                    {
                        while (stage.IsPresenting)
                            yield return null;
                    }
                    if (hud != null)
                    {
                        hud.ApplyPendingHit();
                        hud.ApplyPendingDeath();
                    }
                    var fx = FindFirstObjectByType<BattleFx>();
                    if (fx != null)
                        fx.ApplyBossHit();
                }
                StateChanged?.Invoke();

                if (!more && Engine.Phase != BattlePhase.WaitingHealChoice && Engine.Queue.Count == 0 && !Engine.EndTurnRequested)
                    break;
            }
            Busy = false;
            _turnEndPresenting = false;
            _runner = null;
            if (hud != null)
                hud.ClearSnapshot();
            StateChanged?.Invoke();
        }

        float PresentationWait(BattleEvent ev, BattleStage stage)
        {
            float speed = Mathf.Max(0.5f, Speed);
            if (stage != null && ev != null && (ev.Kind == "basic" || ev.Kind == "heavy" || ev.Kind == "charge" || ev.Kind == "damage"))
                return 0f;
            if (Engine.ComboLock)
                return 0.55f / speed;
            if (ev != null && (ev.Kind == "heal" || ev.Kind == "shield" || ev.Kind == "taunt" || ev.Kind == "burn"))
                return 0.22f / speed;
            return 0.12f / speed;
        }
    }
}
