using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatHeroes
{
    public sealed class BattleHud : MonoBehaviour
    {
        public BattleSession Session;
        public BattleConfig Config;
        public TMP_FontAsset MediumFont;
        public TMP_FontAsset BoldFont;
        public RectTransform HandRoot;
        public RectTransform DragLayer;
        public Image DragArrow;
        public TextMeshProUGUI TurnText;
        public TextMeshProUGUI BossName;
        public TextMeshProUGUI BossHpText;
        public Image BossHpFill;
        public TextMeshProUGUI IntentText;
        public TextMeshProUGUI EnergyText;
        public TextMeshProUGUI PileText;
        public TextMeshProUGUI ComboText;
        public TextMeshProUGUI LogText;
        public TextMeshProUGUI PreviewText;
        public GameObject LogPanel;
        public GameObject ResultPanel;
        public TextMeshProUGUI ResultText;
        public Button EndTurnButton;
        public Button SpeedButton;
        public TextMeshProUGUI SpeedLabel;
        public HeroHudSlot[] Heroes;
        public Sprite CardFrame;
        public Sprite PanelSprite;

        readonly List<CardView> _cards = new List<CardView>();
        CardView _drag;
        int _pendingHand = -1;

        void Start()
        {
            if (Session == null)
                Session = FindFirstObjectByType<BattleSession>();
            if (Config == null)
                Config = GameSession.Config;
            if (Session != null)
            {
                Session.StateChanged += Refresh;
                if (Session.Engine == null || Session.Engine.Rules == null)
                    Session.Restart();
            }
            if (EndTurnButton != null)
                EndTurnButton.onClick.AddListener(() => Session.EndTurn());
            if (SpeedButton != null)
                SpeedButton.onClick.AddListener(ToggleSpeed);
            BindNamedButton("LogButton", ToggleLog);
            BindNamedButton("Restart", Restart);
            BindNamedButton("Menu", BackToMenu);
            if (LogPanel != null)
                LogPanel.SetActive(false);
            EnsureHeroSlots();
            Refresh();
        }

        void EnsureHeroSlots()
        {
            bool missing = Heroes == null || Heroes.Length < 3;
            if (!missing)
            {
                for (int i = 0; i < Heroes.Length; i++)
                    if (Heroes[i] == null) missing = true;
            }
            if (!missing)
                return;
            var found = FindObjectsByType<HeroHudSlot>(FindObjectsSortMode.None);
            System.Array.Sort(found, (a, b) => string.CompareOrdinal(a.gameObject.name, b.gameObject.name));
            Heroes = found;
        }

        void OnDestroy()
        {
            if (Session != null)
                Session.StateChanged -= Refresh;
        }

        public void ToggleLog()
        {
            if (LogPanel != null)
                LogPanel.SetActive(!LogPanel.activeSelf);
        }

        public void Restart()
        {
            Session.Restart();
            if (ResultPanel != null)
                ResultPanel.SetActive(false);
        }

        public void BackToMenu()
        {
            Session.BackToMenu();
        }

        void ToggleSpeed()
        {
            Session.SetSpeed(Session.Speed < 1.5f ? 2f : 1f);
            if (SpeedLabel != null)
                SpeedLabel.text = Session.Speed > 1.5f ? "2×" : "1×";
        }

        public void Refresh()
        {
            if (Session == null || Session.Engine == null)
                return;
            var e = Session.Engine;
            if (TurnText != null) TurnText.text = "回合 " + e.Turn + " / " + e.Rules.MaxTurns;
            if (BossName != null) BossName.text = e.Rules.Boss.DisplayName + " · 风";
            if (BossHpText != null) BossHpText.text = e.BossHp + " / " + e.Rules.Boss.MaxHp + (e.BossShield > 0 ? "  盾" + e.BossShield : "") + (e.BossBurn > 0 ? "  燃" + e.BossBurn : "");
            if (BossHpFill != null) BossHpFill.fillAmount = e.Rules.Boss.MaxHp <= 0 ? 0 : (float)e.BossHp / e.Rules.Boss.MaxHp;
            var intent = e.CurrentIntent();
            if (IntentText != null)
            {
                string target = intent.Target >= 0 ? e.Rules.Heroes[intent.Target].DisplayName : "无";
                IntentText.text = intent.Label + (intent.Action == BossActionKind.Charge ? "" : " → " + target) + "\n" + intent.NextHint;
            }
            if (EnergyText != null) EnergyText.text = e.Energy + " / " + e.Rules.EnergyPerTurn;
            if (PileText != null) PileText.text = "抽牌 " + e.Deck.Count + "    弃牌 " + e.Discard.Count + "    手牌 " + e.Hand.Count;
            if (ComboText != null)
            {
                int n = e.AttacksQueuedOrResolved;
                ComboText.text = n >= 2 ? "连击 " + n + "  下一张攻击 +5" : "连击 " + n + " / 3";
            }
            if (LogText != null)
            {
                int start = Mathf.Max(0, e.Log.Count - 12);
                LogText.text = string.Join("\n", e.Log.GetRange(start, e.Log.Count - start));
            }
            if (SpeedLabel != null) SpeedLabel.text = Session.Speed > 1.5f ? "2×" : "1×";
            if (EndTurnButton != null) EndTurnButton.interactable = e.Outcome == BattleOutcome.None && e.Phase != BattlePhase.Ended;

            for (int i = 0; i < 3; i++)
            {
                if (Heroes != null && i < Heroes.Length && Heroes[i] != null)
                    Heroes[i].Bind(e, i, Config, OnHeroClicked);
            }

            RebuildHand();
            if (ResultPanel != null)
            {
                bool ended = e.Outcome != BattleOutcome.None;
                ResultPanel.SetActive(ended);
                if (ended && ResultText != null)
                {
                    ResultText.text = (e.Outcome == BattleOutcome.Victory ? "胜利" : "失败") + " · " + e.OutcomeReason +
                                      "\n回合 " + e.Stats.Turns +
                                      "\n剩余生命 " + (e.HeroHp[0] + e.HeroHp[1] + e.HeroHp[2]) +
                                      "\n造成伤害 " + e.Stats.DamageDealt +
                                      "\n承受伤害 " + e.Stats.DamageTaken;
                }
            }
        }

        void RebuildHand()
        {
            var e = Session.Engine;
            while (_cards.Count < e.Hand.Count)
                _cards.Add(CreateCard());
            for (int i = 0; i < _cards.Count; i++)
            {
                bool on = i < e.Hand.Count;
                _cards[i].gameObject.SetActive(on);
                if (!on) continue;
                int cardIndex = e.Hand[i].CardIndex;
                _cards[i].Bind(this, i, e.Rules.Cards[cardIndex], FindCardAsset(e.Rules.Cards[cardIndex].Id), MediumFont, BoldFont, CardFrame);
            }
            LayoutHand();
        }

        CardData FindCardAsset(string id)
        {
            if (Config == null || Config.Deck == null || Config.Deck.Cards == null)
                return null;
            foreach (var card in Config.Deck.Cards)
                if (card != null && card.Id == id)
                    return card;
            return null;
        }

        CardView CreateCard()
        {
            var go = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CardView));
            go.transform.SetParent(HandRoot, false);
            var view = go.GetComponent<CardView>();
            view.Build(MediumFont, BoldFont, CardFrame);
            return view;
        }

        void LayoutHand()
        {
            int n = Session.Engine.Hand.Count;
            float width = HandRoot.rect.width;
            float cardW = 150f;
            float span = Mathf.Min(width - 20f, n * 118f);
            float start = -span * 0.5f + cardW * 0.5f;
            float step = n <= 1 ? 0 : (span - cardW) / (n - 1);
            for (int i = 0; i < n; i++)
            {
                var rt = _cards[i].transform as RectTransform;
                rt.sizeDelta = new Vector2(168f, 230f);
                rt.anchoredPosition = new Vector2(start + step * i, 8f + Mathf.Abs(i - (n - 1) * 0.5f) * -4f);
            }
        }

        public void BeginDrag(CardView card, PointerEventData ev)
        {
            _drag = card;
            _pendingHand = card.HandIndex;
            card.transform.SetParent(DragLayer, true);
            UpdateDrag(ev);
        }

        public void UpdateDrag(PointerEventData ev)
        {
            if (_drag == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(DragLayer, ev.position, ev.pressEventCamera, out var local);
            (_drag.transform as RectTransform).anchoredPosition = local + new Vector2(0, 80);
            if (PreviewText != null)
            {
                var def = Session.Engine.Rules.Cards[Session.Engine.Hand[_pendingHand].CardIndex];
                if (def.CountsAsAttack)
                {
                    var p = Session.Engine.PreviewAttack(Session.Engine.Hand[_pendingHand].CardIndex, true);
                    PreviewText.text = def.DisplayName + "  " + p.Min + "–" + p.Max;
                }
                else PreviewText.text = def.Description;
            }
        }

        public void EndDrag(PointerEventData ev)
        {
            if (_drag == null) return;
            int target = HitTarget(ev);
            var def = Session.Engine.Rules.Cards[Session.Engine.Hand[_pendingHand].CardIndex];
            if (def.Target == CardTargetKind.LowestAlly)
            {
                var lows = Session.Engine.LegalTargets(def);
                if (lows.Count == 1) target = lows[0];
            }
            if (def.Target == CardTargetKind.Enemy)
                target = HitBoss(ev) ? -1 : 99;

            string error;
            if (target != 99 && Session.TryPlay(_pendingHand, target, out error))
            {
                if (PreviewText != null) PreviewText.text = "";
            }
            else if (PreviewText != null)
                PreviewText.text = Session.Engine.ValidatePlay(_pendingHand, target == 99 ? -2 : target) ?? "取消出牌";

            _drag.transform.SetParent(HandRoot, false);
            _drag = null;
            _pendingHand = -1;
            Refresh();
        }

        void OnHeroClicked(int hero)
        {
            if (Session.Engine.Phase == BattlePhase.WaitingHealChoice)
                Session.ChooseHeal(hero);
        }

        int HitTarget(PointerEventData ev)
        {
            if (Heroes == null) return 99;
            for (int i = 0; i < Heroes.Length; i++)
            {
                if (Heroes[i] == null) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(Heroes[i].transform as RectTransform, ev.position, ev.pressEventCamera))
                    return i;
            }
            return HitBoss(ev) ? -1 : 99;
        }

        static void BindNamedButton(string name, UnityEngine.Events.UnityAction action)
        {
            var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var button in buttons)
            {
                if (button.gameObject.name != name) continue;
                button.onClick.RemoveListener(action);
                button.onClick.AddListener(action);
            }
        }

        bool HitBoss(PointerEventData ev)
        {
            var stage = FindFirstObjectByType<BattleStage>();
            if (stage == null || stage.Boss == null) return ev.position.x > Screen.width * 0.45f;
            var sp = Camera.main.WorldToScreenPoint(stage.Boss.bounds.center);
            return Vector2.Distance(sp, ev.position) < 220f;
        }
    }
}
