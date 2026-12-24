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
        public TextMeshProUGUI TurnText;
        public TextMeshProUGUI BossName;
        public TextMeshProUGUI BossHpText;
        public Image BossHpFill;
        public RectTransform BossHpFillRect;
        public TextMeshProUGUI IntentText;
        public Image IntentIcon;
        public TextMeshProUGUI EnergyText;
        public TextMeshProUGUI DrawText;
        public TextMeshProUGUI DiscardText;
        public TextMeshProUGUI HandCountText;
        public TextMeshProUGUI ComboText;
        public TextMeshProUGUI LogText;
        public TextMeshProUGUI HintText;
        public GameObject LogPanel;
        public GameObject SettingsPanel;
        public GameObject ResultPanel;
        public TextMeshProUGUI ResultText;
        public Button EndTurnButton;
        public Button SpeedButton;
        public TextMeshProUGUI SpeedLabel;
        public HeroHudSlot[] Heroes;
        public Sprite CardFrame;
        public Sprite PanelSprite;
        public CardTooltip Tooltip;
        public AimCurve Aim;
        public UiModalStack Modals;
        public Image BossTargetLine;

        readonly List<CardView> _cards = new List<CardView>();
        CardView _hover;
        CardView _aimCard;
        int _pendingHand = -1;
        bool _dragging;
        Vector2 _pressScreen;

        void Start()
        {
            if (Session == null)
                Session = FindFirstObjectByType<BattleSession>();
            if (Config == null)
                Config = GameSession.Config;
            if (Modals == null)
                Modals = FindFirstObjectByType<UiModalStack>();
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
            BindNamedButton("LogClose", CloseLog);
            BindNamedButton("SettingsButton", ToggleSettings);
            BindNamedButton("SettingsClose", CloseSettings);
            BindNamedButton("Restart", Restart);
            BindNamedButton("Menu", BackToMenu);
            if (LogPanel != null) LogPanel.SetActive(false);
            if (SettingsPanel != null) SettingsPanel.SetActive(false);
            EnsureHeroSlots();
            ClearHints();
            Refresh();
        }

        void OnDestroy()
        {
            if (Session != null)
                Session.StateChanged -= Refresh;
            ClearHints();
            if (Modals != null)
                Modals.CloseAll();
        }

        void EnsureHeroSlots()
        {
            bool missing = Heroes == null || Heroes.Length < 3;
            if (!missing)
            {
                for (int i = 0; i < Heroes.Length; i++)
                    if (Heroes[i] == null) missing = true;
            }
            if (!missing) return;
            var found = FindObjectsByType<HeroHudSlot>(FindObjectsSortMode.None);
            System.Array.Sort(found, (a, b) => string.CompareOrdinal(a.gameObject.name, b.gameObject.name));
            Heroes = found;
        }

        public void ToggleLog()
        {
            if (LogPanel == null) return;
            if (LogPanel.activeSelf) CloseLog();
            else OpenModal(LogPanel);
        }

        public void CloseLog()
        {
            CloseModal(LogPanel);
        }

        public void ToggleSettings()
        {
            if (SettingsPanel == null) return;
            if (SettingsPanel.activeSelf) CloseSettings();
            else OpenModal(SettingsPanel);
        }

        public void CloseSettings()
        {
            CloseModal(SettingsPanel);
        }

        void OpenModal(GameObject panel)
        {
            ClearHints();
            if (Modals != null) Modals.Open(panel);
            else if (panel != null) panel.SetActive(true);
        }

        void CloseModal(GameObject panel)
        {
            if (Modals != null) Modals.Close(panel);
            else if (panel != null) panel.SetActive(false);
        }

        public void Restart()
        {
            ClearHints();
            Session.Restart();
            CloseModal(ResultPanel);
        }

        public void BackToMenu()
        {
            ClearHints();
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
            if (Session == null || Session.Engine == null || Session.Engine.Rules == null)
                return;
            var e = Session.Engine;
            if (TurnText != null) TurnText.text = "回合 " + e.Turn + " / " + e.Rules.MaxTurns;
            if (BossName != null) BossName.text = e.Rules.Boss.DisplayName;
            if (BossHpText != null) BossHpText.text = e.BossHp + " / " + e.Rules.Boss.MaxHp;
            float bossRatio = e.Rules.Boss.MaxHp <= 0 ? 0 : (float)e.BossHp / e.Rules.Boss.MaxHp;
            if (BossHpFill != null)
            {
                BossHpFill.type = Image.Type.Filled;
                BossHpFill.fillMethod = Image.FillMethod.Horizontal;
                BossHpFill.fillAmount = bossRatio;
            }
            if (BossHpFillRect != null)
            {
                BossHpFillRect.anchorMin = Vector2.zero;
                BossHpFillRect.anchorMax = new Vector2(bossRatio, 1f);
                BossHpFillRect.offsetMin = Vector2.zero;
                BossHpFillRect.offsetMax = Vector2.zero;
            }
            var intent = e.CurrentIntent();
            if (IntentText != null)
            {
                string target = intent.Target >= 0 ? e.Rules.Heroes[intent.Target].DisplayName : "";
                IntentText.text = intent.Action == BossActionKind.Charge
                    ? "蓄力  下一步重击"
                    : intent.Label + (string.IsNullOrEmpty(target) ? "" : " → " + target);
            }
            if (EnergyText != null) EnergyText.text = e.Energy + " / " + e.Rules.EnergyPerTurn;
            if (DrawText != null) DrawText.text = "抽牌 " + e.Deck.Count;
            if (DiscardText != null) DiscardText.text = "弃牌 " + e.Discard.Count;
            if (HandCountText != null) HandCountText.text = "手牌 " + e.Hand.Count;
            if (ComboText != null)
            {
                int n = e.AttacksQueuedOrResolved;
                ComboText.text = n >= 2 ? "连击 " + n + "  下一张 +5" : "连击 " + n + " / 3";
            }
            if (LogText != null)
            {
                int start = Mathf.Max(0, e.Log.Count - 12);
                LogText.text = string.Join("\n", e.Log.GetRange(start, e.Log.Count - start));
            }
            if (SpeedLabel != null) SpeedLabel.text = Session.Speed > 1.5f ? "2×" : "1×";
            if (EndTurnButton != null) EndTurnButton.interactable = e.Outcome == BattleOutcome.None && e.Phase != BattlePhase.Ended;
            if (BossTargetLine != null)
                BossTargetLine.enabled = intent.Action != BossActionKind.Charge && intent.Target >= 0;

            for (int i = 0; i < 3; i++)
            {
                if (Heroes != null && i < Heroes.Length && Heroes[i] != null)
                    Heroes[i].Bind(e, i, Config, OnHeroClicked);
            }

            RebuildHand();
            if (ResultPanel != null)
            {
                bool ended = e.Outcome != BattleOutcome.None;
                if (ended) OpenModal(ResultPanel);
                else if (ResultPanel.activeSelf) CloseModal(ResultPanel);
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
            while (_cards.Count < Mathf.Max(8, e.Hand.Count))
                _cards.Add(CreateCard());
            for (int i = 0; i < _cards.Count; i++)
            {
                bool on = i < e.Hand.Count;
                _cards[i].gameObject.SetActive(on);
                if (!on) continue;
                int cardIndex = e.Hand[i].CardIndex;
                var def = e.Rules.Cards[cardIndex];
                _cards[i].Bind(this, i, def, FindCardAsset(def.Id), MediumFont, BoldFont, CardFrame, UiWhite.Sprite, def.Cost <= e.Energy);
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
            view.Build(MediumFont, BoldFont, CardFrame, UiWhite.Sprite);
            return view;
        }

        void LayoutHand()
        {
            int n = Session.Engine.Hand.Count;
            float cardW = n >= 8 ? 128f : 150f;
            float cardH = n >= 8 ? 176f : 198f;
            float width = HandRoot.rect.width;
            float span = Mathf.Min(width - 8f, n * (cardW - 18f) + 18f);
            float start = -span * 0.5f + cardW * 0.5f;
            float step = n <= 1 ? 0 : (span - cardW) / (n - 1);
            for (int i = 0; i < n; i++)
            {
                var rt = _cards[i].transform as RectTransform;
                rt.sizeDelta = new Vector2(cardW, cardH);
                float arc = Mathf.Abs(i - (n - 1) * 0.5f) * -3f;
                _cards[i].SetHome(new Vector2(start + step * i, 10f + arc));
            }
        }

        public void HoverCard(CardView card, bool enter)
        {
            if (_dragging) return;
            if (enter)
            {
                _hover = card;
                card.SetSelected(true);
                ShowTooltip(card);
                HighlightCaster(card);
            }
            else if (_hover == card)
            {
                card.ReturnHome();
                _hover = null;
                ClearHints();
            }
        }

        public void TapCard(CardView card)
        {
            if (_dragging) return;
            _hover = card;
            card.SetSelected(true);
            ShowTooltip(card);
            HighlightCaster(card);
        }

        public void BeginDrag(CardView card, PointerEventData ev)
        {
            _dragging = true;
            _aimCard = card;
            _pendingHand = card.HandIndex;
            _pressScreen = ev.position;
            if (Tooltip != null) Tooltip.Hide();
            card.SetSelected(true);
            UpdateDrag(ev);
        }

        public void UpdateDrag(PointerEventData ev)
        {
            if (_aimCard == null || Session == null || Session.Engine == null) return;
            var def = Session.Engine.Rules.Cards[Session.Engine.Hand[_pendingHand].CardIndex];
            bool affordable = def.Cost <= Session.Engine.Energy;
            int target = ResolveTarget(def, ev);
            bool legal = affordable && Session.Engine.ValidatePlay(_pendingHand, target) == null;
            Vector2 from = CardTop(_aimCard);
            Vector2 to;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(DragLayer, ev.position, ev.pressEventCamera, out to);
            if (Aim != null)
                Aim.Show(from, to, legal);
            if (!affordable)
                ShowHint("能量不足\n需要 " + def.Cost + " · 当前 " + Session.Engine.Energy);
            else if (legal && def.CountsAsAttack)
            {
                var p = Session.Engine.PreviewAttack(Session.Engine.Hand[_pendingHand].CardIndex, true);
                ShowHint(def.DisplayName + "  " + p.Min + "–" + p.Max);
            }
            else if (legal && def.Effect == CardEffectKind.Shield)
                ShowHint("护盾 +" + def.Value);
            else
                ShowHint(legal ? def.DisplayName : "无效目标");
        }

        public void EndDrag(PointerEventData ev)
        {
            if (_aimCard == null) return;
            var def = Session.Engine.Rules.Cards[Session.Engine.Hand[_pendingHand].CardIndex];
            int target = ResolveTarget(def, ev);
            string error;
            bool played = Session.TryPlay(_pendingHand, target, out error);
            _aimCard.ReturnHome();
            _aimCard = null;
            _pendingHand = -1;
            _dragging = false;
            ClearHints();
            if (!played && HintText != null && !string.IsNullOrEmpty(error) && error != "目标不合法")
            {
                // Keep no sticky center hint after release.
            }
            Refresh();
        }

        int ResolveTarget(CardDef def, PointerEventData ev)
        {
            int target = HitTarget(ev);
            if (def.Target == CardTargetKind.LowestAlly)
            {
                var lows = Session.Engine.LegalTargets(def);
                if (lows.Count == 1) return lows[0];
                return lows.Contains(target) ? target : 99;
            }
            if (def.Target == CardTargetKind.Enemy)
                return HitBoss(ev) ? -1 : 99;
            return target;
        }

        void ShowTooltip(CardView card)
        {
            if (Tooltip == null || Session == null || Session.Engine == null) return;
            var def = Session.Engine.Rules.Cards[Session.Engine.Hand[card.HandIndex].CardIndex];
            Tooltip.Show(def, card.transform as RectTransform, Session.Engine);
        }

        void HighlightCaster(CardView card)
        {
            if (Heroes == null || Session == null) return;
            var def = Session.Engine.Rules.Cards[Session.Engine.Hand[card.HandIndex].CardIndex];
            for (int i = 0; i < Heroes.Length; i++)
                if (Heroes[i] != null)
                    Heroes[i].SetCaster(!def.TeamCard && (int)def.Owner == i);
        }

        void ShowHint(string text)
        {
            if (HintText != null)
                HintText.text = text;
        }

        public void ClearHints()
        {
            if (Tooltip != null) Tooltip.Hide();
            if (Aim != null) Aim.Hide();
            if (HintText != null) HintText.text = "";
            if (Heroes != null)
            {
                for (int i = 0; i < Heroes.Length; i++)
                    if (Heroes[i] != null) Heroes[i].SetCaster(false);
            }
        }

        Vector2 CardTop(CardView card)
        {
            var rt = card.transform as RectTransform;
            Vector3[] corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, (corners[1] + corners[2]) * 0.5f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(DragLayer, screen, null, out var local);
            return local;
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
            return Vector2.Distance(sp, ev.position) < 260f;
        }
    }
}
