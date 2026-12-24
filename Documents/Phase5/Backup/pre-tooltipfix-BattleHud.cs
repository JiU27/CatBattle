using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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
        public Sprite HitIcon;
        public Sprite PowerIcon;
        public Sprite SmashIcon;
        public TextMeshProUGUI BossShieldText;
        public TextMeshProUGUI BossStatusText;
        public TextMeshProUGUI IntentNextText;
        public Image[] ComboSeals;

        readonly List<CardView> _cards = new List<CardView>();
        CardView _hover;
        CardView _aimCard;
        int _pendingHand = -1;
        bool _dragging;
        int _aimTarget = 99;
        int _lastHandCount = -1;
        int _lastDiscard;
        int _lastTurn = -1;
        bool _laidOut;
        BattleEvent _snap;
        BattleEvent _pendingHit;
        BattleEvent _pendingDeath;
        readonly List<BattleEvent> _heldEvents = new List<BattleEvent>();
        bool _deathWaitsForHit;
        int[] _visibleHand;
        int _visibleEnergy = -1;
        int _tooltipVersion;
        object _tooltipOwner;
        int _layoutW = -1;
        int _layoutH = -1;
        float _layoutCanvasW = -1f;
        float _layoutCanvasH = -1f;
        bool _portraitSelect;
        int _suppressClickFrame = -1;

        void Awake()
        {
            EnsurePhase4Chrome();
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
                canvas = FindFirstObjectByType<Canvas>();
            BattleLayout.CaptureLandscape(canvas);
        }

        void Start()
        {
            if (Session == null)
                Session = FindFirstObjectByType<BattleSession>();
            if (Config == null)
                Config = GameSession.Config;
            if (Modals == null)
                Modals = FindFirstObjectByType<UiModalStack>();
            AudioDirector.Ensure();
            LoadIntentIcons();
            EnsurePhase4Chrome();
            if (Session != null)
            {
                Session.StateChanged += Refresh;
                if (Session.Engine == null || Session.Engine.Rules == null)
                    Session.Restart();
            }
            if (EndTurnButton != null)
                EndTurnButton.onClick.AddListener(OnEndTurn);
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
            if (HintText != null)
            {
                HintText.text = "";
                HintText.gameObject.SetActive(false);
            }
            EnsureHeroSlots();
            ClearHints();
            Refresh();
            ApplyViewportLayout(true);
        }

        void Update()
        {
            var canvas = GetComponentInParent<Canvas>();
            var canvasRt = canvas != null ? canvas.transform as RectTransform : null;
            float cw = canvasRt != null ? canvasRt.rect.width : 0f;
            float ch = canvasRt != null ? canvasRt.rect.height : 0f;
            if (Screen.width != _layoutW || Screen.height != _layoutH || Mathf.Abs(cw - _layoutCanvasW) > 0.5f || Mathf.Abs(ch - _layoutCanvasH) > 0.5f)
                ApplyViewportLayout(true);
            if (BattleLayout.IsPortrait)
                PollPortraitPointer();
        }

        public void ApplyViewportLayout(bool force)
        {
            int w = Screen.width;
            int h = Screen.height;
            if (!force && w == _layoutW && h == _layoutH)
                return;
            bool rotated = _layoutW > 0 && ((_layoutW > _layoutH) != (w > h));
            bool sizeChanged = _layoutW > 0 && (_layoutW != w || _layoutH != h);
            _layoutW = w;
            _layoutH = h;
            var canvasNow = GetComponentInParent<Canvas>();
            var canvasRt = canvasNow != null ? canvasNow.transform as RectTransform : null;
            _layoutCanvasW = canvasRt != null ? canvasRt.rect.width : 0f;
            _layoutCanvasH = canvasRt != null ? canvasRt.rect.height : 0f;
            if (rotated || sizeChanged)
            {
                CancelDrag();
                ClearHints();
                _portraitSelect = false;
            }
            BattleLayout.Apply(this);
            var stage = FindFirstObjectByType<BattleStage>();
            if (stage != null)
                stage.ApplyViewport();
            if (Session != null && Session.Engine != null)
                LayoutHand();
        }

        void OnDestroy()
        {
            if (Session != null)
                Session.StateChanged -= Refresh;
            ClearHints();
            if (Modals != null)
                Modals.CloseAll();
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus)
            {
                CancelDrag();
                ClearHints();
            }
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
            else
            {
                OpenModal(LogPanel);
                AudioDirector.Ensure().Play(AudioEventId.UiConfirm);
            }
        }

        public void CloseLog()
        {
            CloseModal(LogPanel);
            AudioDirector.Ensure().Play(AudioEventId.UiClose);
        }

        public void ToggleSettings()
        {
            if (SettingsPanel == null) return;
            if (SettingsPanel.activeSelf) CloseSettings();
            else
            {
                OpenModal(SettingsPanel);
                AudioDirector.Ensure().Play(AudioEventId.UiConfirm);
            }
        }

        public void CloseSettings()
        {
            CloseModal(SettingsPanel);
            AudioDirector.Ensure().Play(AudioEventId.UiClose);
        }

        void OpenModal(GameObject panel)
        {
            ClearHints();
            if (Modals != null) Modals.Open(panel);
            else if (panel != null) panel.SetActive(true);
            if (BattleLayout.IsPortrait)
                ApplyViewportLayout(true);
        }

        void CloseModal(GameObject panel)
        {
            if (Modals != null) Modals.Close(panel);
            else if (panel != null) panel.SetActive(false);
        }

        public void ClearPresentation()
        {
            ApplyPendingHit();
            ClearSnapshot();
            ClearHints();
            CancelDrag();
        }

        public void ClearSnapshot()
        {
            _snap = null;
            _pendingHit = null;
            _pendingDeath = null;
            _deathWaitsForHit = false;
            _heldEvents.Clear();
            _visibleHand = null;
            _visibleEnergy = -1;
        }

        public void FreezeFromEngine()
        {
            if (Session == null || Session.Engine == null || Session.Engine.Rules == null)
                return;
            var e = Session.Engine;
            var intent = e.CurrentIntent();
            var hand = new int[e.Hand.Count];
            for (int i = 0; i < hand.Length; i++)
                hand[i] = e.Hand[i].CardIndex;
            _snap = new BattleEvent
            {
                Kind = "freeze",
                Turn = e.Turn,
                Energy = e.Energy,
                BossHp = e.BossHp,
                BossShield = e.BossShield,
                BossBurn = e.BossBurn,
                BossCharged = e.BossCharged,
                AttacksResolved = e.AttacksResolved,
                HeroHp = e.HeroHp != null ? (int[])e.HeroHp.Clone() : null,
                HeroShield = e.HeroShield != null ? (int[])e.HeroShield.Clone() : null,
                HeroBurn = e.HeroBurn != null ? (int[])e.HeroBurn.Clone() : null,
                Hand = hand,
                DeckCount = e.Deck.Count,
                DiscardCount = e.Discard.Count,
                IntentAction = intent.Action,
                IntentDamage = intent.Damage,
                IntentTarget = intent.Target,
                IntentLabel = intent.Label,
                IntentNext = intent.NextHint
            };
            _visibleHand = (int[])hand.Clone();
            _visibleEnergy = e.Energy;
        }

        public void PresentEvent(BattleEvent ev)
        {
            if (ev == null)
                return;
            if ((ev.Kind == "basic" || ev.Kind == "heavy") && _pendingHit == null)
            {
                _pendingHit = ev;
                return;
            }
            if (ev.Kind == "death" && BossHitFollows(ev))
            {
                _pendingDeath = ev;
                _deathWaitsForHit = true;
                return;
            }
            if (_pendingHit != null || _pendingDeath != null)
            {
                _heldEvents.Add(ev);
                return;
            }
            ApplyEvent(ev);
        }

        public void ApplyPendingHit()
        {
            if (_pendingHit == null)
            {
                ApplyPendingDeath();
                return;
            }
            var ev = _pendingHit;
            _pendingHit = null;
            _deathWaitsForHit = false;
            ApplyPendingDeath();
            ApplyEvent(ev);
            FlushHeldEvents();
        }

        public void ApplyPendingDeath()
        {
            if (_pendingDeath == null || _pendingHit != null || _deathWaitsForHit)
                return;
            var ev = _pendingDeath;
            _pendingDeath = null;
            ApplyEvent(ev);
            FlushHeldEvents();
        }

        bool BossHitFollows(BattleEvent death)
        {
            if (_pendingHit != null)
                return true;
            if (Session == null || Session.Engine == null || death == null)
                return false;
            var events = Session.Engine.Events;
            for (int i = death.Seq + 1; i < events.Count; i++)
            {
                string kind = events[i].Kind;
                if (kind == "basic" || kind == "heavy")
                    return true;
            }
            return false;
        }

        void FlushHeldEvents()
        {
            if (_pendingHit != null || _pendingDeath != null || _heldEvents.Count == 0)
                return;
            var held = _heldEvents.ToArray();
            _heldEvents.Clear();
            for (int i = 0; i < held.Length; i++)
                PresentEvent(held[i]);
        }

        void ApplyEvent(BattleEvent ev)
        {
            _snap = ev;
            if (ev.Hand != null && (ev.Kind == "submit" || ev.Kind == "draw" || ev.Kind == "death" || ev.Kind == "charge" || ev.Kind == "basic" || ev.Kind == "heavy" || ev.Kind == "burn" || _visibleHand == null))
                _visibleHand = (int[])ev.Hand.Clone();
            if (ev.Kind == "submit" || ev.Kind == "draw" || ev.Kind == "charge" || ev.Kind == "basic" || ev.Kind == "heavy" || ev.Kind == "burn" || _visibleEnergy < 0)
                _visibleEnergy = ev.Energy;
            Refresh();
        }

        public void NotifySubmitted(int visibleIndex)
        {
            EnsureVisibleHand();
            if (_visibleHand != null && visibleIndex >= 0 && visibleIndex < _visibleHand.Length)
            {
                var next = new int[_visibleHand.Length - 1];
                for (int i = 0, w = 0; i < _visibleHand.Length; i++)
                {
                    if (i == visibleIndex) continue;
                    next[w++] = _visibleHand[i];
                }
                _visibleHand = next;
            }
            if (Session != null && Session.Engine != null)
                _visibleEnergy = Session.Engine.Energy;
            Refresh();
        }

        void EnsureVisibleHand()
        {
            if (_visibleHand != null)
                return;
            if (_snap != null && _snap.Hand != null)
            {
                _visibleHand = (int[])_snap.Hand.Clone();
                return;
            }
            if (Session == null || Session.Engine == null)
                return;
            _visibleHand = new int[Session.Engine.Hand.Count];
            for (int i = 0; i < _visibleHand.Length; i++)
                _visibleHand[i] = Session.Engine.Hand[i].CardIndex;
        }

        int[] DisplayHand()
        {
            if (_visibleHand != null)
                return _visibleHand;
            if (_snap != null && _snap.Hand != null)
                return _snap.Hand;
            return null;
        }

        public void Restart()
        {
            ClearPresentation();
            AudioDirector.Ensure().ClearBattle();
            var stage = FindFirstObjectByType<BattleStage>();
            if (stage != null) stage.ClearPresentation();
            Session.Restart();
            CloseModal(ResultPanel);
            AudioDirector.Ensure().Play(AudioEventId.BattleBgm);
        }

        public void BackToMenu()
        {
            ClearHints();
            AudioDirector.Ensure().StopMusic(0.2f);
            Session.BackToMenu();
        }

        void ToggleSpeed()
        {
            Session.SetSpeed(Session.Speed < 1.5f ? 2f : 1f);
            if (SpeedLabel != null)
                SpeedLabel.text = Session.Speed > 1.5f ? "2×" : "1×";
            AudioDirector.Ensure().Play(AudioEventId.UiConfirm);
        }

        void OnEndTurn()
        {
            _portraitSelect = false;
            ClearHints();
            Session.EndTurn();
            AudioDirector.Ensure().Play(AudioEventId.TurnEnd);
        }

        public void Refresh()
        {
            if (Session == null || Session.Engine == null || Session.Engine.Rules == null)
                return;
            var e = Session.Engine;
            int bossHp = _snap != null ? _snap.BossHp : e.BossHp;
            int bossShield = _snap != null ? _snap.BossShield : e.BossShield;
            int bossBurn = _snap != null ? _snap.BossBurn : e.BossBurn;
            bool bossCharged = _snap != null ? _snap.BossCharged : e.BossCharged;
            int attacks = _snap != null ? _snap.AttacksResolved : e.AttacksResolved;
            int energy = _visibleEnergy >= 0 ? _visibleEnergy : (_snap != null && _snap.Kind != "submit" ? _snap.Energy : e.Energy);
            int turn = _snap != null ? _snap.Turn : e.Turn;
            int[] shownHand = DisplayHand();
            int handCount = shownHand != null ? shownHand.Length : e.Hand.Count;
            int deckCount = _snap != null ? _snap.DeckCount : e.Deck.Count;
            int discardCount = _snap != null ? _snap.DiscardCount : e.Discard.Count;
            if (TurnText != null) TurnText.text = "回合 " + turn + " / " + e.Rules.MaxTurns;
            if (BossName != null)
            {
                BossName.text = e.Rules.Boss.DisplayName;
                BossName.overflowMode = TextOverflowModes.Overflow;
                BossName.textWrappingMode = TextWrappingModes.NoWrap;
            }
            if (BossHpText != null) BossHpText.text = bossHp + " / " + e.Rules.Boss.MaxHp;
            float bossRatio = e.Rules.Boss.MaxHp <= 0 ? 0 : (float)bossHp / e.Rules.Boss.MaxHp;
            HpBarUtil.Apply(BossHpFill, BossHpFillRect, bossRatio);
            EnsureBossChrome();
            if (BossShieldText != null)
            {
                BossShieldText.text = bossShield.ToString();
                BossShieldText.color = bossShield > 0 ? Color.white : new Color(0.82f, 0.86f, 0.9f, 0.85f);
            }
            if (BossStatusText != null)
            {
                string status = "";
                if (bossBurn > 0) status += "燃烧 " + bossBurn;
                if (bossCharged) status += (status.Length > 0 ? "  " : "") + "已蓄力";
                BossStatusText.text = status;
            }
            var intent = e.CurrentIntent();
            var intentAction = _snap != null ? _snap.IntentAction : intent.Action;
            int intentTarget = _snap != null ? _snap.IntentTarget : intent.Target;
            string intentLabel = _snap != null && !string.IsNullOrEmpty(_snap.IntentLabel) ? _snap.IntentLabel : intent.Label;
            string intentNext = _snap != null ? _snap.IntentNext : intent.NextHint;
            if (IntentText != null)
            {
                string target = intentTarget >= 0 ? e.Rules.Heroes[intentTarget].Role : "";
                if (intentAction == BossActionKind.Charge)
                    IntentText.text = "蓄力";
                else
                    IntentText.text = intentLabel + (string.IsNullOrEmpty(target) ? "" : " → " + target);
                IntentText.textWrappingMode = TextWrappingModes.NoWrap;
                IntentText.overflowMode = TextOverflowModes.Overflow;
            }
            if (IntentNextText != null)
                IntentNextText.text = string.IsNullOrEmpty(intentNext) ? "" : intentNext;
            if (IntentIcon != null)
            {
                IntentIcon.sprite = intentAction == BossActionKind.Charge ? PowerIcon :
                    intentAction == BossActionKind.Heavy ? SmashIcon : HitIcon;
                IntentIcon.enabled = IntentIcon.sprite != null;
            }
            if (EnergyText != null) EnergyText.text = energy + " / " + e.Rules.EnergyPerTurn;
            if (DrawText != null) DrawText.text = "抽牌 " + deckCount;
            if (DiscardText != null) DiscardText.text = "弃牌 " + discardCount;
            if (HandCountText != null) HandCountText.text = "手牌 " + handCount;
            EnsureComboSeals();
            if (ComboText != null)
            {
                if (attacks >= 3) ComboText.text = "攻击 +5";
                else if (attacks >= 2) ComboText.text = "下张攻击 +5";
                else ComboText.text = "连击 " + attacks + " / 3";
                ComboText.textWrappingMode = TextWrappingModes.NoWrap;
                ComboText.overflowMode = TextOverflowModes.Overflow;
            }
            RefreshComboSeals(attacks);
            AudioDirector.Ensure().NotifyCombo(e.AttacksQueuedOrResolved);
            if (LogText != null)
            {
                int start = Mathf.Max(0, e.Log.Count - 12);
                LogText.text = string.Join("\n", e.Log.GetRange(start, e.Log.Count - start));
            }
            if (SpeedLabel != null) SpeedLabel.text = Session.Speed > 1.5f ? "2×" : "1×";
            if (EndTurnButton != null)
                EndTurnButton.interactable = e.Outcome == BattleOutcome.None && e.Phase != BattlePhase.Ended && !Session.PresentationLocked;
            if (BossTargetLine != null)
                BossTargetLine.enabled = intentAction != BossActionKind.Charge && intentTarget >= 0;

            for (int i = 0; i < 3; i++)
            {
                if (Heroes != null && i < Heroes.Length && Heroes[i] != null)
                    Heroes[i].Bind(e, i, Config, OnHeroClicked, _snap);
            }

            if (_lastHandCount >= 0 && handCount > _lastHandCount)
                AudioDirector.Ensure().Play(AudioEventId.CardDeal);
            if (_lastDiscard >= 0 && discardCount == 0 && _lastDiscard > 0 && deckCount > 0)
                AudioDirector.Ensure().Play(AudioEventId.CardShuffle);
            _lastHandCount = handCount;
            _lastDiscard = discardCount;
            _lastTurn = turn;

            RebuildHand();
            if (_dragging && _aimCard != null)
                RefreshAimPreview();
            else if (_hover != null && _hover.gameObject.activeSelf)
                ShowTooltip(_hover, false);
            else
                ClearHints();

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
                    if (e.Outcome != BattleOutcome.Victory)
                        AudioDirector.Ensure().Play(AudioEventId.Defeat);
                }
            }
        }

        void RebuildHand()
        {
            var e = Session.Engine;
            int[] hand = DisplayHand();
            int count = hand != null ? hand.Length : e.Hand.Count;
            int energy = _visibleEnergy >= 0 ? _visibleEnergy : (_snap != null ? _snap.Energy : e.Energy);
            while (_cards.Count < Mathf.Max(8, count))
                _cards.Add(CreateCard());
            for (int i = 0; i < _cards.Count; i++)
            {
                bool on = i < count;
                if (!on && _hover == _cards[i])
                {
                    _hover = null;
                    ClearHints();
                }
                _cards[i].gameObject.SetActive(on);
                if (!on) continue;
                int cardIndex = hand != null ? hand[i] : e.Hand[i].CardIndex;
                var def = e.Rules.Cards[cardIndex];
                var preview = hand != null
                    ? CardPreview.BuildCard(e, def, 99, false, energy)
                    : CardPreview.Build(e, i, 99, false, energy);
                _cards[i].Bind(this, i, def, FindCardAsset(def.Id), MediumFont, BoldFont, CardFrame, UiWhite.Sprite, def.Cost <= energy, preview);
                _cards[i].CardIndex = cardIndex;
            }
            LayoutHand();
            if (_portraitSelect && _hover != null && _hover.gameObject.activeSelf)
                _hover.SetSelected(true);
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
            int[] shown = DisplayHand();
            int n = shown != null ? shown.Length : Session.Engine.Hand.Count;
            if (BattleLayout.IsPortrait)
            {
                BattleLayout.LayoutHandPortrait(_cards, n, HandRoot);
                return;
            }
            float width = HandRoot.rect.width;
            float cardW = n >= 8 ? 158f : n >= 6 ? 168f : 180f;
            float cardH = cardW * 1.4f;
            float overlap = n >= 8 ? 22f : n >= 6 ? 14f : 8f;
            float span = n <= 1 ? cardW : n * cardW - (n - 1) * overlap;
            if (span > width - 8f)
            {
                overlap = n <= 1 ? 0f : (n * cardW - (width - 8f)) / (n - 1);
                span = width - 8f;
            }
            float start = -span * 0.5f + cardW * 0.5f;
            float step = n <= 1 ? 0 : (span - cardW) / (n - 1);
            for (int i = 0; i < n; i++)
            {
                var rt = _cards[i].transform as RectTransform;
                rt.sizeDelta = new Vector2(cardW, cardH);
                float arc = Mathf.Abs(i - (n - 1) * 0.5f) * -3f;
                _cards[i].SetHome(new Vector2(start + step * i, 12f + arc));
                _cards[i].Relayout();
            }
        }

        public void HoverCard(CardView card, bool enter)
        {
            if (_dragging) return;
            if (enter)
            {
                if (_hover != null && _hover != card)
                    _hover.ReturnHome();
                _hover = card;
                card.SetSelected(true);
                ShowTooltip(card, false);
                HighlightForCard(card, 99, false);
                AudioDirector.Ensure().Play(AudioEventId.UiHover);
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
            if (Time.frameCount == _suppressClickFrame) return;
            if (BattleLayout.IsPortrait)
            {
                TapCardPortrait(card);
                return;
            }
            _hover = card;
            card.SetSelected(true);
            ShowTooltip(card, false);
            HighlightForCard(card, 99, false);
            AudioDirector.Ensure().Play(AudioEventId.CardSelect);
        }

        void TapCardPortrait(CardView card)
        {
            if (card == null) return;
            if (_portraitSelect && _hover == card)
            {
                TryConfirmSelected(99);
                return;
            }
            SelectPortrait(card);
        }

        void SelectPortrait(CardView card)
        {
            if (_hover != null && _hover != card)
                _hover.ReturnHome();
            _hover = card;
            _portraitSelect = true;
            card.SetSelected(true);
            ShowTooltip(card, false);
            HighlightForCard(card, 99, false);
            ShowPortraitHint(card);
            AudioDirector.Ensure().Play(AudioEventId.CardSelect);
        }

        void ShowPortraitHint(CardView card)
        {
            if (HintText == null || Session == null || Session.Engine == null || card == null)
                return;
            var def = DefOf(card);
            if (def == null) return;
            HintText.gameObject.SetActive(true);
            if (def.Cost > Session.Engine.Energy)
                HintText.text = "能量不足";
            else if (def.Target == CardTargetKind.Enemy)
                HintText.text = "再点鼠王出牌";
            else if (def.Target == CardTargetKind.Ally)
                HintText.text = "再点友方目标";
            else
            {
                var lows = Session.Engine.LegalTargets(def);
                HintText.text = lows.Count > 1 ? "选择治疗目标" : "再点此牌确认";
            }
        }

        CardDef DefOf(CardView card)
        {
            if (card == null || Session == null || Session.Engine == null)
                return null;
            int[] shown = DisplayHand();
            if (shown != null && card.HandIndex >= 0 && card.HandIndex < shown.Length)
                return Session.Engine.Rules.Cards[shown[card.HandIndex]];
            if (card.CardIndex >= 0 && card.CardIndex < Session.Engine.Rules.Cards.Length)
                return Session.Engine.Rules.Cards[card.CardIndex];
            return null;
        }

        void TryConfirmSelected(int forcedTarget)
        {
            if (_hover == null || Session == null || Session.Engine == null)
                return;
            var def = DefOf(_hover);
            if (def == null) return;
            int target = forcedTarget;
            if (def.Target == CardTargetKind.Enemy)
            {
                if (forcedTarget != -1)
                {
                    ShowPortraitHint(_hover);
                    return;
                }
                target = -1;
            }
            else if (def.Target == CardTargetKind.Ally)
            {
                if (forcedTarget < 0 || forcedTarget > 2)
                {
                    ShowPortraitHint(_hover);
                    return;
                }
                target = forcedTarget;
            }
            else if (def.Target == CardTargetKind.LowestAlly)
            {
                var lows = Session.Engine.LegalTargets(def);
                if (lows.Count == 1)
                    target = lows[0];
                else if (lows.Contains(forcedTarget))
                    target = forcedTarget;
                else
                {
                    ShowPortraitHint(_hover);
                    return;
                }
            }
            string error;
            int handIndex = ResolveEngineHandIndex(_hover.HandIndex, _hover);
            if (Session.TryPlay(handIndex, target, out error))
            {
                NotifySubmitted(_hover.HandIndex);
                AudioDirector.Ensure().Play(AudioEventId.CardSubmit);
                _portraitSelect = false;
                ClearHints();
            }
            else
            {
                if (HintText != null)
                {
                    HintText.gameObject.SetActive(true);
                    HintText.text = string.IsNullOrEmpty(error) ? "无法出牌" : error;
                }
                AudioDirector.Ensure().Play(AudioEventId.UiDeny);
            }
        }

        void PollPortraitPointer()
        {
            Vector2 pos;
            if (!PointerReleased(out pos) || _dragging)
                return;
            if (EventSystem.current != null)
            {
                var pointer = new PointerEventData(EventSystem.current) { position = pos };
                var hits = new System.Collections.Generic.List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, hits);
                for (int i = 0; i < hits.Count; i++)
                {
                    var go = hits[i].gameObject;
                    if (go == null) continue;
                    if (go.GetComponent<CardView>() != null || go.GetComponentInParent<CardView>() != null)
                        return;
                    if (go.GetComponent<HeroHudSlot>() != null || go.GetComponentInParent<HeroHudSlot>() != null)
                        return;
                    if (go.GetComponent<Button>() != null || go.GetComponentInParent<Button>() != null)
                        return;
                }
            }
            if (_portraitSelect && _hover != null)
            {
                var stage = FindFirstObjectByType<BattleStage>();
                if (stage != null && stage.HitBoss(pos))
                {
                    TryConfirmSelected(-1);
                    return;
                }
            }
            if (_portraitSelect)
            {
                _portraitSelect = false;
                ClearHints();
            }
        }

        static bool PointerReleased(out Vector2 pos)
        {
            pos = Vector2.zero;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasReleasedThisFrame)
            {
                pos = mouse.position.ReadValue();
                return true;
            }
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasReleasedThisFrame)
            {
                pos = touch.primaryTouch.position.ReadValue();
                return true;
            }
            return false;
        }

        public void BeginDrag(CardView card, PointerEventData ev)
        {
            if (Session != null && Session.PresentationLocked) return;
            _dragging = true;
            _portraitSelect = false;
            _aimCard = card;
            _pendingHand = card.HandIndex;
            ClearHints();
            card.SetSelected(true);
            AudioDirector.Ensure().Play(AudioEventId.CardSelect);
            UpdateDrag(ev);
        }

        public void UpdateDrag(PointerEventData ev)
        {
            if (_aimCard == null || Session == null || Session.Engine == null) return;
            var def = CurrentDragDef();
            if (def == null) return;
            _aimTarget = ResolveAim(def, ev);
            RefreshAimPreview();
            bool affordable = def.Cost <= Session.Engine.Energy;
            bool legal = affordable && IsDropLegal(def, ev, _aimTarget);
            if (NeedsManualAim(def))
            {
                Vector2 from = CardTop(_aimCard);
                Vector2 to;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(DragLayer, ev.position, ev.pressEventCamera, out to);
                if (Aim != null)
                    Aim.Show(from, to, legal);
            }
            else if (Aim != null)
                Aim.Hide();
        }

        public void EndDrag(PointerEventData ev)
        {
            if (_aimCard == null) return;
            var def = CurrentDragDef();
            int target = def != null ? ResolveSubmitTarget(def, ev) : 99;
            bool submitted = false;
            if (def != null && IsDropLegal(def, ev, target))
            {
                string error;
                submitted = Session.TryPlay(ResolveEngineHandIndex(_pendingHand, _aimCard), target, out error);
                if (submitted)
                {
                    NotifySubmitted(_pendingHand);
                    AudioDirector.Ensure().Play(AudioEventId.CardSubmit);
                }
                else
                    AudioDirector.Ensure().Play(AudioEventId.UiDeny);
            }
            else if (def != null && Vector2.Distance(ev.position, ev.pressPosition) > 12f)
                AudioDirector.Ensure().Play(AudioEventId.UiDeny);

            if (_aimCard != null)
                _aimCard.ReturnHome();
            _aimCard = null;
            _pendingHand = -1;
            _dragging = false;
            _aimTarget = 99;
            _suppressClickFrame = Time.frameCount;
            ClearHints();
            Refresh();
        }

        public void CancelDrag()
        {
            if (!_dragging) return;
            if (_aimCard != null)
                _aimCard.ReturnHome();
            _aimCard = null;
            _pendingHand = -1;
            _dragging = false;
            ClearHints();
        }

        void RefreshAimPreview()
        {
            var def = CurrentDragDef();
            if (def == null || _aimCard == null) return;
            bool aiming = NeedsManualAim(def) ? _aimTarget != 99 : true;
            int energy = _visibleEnergy >= 0 ? _visibleEnergy : Session.Engine.Energy;
            var preview = CardPreview.BuildCard(Session.Engine, def, _aimTarget, aiming, energy);
            _aimCard.SetPreview(preview);
            ShowOwnedTooltip(preview, _aimCard, true);
            HighlightForCard(_aimCard, _aimTarget, true);
        }

        CardDef CurrentDragDef()
        {
            if (Session == null || Session.Engine == null)
                return null;
            int[] hand = DisplayHand();
            if (hand != null)
            {
                if (_pendingHand < 0 || _pendingHand >= hand.Length)
                    return null;
                return Session.Engine.Rules.Cards[hand[_pendingHand]];
            }
            if (_pendingHand < 0 || _pendingHand >= Session.Engine.Hand.Count)
                return null;
            return Session.Engine.Rules.Cards[Session.Engine.Hand[_pendingHand].CardIndex];
        }

        int ResolveEngineHandIndex(int visibleIndex, CardView card)
        {
            if (Session == null || Session.Engine == null)
                return visibleIndex;
            int want = card != null ? card.CardIndex : -1;
            if (want >= 0)
            {
                for (int i = 0; i < Session.Engine.Hand.Count; i++)
                    if (Session.Engine.Hand[i].CardIndex == want)
                        return i;
            }
            return visibleIndex;
        }

        int ResolveAim(CardDef def, PointerEventData ev)
        {
            if (def.Target == CardTargetKind.LowestAlly)
            {
                var lows = Session.Engine.LegalTargets(def);
                if (lows.Count == 1) return lows[0];
                int hit = HitHero(ev);
                return lows.Contains(hit) ? hit : 99;
            }
            if (def.Target == CardTargetKind.Enemy)
                return HitBoss(ev) ? -1 : 99;
            return HitHero(ev);
        }

        int ResolveSubmitTarget(CardDef def, PointerEventData ev)
        {
            if (def.Target == CardTargetKind.LowestAlly)
            {
                var lows = Session.Engine.LegalTargets(def);
                if (lows.Count == 1) return lows[0];
                int hit = HitHero(ev);
                return lows.Contains(hit) ? hit : 99;
            }
            if (def.Target == CardTargetKind.Enemy)
                return HitBoss(ev) ? -1 : 99;
            return HitHero(ev);
        }

        bool IsDropLegal(CardDef def, PointerEventData ev, int target)
        {
            if (def.Cost > Session.Engine.Energy)
                return false;
            if (ReleasedOnHand(ev))
                return false;
            if (def.Target == CardTargetKind.LowestAlly)
            {
                var lows = Session.Engine.LegalTargets(def);
                if (lows.Count == 1)
                    return ReleasedOnBattlefield(ev) || HitHero(ev) == lows[0];
                return lows.Contains(target);
            }
            return Session.Engine.ValidatePlay(_pendingHand, target) == null;
        }

        static bool NeedsManualAim(CardDef def)
        {
            return def.Target == CardTargetKind.Enemy || def.Target == CardTargetKind.Ally;
        }

        bool ReleasedOnHand(PointerEventData ev)
        {
            return HandRoot != null && RectTransformUtility.RectangleContainsScreenPoint(HandRoot, ev.position, ev.pressEventCamera);
        }

        bool ReleasedOnBattlefield(PointerEventData ev)
        {
            if (ReleasedOnHand(ev))
                return false;
            if (ev.position.y < Screen.height * 0.24f)
                return false;
            return HitHero(ev) < 0 || HitHero(ev) > 2;
        }

        void ShowTooltip(CardView card, bool compact)
        {
            if (Tooltip == null || Session == null || Session.Engine == null || card == null) return;
            CardDef def = null;
            int[] shown = DisplayHand();
            if (shown != null && card.HandIndex >= 0 && card.HandIndex < shown.Length)
                def = Session.Engine.Rules.Cards[shown[card.HandIndex]];
            else if (card.CardIndex >= 0 && card.CardIndex < Session.Engine.Rules.Cards.Length)
                def = Session.Engine.Rules.Cards[card.CardIndex];
            else if (card.HandIndex >= 0 && card.HandIndex < Session.Engine.Hand.Count)
                def = Session.Engine.Rules.Cards[Session.Engine.Hand[card.HandIndex].CardIndex];
            if (def == null) return;
            int energy = _visibleEnergy >= 0 ? _visibleEnergy : Session.Engine.Energy;
            var preview = CardPreview.BuildCard(Session.Engine, def, 99, false, energy);
            ShowOwnedTooltip(preview, card, compact);
        }

        void ShowOwnedTooltip(CardPreviewModel preview, object owner, bool compact)
        {
            if (Tooltip == null) return;
            _tooltipOwner = owner;
            _tooltipVersion = Tooltip.Show(preview, owner, compact);
        }

        void HighlightForCard(CardView card, int aimTarget, bool dragging)
        {
            if (Heroes == null || Session == null) return;
            int[] shown = DisplayHand();
            CardDef def = null;
            if (shown != null && card.HandIndex >= 0 && card.HandIndex < shown.Length)
                def = Session.Engine.Rules.Cards[shown[card.HandIndex]];
            else if (card.HandIndex >= 0 && card.HandIndex < Session.Engine.Hand.Count)
                def = Session.Engine.Rules.Cards[Session.Engine.Hand[card.HandIndex].CardIndex];
            if (def == null) return;
            var lows = def.Target == CardTargetKind.LowestAlly ? Session.Engine.LegalTargets(def) : null;
            int healTarget = 99;
            if (lows != null && lows.Count == 1) healTarget = lows[0];
            else if (lows != null && lows.Contains(aimTarget)) healTarget = aimTarget;
            int caster = def.TeamCard ? -1 : (int)def.Owner;
            for (int i = 0; i < Heroes.Length; i++)
            {
                if (Heroes[i] == null) continue;
                bool isCaster = caster == i;
                bool isHeal = dragging && healTarget == i;
                Heroes[i].SetCaster(isCaster);
                Heroes[i].SetCandidate(lows != null && lows.Count > 1 && lows.Contains(i));
                float previewRatio = 0f;
                if (isHeal && Session.Engine.IsAlive(i))
                {
                    int amount = def.Value;
                    if (Session.Engine.IsAlive((int)HeroId.Priest))
                        amount += Session.Engine.Rules.Heroes[2].PassiveValue;
                    int next = Mathf.Min(Session.Engine.Rules.Heroes[i].MaxHp, Session.Engine.HeroHp[i] + amount);
                    previewRatio = (float)next / Session.Engine.Rules.Heroes[i].MaxHp;
                }
                Heroes[i].SetHealPreview(isHeal, previewRatio);
            }
        }

        public void ClearHints()
        {
            if (_hover != null)
            {
                _hover.ReturnHome();
                _hover = null;
            }
            _tooltipOwner = null;
            if (Tooltip != null) Tooltip.Hide();
            if (Aim != null) Aim.Hide();
            _portraitSelect = false;
            if (HintText != null)
            {
                HintText.text = "";
                HintText.gameObject.SetActive(false);
            }
            if (Heroes != null)
            {
                for (int i = 0; i < Heroes.Length; i++)
                {
                    if (Heroes[i] == null) continue;
                    Heroes[i].SetCaster(false);
                    Heroes[i].SetCandidate(false);
                    Heroes[i].SetHealPreview(false, 0f);
                }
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
            {
                Session.ChooseHeal(hero);
                return;
            }
            if (BattleLayout.IsPortrait && _portraitSelect && _hover != null)
                TryConfirmSelected(hero);
        }

        int HitHero(PointerEventData ev)
        {
            if (Heroes == null) return 99;
            for (int i = 0; i < Heroes.Length; i++)
            {
                if (Heroes[i] == null) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(Heroes[i].transform as RectTransform, ev.position, ev.pressEventCamera))
                    return i;
            }
            return 99;
        }

        int HitTarget(PointerEventData ev)
        {
            int hero = HitHero(ev);
            if (hero != 99) return hero;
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
            if (stage != null)
                return stage.HitBoss(ev.position);
            return ev.position.x > Screen.width * 0.45f;
        }

        void LoadIntentIcons()
        {
            if (HitIcon == null) HitIcon = LoadSprite("Assets/Art/CatHeroes/Icons/Hit.png");
            if (PowerIcon == null) PowerIcon = LoadSprite("Assets/Art/CatHeroes/Icons/Power.png");
            if (SmashIcon == null) SmashIcon = LoadSprite("Assets/Art/CatHeroes/Icons/Smash.png");
        }

        static Sprite LoadSprite(string path)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
#else
            return null;
#endif
        }

        public string VisibleHeroHp(int index)
        {
            if (Heroes == null || index < 0 || index >= Heroes.Length || Heroes[index] == null || Heroes[index].HpText == null)
                return "";
            return Heroes[index].HpText.text;
        }

        public string VisibleIntent()
        {
            return IntentText != null ? IntentText.text : "";
        }

        public bool VisibleHeroDead(int index)
        {
            return Heroes != null && index >= 0 && index < Heroes.Length && Heroes[index] != null && Heroes[index].DeathIcon != null && Heroes[index].DeathIcon.enabled;
        }

        public void EnsurePhase4Chrome()
        {
            EnsureBossChrome();
            EnsureComboSeals();
            HideOrphanSeal();
        }

        public void ApplyPhase4Layout()
        {
            _laidOut = true;
            SetRect(FindRt("TopBar"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(920f, 52f));
            SetRect(FindRt("IntentCapsule"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(292f, -90f), new Vector2(320f, 36f));
            SetRect(FindRt("BottomBar"), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 270f));
            if (HandRoot != null)
            {
                HandRoot.anchorMin = new Vector2(0.12f, 0f);
                HandRoot.anchorMax = new Vector2(0.88f, 0f);
                HandRoot.pivot = new Vector2(0.5f, 0f);
                HandRoot.anchoredPosition = new Vector2(0f, 18f);
                HandRoot.sizeDelta = new Vector2(0f, 248f);
            }
            PlaceHero(0, 268f);
            PlaceHero(1, 96f);
            PlaceHero(2, -76f);
            PlaceNamed("EnergyIcon", new Vector2(0f, 0f), new Vector2(52f, 198f), new Vector2(36f, 36f));
            PlaceNamed("EnergyText", new Vector2(0f, 0f), new Vector2(124f, 198f), new Vector2(120f, 44f));
            PlaceNamed("DrawText", new Vector2(0f, 0f), new Vector2(96f, 150f), new Vector2(150f, 32f));
            PlaceNamed("HandCountText", new Vector2(0f, 0f), new Vector2(96f, 114f), new Vector2(150f, 32f));
            PlaceNamed("EndTurn", new Vector2(1f, 0f), new Vector2(-86f, 198f), new Vector2(140f, 48f));
            PlaceNamed("ComboText", new Vector2(1f, 0f), new Vector2(-86f, 86f), new Vector2(168f, 28f));
            PlaceNamed("DiscardText", new Vector2(1f, 0f), new Vector2(-86f, 42f), new Vector2(150f, 28f));
            PlaceNamed("SpeedButton", new Vector2(1f, 1f), new Vector2(-168f, -34f), new Vector2(64f, 40f));
            PlaceNamed("LogButton", new Vector2(1f, 1f), new Vector2(-104f, -34f), new Vector2(48f, 40f));
            PlaceNamed("SettingsButton", new Vector2(1f, 1f), new Vector2(-48f, -34f), new Vector2(48f, 40f));
            var bossBg = FindRt("BossHpBg");
            if (bossBg != null)
            {
                bossBg.anchorMin = new Vector2(0.5f, 0.5f);
                bossBg.anchorMax = new Vector2(0.5f, 0.5f);
                bossBg.sizeDelta = new Vector2(360f, 30f);
                bossBg.anchoredPosition = new Vector2(70f, 0f);
            }
            if (BossHpText != null)
            {
                var rt = BossHpText.rectTransform;
                rt.SetParent(bossBg != null ? bossBg : rt.parent, false);
                Stretch(rt);
                BossHpText.alignment = TextAlignmentOptions.Center;
                BossHpText.textWrappingMode = TextWrappingModes.NoWrap;
                BossHpText.overflowMode = TextOverflowModes.Overflow;
            }
            EnsureBossChrome();
            EnsureComboSeals();
            HideOrphanSeal();
            LayoutComboSeals();
        }

        void PlaceHero(int index, float y)
        {
            var rt = FindRt("Hero" + index);
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(18f, y);
            rt.sizeDelta = new Vector2(300f, 140f);
            EnsureCirclePortrait(rt);
        }

        static void EnsureCirclePortrait(RectTransform slot)
        {
            var portrait = slot.Find("Portrait") as RectTransform;
            if (portrait == null) return;
            var maskRt = slot.Find("PortraitMask") as RectTransform;
            if (maskRt == null)
            {
                var maskGo = new GameObject("PortraitMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
                maskGo.transform.SetParent(slot, false);
                maskRt = maskGo.GetComponent<RectTransform>();
                var maskImg = maskGo.GetComponent<Image>();
                maskImg.sprite = UiCircle.Sprite;
                maskImg.color = Color.white;
                maskImg.raycastTarget = false;
                maskGo.GetComponent<Mask>().showMaskGraphic = false;
                portrait.SetParent(maskRt, false);
            }
            maskRt.anchorMin = new Vector2(0f, 0.5f);
            maskRt.anchorMax = new Vector2(0f, 0.5f);
            maskRt.pivot = new Vector2(0.5f, 0.5f);
            maskRt.anchoredPosition = new Vector2(78f, 6f);
            maskRt.sizeDelta = new Vector2(112f, 112f);
            var maskImage = maskRt.GetComponent<Image>();
            if (maskImage != null)
            {
                maskImage.sprite = UiCircle.Sprite;
                maskImage.color = Color.white;
                maskImage.raycastTarget = false;
            }
            var mask = maskRt.GetComponent<Mask>();
            if (mask != null)
                mask.showMaskGraphic = false;
            var oldRing = slot.Find("Ring");
            if (oldRing != null)
                oldRing.gameObject.SetActive(false);
            var ring = slot.Find("SelectRing") as RectTransform;
            if (ring != null)
            {
                ring.anchorMin = new Vector2(0f, 0.5f);
                ring.anchorMax = new Vector2(0f, 0.5f);
                ring.pivot = new Vector2(0.5f, 0.5f);
                ring.anchoredPosition = new Vector2(78f, 6f);
                ring.sizeDelta = new Vector2(124f, 124f);
                var ringImg = ring.GetComponent<Image>();
                if (ringImg != null)
                {
                    ringImg.sprite = UiCircle.Sprite;
                    ringImg.raycastTarget = false;
                }
            }
            var highlight = slot.Find("Highlight");
            if (highlight != null)
                highlight.gameObject.SetActive(false);
            portrait.anchorMin = Vector2.zero;
            portrait.anchorMax = Vector2.one;
            portrait.offsetMin = Vector2.zero;
            portrait.offsetMax = Vector2.zero;
            var img = portrait.GetComponent<Image>();
            if (img != null) img.preserveAspect = true;
            LayoutHeroChrome(slot);
        }

        static void LayoutHeroChrome(RectTransform slot)
        {
            var name = slot.Find("Name") as RectTransform;
            if (name != null)
            {
                name.anchorMin = new Vector2(0f, 0.5f);
                name.anchorMax = new Vector2(0f, 0.5f);
                name.pivot = new Vector2(0f, 0.5f);
                name.anchoredPosition = new Vector2(142f, 28f);
                name.sizeDelta = new Vector2(112f, 32f);
                var nameTmp = name.GetComponent<TMPro.TextMeshProUGUI>();
                if (nameTmp != null)
                {
                    nameTmp.alignment = TMPro.TextAlignmentOptions.Left;
                    nameTmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                    nameTmp.overflowMode = TMPro.TextOverflowModes.Overflow;
                    nameTmp.enableAutoSizing = false;
                    nameTmp.fontSize = 20;
                }
            }
            var hpBg = slot.Find("HpBg") as RectTransform;
            if (hpBg != null)
            {
                hpBg.anchorMin = new Vector2(0f, 0.5f);
                hpBg.anchorMax = new Vector2(0f, 0.5f);
                hpBg.pivot = new Vector2(0f, 0.5f);
                hpBg.anchoredPosition = new Vector2(142f, -16f);
                hpBg.sizeDelta = new Vector2(150f, 28f);
            }
            var hp = slot.Find("Hp") as RectTransform;
            if (hp != null && hpBg != null)
            {
                hp.SetParent(hpBg, false);
                hp.anchorMin = Vector2.zero;
                hp.anchorMax = Vector2.one;
                hp.offsetMin = Vector2.zero;
                hp.offsetMax = Vector2.zero;
                hp.pivot = new Vector2(0.5f, 0.5f);
                var tmp = hp.GetComponent<TMPro.TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.alignment = TMPro.TextAlignmentOptions.Center;
                    tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                    tmp.overflowMode = TMPro.TextOverflowModes.Overflow;
                    tmp.raycastTarget = false;
                }
            }
            PlaceChild(slot, "ShieldIcon", new Vector2(0f, 0.5f), new Vector2(258f, 28f), new Vector2(20f, 20f));
            PlaceChild(slot, "ShieldText", new Vector2(0f, 0.5f), new Vector2(280f, 28f), new Vector2(28f, 26f));
            PlaceChild(slot, "PassiveIcon", new Vector2(0f, 0.5f), new Vector2(142f, -46f), new Vector2(22f, 22f));
            PlaceChild(slot, "DeathIcon", new Vector2(0f, 0.5f), new Vector2(78f, 6f), new Vector2(28f, 28f));
            PlaceChild(slot, "TargetMark", new Vector2(0f, 0.5f), new Vector2(118f, 48f), new Vector2(26f, 26f));
        }

        static void PlaceChild(RectTransform slot, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = slot.Find(name) as RectTransform;
            if (rt == null) return;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void PlaceNamed(string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = FindRt(name);
            if (rt == null) return;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void SetRect(RectTransform rt, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
        {
            if (rt == null) return;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = new Vector2(0.5f, min.y == 1f ? 1f : min.y == 0f && max.y == 0f ? 0f : 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static RectTransform FindRt(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.transform as RectTransform : null;
        }

        void EnsureBossChrome()
        {
            var top = FindRt("TopBar");
            if (top == null) return;
            if (BossShieldText == null)
                BossShieldText = EnsureLabel(top, "BossShieldText", new Vector2(1f, 0.5f), new Vector2(-48f, 0f), new Vector2(72f, 34f), 22);
            else
                BossShieldText.overflowMode = TextOverflowModes.Overflow;
            if (BossStatusText == null)
                BossStatusText = EnsureLabel(top, "BossStatusText", new Vector2(0.5f, 0f), new Vector2(70f, -22f), new Vector2(280f, 22f), 16);
            var intent = FindRt("IntentCapsule");
            if (intent != null && IntentNextText == null)
                IntentNextText = EnsureLabel(intent, "IntentNextText", new Vector2(0.5f, 0f), new Vector2(0f, -22f), new Vector2(260f, 24f), 15);
        }

        void EnsureComboSeals()
        {
            if (ComboSeals != null && ComboSeals.Length == 3 && ComboSeals[0] != null)
                return;
            ComboSeals = new Image[3];
            var parent = FindRt("BottomBar");
            if (parent == null) parent = transform as RectTransform;
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("ComboSeal" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(parent, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(22f, 22f);
                rt.anchoredPosition = new Vector2(-118f + i * 26f, 132f);
                rt.localEulerAngles = new Vector3(0f, 0f, 45f);
                var img = go.GetComponent<Image>();
                img.sprite = UiWhite.Sprite;
                img.raycastTarget = false;
                ComboSeals[i] = img;
            }
        }

        void LayoutComboSeals()
        {
            if (ComboSeals == null) return;
            for (int i = 0; i < ComboSeals.Length; i++)
            {
                if (ComboSeals[i] == null) continue;
                var rt = ComboSeals[i].rectTransform;
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(20f, 20f);
                rt.anchoredPosition = new Vector2(-118f + i * 26f, 132f);
                rt.localEulerAngles = new Vector3(0f, 0f, 45f);
            }
        }

        void RefreshComboSeals(int attacks)
        {
            if (ComboSeals == null) return;
            for (int i = 0; i < ComboSeals.Length; i++)
            {
                if (ComboSeals[i] == null) continue;
                if (attacks >= 3 || i < attacks)
                    ComboSeals[i].color = new Color(0.98f, 0.78f, 0.22f, 1f);
                else if (attacks == 2 && i == 2)
                    ComboSeals[i].color = new Color(0.98f, 0.78f, 0.22f, 0.62f);
                else
                    ComboSeals[i].color = new Color(0.72f, 0.62f, 0.34f, 0.95f);
                var outline = ComboSeals[i].GetComponent<Outline>();
                if (outline == null)
                    outline = ComboSeals[i].gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.98f, 0.86f, 0.42f, attacks > i || attacks >= 3 ? 0.95f : 0.7f);
                outline.effectDistance = new Vector2(1.4f, -1.4f);
            }
        }

        void HideOrphanSeal()
        {
            var seal = GameObject.Find("Seal");
            if (seal != null)
                seal.SetActive(false);
        }

        TextMeshProUGUI EnsureLabel(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize)
        {
            var existing = parent.Find(name);
            TextMeshProUGUI tmp;
            if (existing != null)
                tmp = existing.GetComponent<TextMeshProUGUI>();
            else
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                go.transform.SetParent(parent, false);
                tmp = go.GetComponent<TextMeshProUGUI>();
            }
            var rt = tmp.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            tmp.font = MediumFont != null ? MediumFont : BoldFont;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
