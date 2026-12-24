using UnityEngine;

namespace CatHeroes
{
    public sealed class BattleStage : MonoBehaviour
    {
        public SpriteRenderer Background;
        public SpriteRenderer Boss;
        public BattleConfig Config;
        public BattleSession Session;

        Sprite _idle;
        Sprite _basic;
        Sprite _charge;
        Sprite _heavy;
        Sprite _hurt;

        void Start()
        {
            if (Config == null)
                Config = GameSession.Config;
            if (Config != null)
            {
                if (Background != null && Config.Background != null)
                    Background.sprite = Config.Background;
                if (Config.Boss != null)
                {
                    _idle = Config.Boss.Idle;
                    _basic = Config.Boss.Basic;
                    _charge = Config.Boss.Charge;
                    _heavy = Config.Boss.Heavy;
                    _hurt = Config.Boss.Hurt;
                }
            }
            ShowIdle();
            if (Session != null)
            {
                Session.EventPlayed += OnEvent;
                Session.StateChanged += RefreshPose;
            }
        }

        void OnDestroy()
        {
            if (Session == null) return;
            Session.EventPlayed -= OnEvent;
            Session.StateChanged -= RefreshPose;
        }

        void RefreshPose()
        {
            if (Session == null || Session.Engine == null || Boss == null)
                return;
            var intent = Session.Engine.CurrentIntent();
            if (Session.Engine.Outcome != BattleOutcome.None && Session.Engine.BossHp <= 0 && _hurt != null)
                Boss.sprite = _hurt;
            else if (intent.Action == BossActionKind.Charge && _charge != null)
                Boss.sprite = _charge;
            else if (intent.Action == BossActionKind.Heavy && _heavy != null)
                Boss.sprite = _idle;
            else
                ShowIdle();
        }

        void OnEvent(BattleEvent ev)
        {
            if (Boss == null) return;
            if (ev.Kind == "basic" && _basic != null) Boss.sprite = _basic;
            else if (ev.Kind == "heavy" && _heavy != null) Boss.sprite = _heavy;
            else if (ev.Kind == "charge" && _charge != null) Boss.sprite = _charge;
            else if (ev.Kind == "damage" && _hurt != null) Boss.sprite = _hurt;
        }

        void ShowIdle()
        {
            if (Boss != null && _idle != null)
                Boss.sprite = _idle;
        }
    }
}
