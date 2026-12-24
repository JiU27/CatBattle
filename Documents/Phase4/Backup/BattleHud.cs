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
        public Sprite HitIcon;
        public Sprite PowerIcon;
        public Sprite SmashIcon;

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
            ApplyPhase3Layout();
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
                CancelDrag();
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
        }

        void CloseModal(GameObject panel)
        {
            if (Modals != null) Modals.Close(panel);
            else if (panel != null) panel.SetActive(false);
        }

        public void Restart()
        {
            ClearHints();
            CancelDrag();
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
            Session.EndTurn();
            AudioDirector.Ensure().Play(AudioEventId.TurnEnd);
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
            HpBarUtil.Apply(BossHpFill, BossHpFillRect, bossRatio);
            var intent = e.CurrentIntent();
            if (IntentText != null)
            {
                string target = intent.Target >= 0 ? e.Rules.Heroes[intent.Target].DisplayName : "";
                if (intent.Action == BossActionKind.Charge)
                    IntentText.text = "蓄力\n下一步重击";
                else
                    IntentText.text = intent.Label + (string.IsNullOrEmpty(target) ? "" : " → " + target) + "\n" + intent.NextHint;
            }
            if (IntentIcon != null)
            {
                IntentIcon.sprite = intent.Action == BossActionKind.Charge ? PowerIcon :
                    intent.Action == BossActionKind.Heavy ? SmashIcon : HitIcon;
                IntentIcon.enabled = IntentIcon.sprite != null;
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
            AudioDirector.Ensure().NotifyCombo(e.AttacksQueuedOrResolved);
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

            if (_lastHandCount >= 0 && e.Hand.Count > _lastHandCount)
                AudioDirector.Ensure().Play(AudioEventId.CardDeal);
            if (_lastDiscard >= 0 && e.Discard.Count == 0 && _lastDiscard > 0 && e.Deck.Count > 0)
                AudioDirector.Ensure().Play(AudioEventId.CardShuffle);
            _lastHandCount = e.Hand.Count;
            _lastDiscard = e.Discard.Count;
            _lastTurn = e.Turn;

            RebuildHand();
            if (_dragging && _aimCard != null)
                RefreshAimPreview();
            else if (_hover != null)
                ShowTooltip(_hover, false);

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
            while (_cards.Count < Mathf.Max(8, e.Hand.Count))
                _cards.Add(CreateCard());
            for (int i = 0; i < _cards.Count; i++)
            {
                bool on = i < e.Hand.Count;
                _cards[i].gameObject.SetActive(on);
                if (!on) continue;
                int cardIndex = e.Hand[i].CardIndex;
                var def = e.Rules.Cards[cardIndex];
                var preview = CardPreview.Build(e, i, 99, false, e.Energy);
                _cards[i].Bind(this, i, def, FindCardAsset(def.Id), MediumFont, BoldFont, CardFrame, UiWhite.Sprite, def.Cost <= e.Energy, preview);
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
            float cardW = 180f;
            float cardH = 252f;
            float width = HandRoot.rect.width;
            float overlap = n >= 8 ? 28f : n >= 6 ? 16f : 8f;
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
            _hover = card;
            card.SetSelected(true);
            ShowTooltip(card, false);
            HighlightForCard(card, 99, false);
            AudioDirector.Ensure().Play(AudioEventId.CardSelect);
        }

        public void BeginDrag(CardView card, PointerEventData ev)
        {
            _dragging = true;
            _aimCard = card;
            _pendingHand = card.HandIndex;
            if (Tooltip != null) Tooltip.Hide();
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
                submitted = Session.TryPlay(_pendingHand, target, out error);
                if (submitted)
                    AudioDirector.Ensure().Play(AudioEventId.CardSubmit);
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
            var preview = CardPreview.Build(Session.Engine, _pendingHand, _aimTarget, aiming, Session.Engine.Energy);
            _aimCard.SetPreview(preview);
            if (Tooltip != null)
                Tooltip.Show(preview, _aimCard.transform as RectTransform, true);
            HighlightForCard(_aimCard, _aimTarget, true);
        }

        CardDef CurrentDragDef()
        {
            if (Session == null || Session.Engine == null || _pendingHand < 0 || _pendingHand >= Session.Engine.Hand.Count)
                return null;
            return Session.Engine.Rules.Cards[Session.Engine.Hand[_pendingHand].CardIndex];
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
            if (Tooltip == null || Session == null || Session.Engine == null) return;
            var preview = CardPreview.Build(Session.Engine, card.HandIndex, 99, false, Session.Engine.Energy);
            Tooltip.Show(preview, card.transform as RectTransform, compact);
        }

        void HighlightForCard(CardView card, int aimTarget, bool dragging)
        {
            if (Heroes == null || Session == null) return;
            var def = Session.Engine.Rules.Cards[Session.Engine.Hand[card.HandIndex].CardIndex];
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
                    int amount = Session.Engine.Rules.Cards[Session.Engine.Hand[card.HandIndex].CardIndex].Value;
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
            if (Tooltip != null) Tooltip.Hide();
            if (Aim != null) Aim.Hide();
            if (HintText != null) HintText.text = "";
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
                Session.ChooseHeal(hero);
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

        public void ApplyPhase3Layout()
        {
            if (_laidOut)
                return;
            _laidOut = true;
            var canvas = GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.transform as RectTransform : transform as RectTransform;
            SetRect(FindRt("TopBar"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(864f, 56f));
            SetRect(FindRt("IntentCapsule"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(380f, 48f));
            SetRect(FindRt("BottomBar"), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 270f));
            if (HandRoot != null)
            {
                HandRoot.anchorMin = new Vector2(0.11f, 0f);
                HandRoot.anchorMax = new Vector2(0.89f, 0f);
                HandRoot.pivot = new Vector2(0.5f, 0f);
                HandRoot.anchoredPosition = new Vector2(0f, 16f);
                HandRoot.sizeDelta = new Vector2(0f, 250f);
            }
            PlaceHero(0, 280f);
            PlaceHero(1, 100f);
            PlaceHero(2, -80f);
            PlaceNamed("EnergyIcon", new Vector2(0f, 0f), new Vector2(48f, 196f), new Vector2(36f, 36f));
            PlaceNamed("EnergyText", new Vector2(0f, 0f), new Vector2(118f, 196f), new Vector2(120f, 36f));
            PlaceNamed("DrawText", new Vector2(0f, 0f), new Vector2(90f, 148f), new Vector2(140f, 28f));
            PlaceNamed("HandCountText", new Vector2(0f, 0f), new Vector2(90f, 112f), new Vector2(140f, 28f));
            PlaceNamed("EndTurn", new Vector2(1f, 0f), new Vector2(-78f, 196f), new Vector2(132f, 48f));
            PlaceNamed("ComboText", new Vector2(1f, 0f), new Vector2(-78f, 78f), new Vector2(140f, 28f));
            PlaceNamed("DiscardText", new Vector2(1f, 0f), new Vector2(-78f, 46f), new Vector2(140f, 28f));
            PlaceNamed("SpeedButton", new Vector2(1f, 1f), new Vector2(-168f, -36f), new Vector2(64f, 40f));
            PlaceNamed("LogButton", new Vector2(1f, 1f), new Vector2(-104f, -36f), new Vector2(48f, 40f));
            PlaceNamed("SettingsButton", new Vector2(1f, 1f), new Vector2(-48f, -36f), new Vector2(48f, 40f));
            var bossBg = FindRt("BossHpBg");
            if (bossBg != null)
            {
                bossBg.anchorMin = new Vector2(0.5f, 0.5f);
                bossBg.anchorMax = new Vector2(0.5f, 0.5f);
                bossBg.sizeDelta = new Vector2(420f, 24f);
                bossBg.anchoredPosition = new Vector2(90f, 0f);
            }
            if (BossHpText != null)
            {
                var rt = BossHpText.rectTransform;
                rt.SetParent(bossBg != null ? bossBg : rt.parent, false);
                Stretch(rt);
                BossHpText.alignment = TextAlignmentOptions.Center;
            }
        }

        void PlaceHero(int index, float y)
        {
            var rt = FindRt("Hero" + index);
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(18f, y);
            rt.sizeDelta = new Vector2(390f, 156f);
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
            maskRt.anchoredPosition = new Vector2(86f, 0f);
            maskRt.sizeDelta = new Vector2(150f, 150f);
            var ring = slot.Find("SelectRing") as RectTransform;
            if (ring != null)
            {
                ring.anchorMin = new Vector2(0f, 0.5f);
                ring.anchorMax = new Vector2(0f, 0.5f);
                ring.pivot = new Vector2(0.5f, 0.5f);
                ring.anchoredPosition = new Vector2(86f, 0f);
                ring.sizeDelta = new Vector2(162f, 162f);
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

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
