using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatHeroes
{
    public static class BattleLayout
    {
        public const float RefWidth = 390f;
        public const float RefHeight = 844f;
        public const float TopHud = 108f;
        public const float HeroRow = 90f;
        public const float PileRow = 46f;
        public const float HandArea = 272f;
        public const float ActionBar = 80f;

        public static bool IsPortrait
        {
            get { return Screen.height > Screen.width + 8; }
        }

        public static float StageHeight { get; private set; } = 248f;
        public static float StageCenterFromBottom { get; private set; } = 612f;
        public static float CanvasWidth { get; private set; } = 390f;
        public static float CanvasHeight { get; private set; } = 844f;

        struct RectSnap
        {
            public RectTransform Rt;
            public Vector2 AnchorMin;
            public Vector2 AnchorMax;
            public Vector2 Pivot;
            public Vector2 Anchored;
            public Vector2 Size;
            public Vector3 Scale;
            public Transform Parent;
            public int Sibling;
            public string Name;
            public float FontSize;
            public bool HasFont;
        }

        static readonly List<RectSnap> Landscape = new List<RectSnap>();
        static bool _captured;
        static Vector2 _landRef = new Vector2(1920f, 1080f);
        static float _landMatch = 0.5f;
        static int _landScaleMode = 1;
        static bool _portraitApplied;
        static TextMeshProUGUI _matchup;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Landscape.Clear();
            _captured = false;
            _portraitApplied = false;
            _matchup = null;
        }

        public static void CaptureLandscape(Canvas canvas)
        {
            if (canvas == null)
                return;
            if (_captured && Landscape.Count > 0 && Landscape[0].Rt != null)
                return;
            _captured = false;
            _portraitApplied = false;
            var top = FindRt("TopBar");
            if (top != null && top.anchorMin.x < 0.1f && top.anchorMax.x > 0.9f && top.sizeDelta.y > 80f)
                return;
            Landscape.Clear();
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                _landRef = scaler.referenceResolution;
                _landMatch = scaler.matchWidthOrHeight;
                _landScaleMode = (int)scaler.uiScaleMode;
            }
            var root = canvas.transform;
            for (int i = 0; i < root.childCount; i++)
                CaptureTree(root.GetChild(i) as RectTransform);
            _captured = Landscape.Count > 0;
        }

        static void CaptureTree(RectTransform rt)
        {
            if (rt == null)
                return;
            Landscape.Add(new RectSnap
            {
                Rt = rt,
                AnchorMin = rt.anchorMin,
                AnchorMax = rt.anchorMax,
                Pivot = rt.pivot,
                Anchored = rt.anchoredPosition,
                Size = rt.sizeDelta,
                Scale = rt.localScale,
                Parent = rt.parent,
                Sibling = rt.GetSiblingIndex(),
                Name = rt.name,
                HasFont = rt.GetComponent<TextMeshProUGUI>() != null,
                FontSize = rt.GetComponent<TextMeshProUGUI>() != null ? rt.GetComponent<TextMeshProUGUI>().fontSize : 0f
            });
            for (int i = 0; i < rt.childCount; i++)
                CaptureTree(rt.GetChild(i) as RectTransform);
        }

        public static void RestoreLandscape(Canvas canvas)
        {
            if (!_captured)
                return;
            for (int i = 0; i < Landscape.Count; i++)
            {
                var snap = Landscape[i];
                if (snap.Rt == null)
                    continue;
                snap.Rt.anchorMin = snap.AnchorMin;
                snap.Rt.anchorMax = snap.AnchorMax;
                snap.Rt.pivot = snap.Pivot;
                snap.Rt.anchoredPosition = snap.Anchored;
                snap.Rt.sizeDelta = snap.Size;
                snap.Rt.localScale = snap.Scale;
                if (snap.Parent != null && snap.Rt.parent != snap.Parent)
                    snap.Rt.SetParent(snap.Parent, false);
                snap.Rt.SetSiblingIndex(snap.Sibling);
                if (snap.HasFont)
                {
                    var tmp = snap.Rt.GetComponent<TextMeshProUGUI>();
                    if (tmp != null)
                        tmp.fontSize = snap.FontSize;
                }
            }
            if (canvas != null)
            {
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = (CanvasScaler.ScaleMode)_landScaleMode;
                    scaler.referenceResolution = _landRef;
                    scaler.matchWidthOrHeight = _landMatch;
                }
            }
            var hud = Object.FindFirstObjectByType<BattleHud>();
            if (hud != null)
                hud.EnsurePhase4Chrome();
            if (_matchup != null)
                _matchup.gameObject.SetActive(false);
            TearDownLogPortrait();
            _portraitApplied = false;
        }

        public static void Apply(BattleHud hud)
        {
            if (hud == null)
                return;
            var canvas = hud.GetComponentInParent<Canvas>();
            if (canvas == null)
                canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
                return;
            CaptureLandscape(canvas);
            if (IsPortrait)
                ApplyPortrait(hud, canvas);
            else if (_portraitApplied)
                RestoreLandscape(canvas);
        }

        public static void ApplyPortrait(BattleHud hud, Canvas canvas)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
                scaler.matchWidthOrHeight = 0f;
            }
            Canvas.ForceUpdateCanvases();
            var canvasRt = canvas.transform as RectTransform;
            float w = canvasRt != null && canvasRt.rect.width > 8f ? canvasRt.rect.width : RefWidth;
            float h = canvasRt != null && canvasRt.rect.height > 8f ? canvasRt.rect.height : RefHeight;
            CanvasWidth = w;
            CanvasHeight = h;

            float top = TopHud;
            float heroes = HeroRow;
            float piles = PileRow;
            float hand = HandArea;
            float action = ActionBar;
            float stage = h - (top + heroes + piles + hand + action);
            if (stage < 132f)
            {
                float need = 132f - stage;
                float takeHand = Mathf.Min(need, 48f);
                hand -= takeHand;
                need -= takeHand;
                if (need > 0f)
                    top = Mathf.Max(96f, top - need);
                stage = h - (top + heroes + piles + hand + action);
            }
            if (h > RefHeight)
                stage += h - RefHeight;
            StageHeight = Mathf.Max(120f, stage);
            float bottomStack = action + hand + piles + heroes;
            StageCenterFromBottom = bottomStack + StageHeight * 0.5f;

            PlaceTop(hud, w, h, top);
            PlaceHeroes(w, h, top, StageHeight, heroes);
            PlacePiles(w, action + hand, piles);
            PlaceHandRoot(hud, w, action, hand);
            PlaceAction(hud, w, action);
            PlaceMatchup(hud, w, h, top, StageHeight);
            PlaceHint(hud, w, h, top, StageHeight);
            PlaceModals(w, h);
            _portraitApplied = true;
        }

        static void PlaceTop(BattleHud hud, float w, float h, float top)
        {
            var topBar = FindRt("TopBar");
            if (topBar != null)
            {
                topBar.anchorMin = new Vector2(0f, 1f);
                topBar.anchorMax = new Vector2(1f, 1f);
                topBar.pivot = new Vector2(0.5f, 1f);
                topBar.anchoredPosition = Vector2.zero;
                topBar.sizeDelta = new Vector2(0f, top);
            }
            var turn = FindRt("TurnText");
            if (turn != null && topBar != null)
            {
                turn.SetParent(topBar, false);
                SetLocal(turn, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(10f, -18f), new Vector2(150f, 28f));
                var turnTmp = turn.GetComponent<TextMeshProUGUI>();
                if (turnTmp != null)
                {
                    turnTmp.fontSize = 16;
                    turnTmp.alignment = TextAlignmentOptions.Left;
                    turnTmp.textWrappingMode = TextWrappingModes.NoWrap;
                    turnTmp.overflowMode = TextOverflowModes.Overflow;
                }
            }
            PlaceScreen("Speed", new Vector2(1f, 1f), new Vector2(-118f, -18f), new Vector2(44f, 36f), 0);
            PlaceScreen("LogButton", new Vector2(1f, 1f), new Vector2(-74f, -18f), new Vector2(40f, 36f), 0);
            PlaceScreen("SettingsButton", new Vector2(1f, 1f), new Vector2(-28f, -18f), new Vector2(40f, 36f), 0);

            if (hud.BossName != null)
            {
                var rt = hud.BossName.rectTransform;
                rt.SetParent(topBar != null ? topBar : rt.parent, false);
                SetLocal(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(78f, -50f), new Vector2(150f, 28f));
                hud.BossName.fontSize = 16;
                hud.BossName.alignment = TextAlignmentOptions.Left;
            }
            var wind = FindRt("WindIcon");
            if (wind != null && topBar != null)
            {
                wind.SetParent(topBar, false);
                SetLocal(wind, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(22f, -50f), new Vector2(22f, 22f));
            }
            var hpBg = FindRt("BossHpBg");
            if (hpBg != null && topBar != null)
            {
                hpBg.SetParent(topBar, false);
                SetLocal(hpBg, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(18f, -50f), new Vector2(-168f, 22f));
                hpBg.offsetMin = new Vector2(150f, hpBg.offsetMin.y);
            }
            if (hud.BossHpText != null)
                hud.BossHpText.fontSize = 14;
            if (hud.BossShieldText != null && topBar != null)
            {
                var rt = hud.BossShieldText.rectTransform;
                rt.SetParent(topBar, false);
                SetLocal(rt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-10f, -50f), new Vector2(56f, 24f));
                hud.BossShieldText.fontSize = 16;
                hud.BossShieldText.alignment = TextAlignmentOptions.Right;
            }
            if (hud.BossStatusText != null && topBar != null)
            {
                var rt = hud.BossStatusText.rectTransform;
                rt.SetParent(topBar, false);
                SetLocal(rt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-70f, -50f), new Vector2(90f, 22f));
                hud.BossStatusText.fontSize = 13;
                hud.BossStatusText.alignment = TextAlignmentOptions.Right;
            }

            var intent = FindRt("IntentCapsule");
            if (intent != null)
            {
                intent.anchorMin = new Vector2(0f, 1f);
                intent.anchorMax = new Vector2(1f, 1f);
                intent.pivot = new Vector2(0.5f, 1f);
                intent.anchoredPosition = new Vector2(0f, -72f);
                intent.sizeDelta = new Vector2(-16f, 32f);
            }
            if (hud.IntentText != null)
            {
                hud.IntentText.fontSize = 15;
                hud.IntentText.alignment = TextAlignmentOptions.Left;
            }
            if (hud.IntentNextText != null)
            {
                var rt = hud.IntentNextText.rectTransform;
                rt.anchorMin = new Vector2(1f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-8f, 0f);
                rt.sizeDelta = new Vector2(120f, 24f);
                hud.IntentNextText.fontSize = 13;
                hud.IntentNextText.alignment = TextAlignmentOptions.Right;
            }
        }

        static void PlaceHeroes(float w, float h, float top, float stage, float heroes)
        {
            float yFromTop = top + stage;
            float slotW = (w - 16f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var rt = FindRt("Hero" + i);
                if (rt == null)
                    continue;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(8f + i * slotW, -yFromTop);
                rt.sizeDelta = new Vector2(slotW - 4f, heroes);
                CompactHero(rt, slotW - 4f, heroes);
            }
        }

        static void CompactHero(RectTransform slot, float w, float h)
        {
            var mask = slot.Find("PortraitMask") as RectTransform;
            if (mask != null)
            {
                mask.anchorMin = new Vector2(0f, 0.5f);
                mask.anchorMax = new Vector2(0f, 0.5f);
                mask.pivot = new Vector2(0.5f, 0.5f);
                mask.anchoredPosition = new Vector2(28f, 8f);
                mask.sizeDelta = new Vector2(48f, 48f);
            }
            var ring = slot.Find("SelectRing") as RectTransform;
            if (ring != null)
            {
                ring.anchorMin = new Vector2(0f, 0.5f);
                ring.anchorMax = new Vector2(0f, 0.5f);
                ring.pivot = new Vector2(0.5f, 0.5f);
                ring.anchoredPosition = new Vector2(28f, 8f);
                ring.sizeDelta = new Vector2(54f, 54f);
            }
            var name = slot.Find("Name") as RectTransform;
            if (name != null)
            {
                name.anchorMin = new Vector2(0f, 1f);
                name.anchorMax = new Vector2(1f, 1f);
                name.pivot = new Vector2(0f, 1f);
                name.anchoredPosition = new Vector2(56f, -6f);
                name.sizeDelta = new Vector2(-60f, 22f);
                var tmp = name.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.fontSize = 13;
                    tmp.alignment = TextAlignmentOptions.Left;
                    tmp.textWrappingMode = TextWrappingModes.NoWrap;
                    tmp.overflowMode = TextOverflowModes.Overflow;
                }
            }
            var hpBg = slot.Find("HpBg") as RectTransform;
            if (hpBg != null)
            {
                hpBg.anchorMin = new Vector2(0f, 0f);
                hpBg.anchorMax = new Vector2(1f, 0f);
                hpBg.pivot = new Vector2(0f, 0f);
                hpBg.anchoredPosition = new Vector2(56f, 10f);
                hpBg.sizeDelta = new Vector2(-64f, 20f);
            }
            PlaceChild(slot, "ShieldIcon", new Vector2(1f, 1f), new Vector2(-28f, -16f), new Vector2(16f, 16f));
            PlaceChild(slot, "ShieldText", new Vector2(1f, 1f), new Vector2(-12f, -16f), new Vector2(22f, 18f));
            PlaceChild(slot, "PassiveIcon", new Vector2(0f, 0f), new Vector2(28f, 16f), new Vector2(16f, 16f));
            PlaceChild(slot, "DeathIcon", new Vector2(0f, 0.5f), new Vector2(28f, 8f), new Vector2(20f, 20f));
            PlaceChild(slot, "TargetMark", new Vector2(0f, 1f), new Vector2(46f, -10f), new Vector2(18f, 18f));
        }

        static void PlacePiles(float w, float y, float piles)
        {
            PlaceBottom("DrawText", new Vector2(0f, 0f), new Vector2(70f, y + piles * 0.5f), new Vector2(120f, 28f), 14);
            PlaceBottom("HandCountText", new Vector2(0.5f, 0f), new Vector2(0f, y + piles * 0.5f), new Vector2(140f, 28f), 14);
            PlaceBottom("DiscardText", new Vector2(1f, 0f), new Vector2(-70f, y + piles * 0.5f), new Vector2(120f, 28f), 14);
        }

        static void PlaceHandRoot(BattleHud hud, float w, float action, float hand)
        {
            if (hud.HandRoot == null)
                return;
            hud.HandRoot.anchorMin = new Vector2(0f, 0f);
            hud.HandRoot.anchorMax = new Vector2(1f, 0f);
            hud.HandRoot.pivot = new Vector2(0.5f, 0f);
            hud.HandRoot.anchoredPosition = new Vector2(0f, action);
            hud.HandRoot.sizeDelta = new Vector2(0f, hand);
        }

        static void PlaceAction(BattleHud hud, float w, float action)
        {
            var bottom = FindRt("BottomBar");
            if (bottom != null)
            {
                bottom.anchorMin = new Vector2(0f, 0f);
                bottom.anchorMax = new Vector2(1f, 0f);
                bottom.pivot = new Vector2(0.5f, 0f);
                bottom.anchoredPosition = Vector2.zero;
                bottom.sizeDelta = new Vector2(0f, action);
            }
            PlaceBottom("EnergyIcon", new Vector2(0f, 0f), new Vector2(28f, 42f), new Vector2(28f, 28f), 0);
            PlaceBottom("EnergyText", new Vector2(0f, 0f), new Vector2(78f, 42f), new Vector2(80f, 32f), 18);
            PlaceBottom("EndTurn", new Vector2(1f, 0f), new Vector2(-82f, 40f), new Vector2(148f, 51f), 20);
            PlaceBottom("ComboText", new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(140f, 22f), 13);
            if (hud.ComboSeals != null)
            {
                for (int i = 0; i < hud.ComboSeals.Length; i++)
                {
                    if (hud.ComboSeals[i] == null)
                        continue;
                    var rt = hud.ComboSeals[i].rectTransform;
                    rt.SetParent(bottom != null ? bottom : rt.parent, false);
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(16f, 16f);
                    rt.anchoredPosition = new Vector2(-22f + i * 22f, 48f);
                    rt.localEulerAngles = new Vector3(0f, 0f, 45f);
                }
            }
        }

        static void PlaceMatchup(BattleHud hud, float w, float h, float top, float stage)
        {
            var canvas = hud.GetComponentInParent<Canvas>();
            var parent = canvas != null ? canvas.transform : hud.transform;
            if (_matchup == null)
            {
                var existing = parent.Find("PortraitMatchup");
                if (existing != null)
                    _matchup = existing.GetComponent<TextMeshProUGUI>();
            }
            if (_matchup == null)
            {
                var go = new GameObject("PortraitMatchup", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                go.transform.SetParent(parent, false);
                _matchup = go.GetComponent<TextMeshProUGUI>();
                _matchup.font = hud.MediumFont != null ? hud.MediumFont : hud.BoldFont;
                _matchup.raycastTarget = false;
                _matchup.alignment = TextAlignmentOptions.Left;
                _matchup.color = Color.white;
            }
            _matchup.gameObject.SetActive(true);
            _matchup.text = "火 → 风\n×1.5";
            _matchup.fontSize = 14;
            var rt = _matchup.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(10f, -(top + 8f));
            rt.sizeDelta = new Vector2(72f, 44f);
        }

        static void PlaceModals(float w, float h)
        {
            StretchPanel("LogPanel", 16f, 80f);
            StretchPanel("SettingsPanel", 16f, 80f);
            StretchPanel("ResultPanel", 12f, 16f);
            FitResultContents();
            FitLogPortrait();
        }

        public static void FitLogPortrait()
        {
            if (!IsPortrait)
                return;
            var panel = FindRt("LogPanel");
            var textRt = FindRt("LogText");
            if (panel == null || textRt == null)
                return;
            Canvas.ForceUpdateCanvases();
            var viewport = panel.Find("LogViewport") as RectTransform;
            if (viewport == null)
            {
                var go = new GameObject("LogViewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
                viewport = go.GetComponent<RectTransform>();
                viewport.SetParent(panel, false);
                var img = go.GetComponent<Image>();
                img.color = new Color(0f, 0f, 0f, 0.01f);
                img.raycastTarget = true;
            }
            viewport.SetAsFirstSibling();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.pivot = new Vector2(0.5f, 0.5f);
            viewport.offsetMin = new Vector2(16f, 88f);
            viewport.offsetMax = new Vector2(-16f, -16f);
            if (textRt.parent != viewport)
                textRt.SetParent(viewport, false);
            textRt.anchorMin = new Vector2(0f, 1f);
            textRt.anchorMax = new Vector2(1f, 1f);
            textRt.pivot = new Vector2(0f, 1f);
            textRt.anchoredPosition = Vector2.zero;
            var tmp = textRt.GetComponent<TextMeshProUGUI>();
            float viewH = Mathf.Max(80f, panel.rect.height - 104f);
            float textH = viewH;
            if (tmp != null)
            {
                tmp.alignment = TextAlignmentOptions.TopLeft;
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.overflowMode = TextOverflowModes.Overflow;
                tmp.fontSize = 18;
                tmp.margin = new Vector4(4f, 4f, 4f, 4f);
                tmp.ForceMeshUpdate();
                textH = Mathf.Max(viewH, tmp.preferredHeight + 12f);
            }
            textRt.sizeDelta = new Vector2(0f, textH);
            var scroll = panel.GetComponent<ScrollRect>();
            if (scroll == null)
                scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.content = textRt;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.scrollSensitivity = 24f;
            scroll.verticalNormalizedPosition = textH > viewH + 1f ? 0f : 1f;
            var close = FindDeep(panel, "LogClose");
            if (close != null)
            {
                close.SetAsLastSibling();
                float btnW = Mathf.Min(220f, Mathf.Max(148f, panel.rect.width - 48f));
                SetLocal(close, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(btnW, 56f));
            }
        }

        static void TearDownLogPortrait()
        {
            var panel = FindRt("LogPanel");
            if (panel == null)
                return;
            var textRt = FindDeep(panel, "LogText");
            if (textRt != null && textRt.parent != panel)
                textRt.SetParent(panel, false);
            var scroll = panel.GetComponent<ScrollRect>();
            if (scroll != null)
                Object.DestroyImmediate(scroll);
            var viewport = panel.Find("LogViewport");
            if (viewport != null)
                Object.DestroyImmediate(viewport.gameObject);
            var tmp = textRt != null ? textRt.GetComponent<TextMeshProUGUI>() : null;
            if (tmp != null)
                tmp.margin = Vector4.zero;
        }

        static void PlaceHint(BattleHud hud, float w, float h, float top, float stage)
        {
            if (hud == null || hud.HintText == null)
                return;
            var rt = hud.HintText.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -(top + stage - 28f));
            rt.sizeDelta = new Vector2(Mathf.Min(280f, w - 24f), 24f);
            hud.HintText.fontSize = 16;
            hud.HintText.alignment = TextAlignmentOptions.Center;
            hud.HintText.raycastTarget = false;
        }

        static void FitResultContents()
        {
            var panel = FindRt("ResultPanel");
            if (panel == null)
                return;
            float pw = Mathf.Max(240f, panel.rect.width);
            float ph = Mathf.Max(220f, panel.rect.height);
            var text = FindDeep(panel, "ResultText");
            if (text != null)
            {
                SetLocal(text, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 36f), new Vector2(pw - 32f, ph - 120f));
                var tmp = text.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.fontSize = 22;
                    tmp.alignment = TextAlignmentOptions.TopLeft;
                    tmp.textWrappingMode = TextWrappingModes.Normal;
                    tmp.overflowMode = TextOverflowModes.Overflow;
                }
            }
            float btnW = Mathf.Min(148f, (pw - 36f) * 0.5f);
            PlaceNamed(panel, "Restart", new Vector2(-btnW * 0.5f - 6f, -ph * 0.5f + 48f), new Vector2(btnW, 48f));
            PlaceNamed(panel, "Menu", new Vector2(btnW * 0.5f + 6f, -ph * 0.5f + 48f), new Vector2(btnW, 48f));
        }

        static void PlaceNamed(RectTransform parent, string name, Vector2 pos, Vector2 size)
        {
            var rt = FindDeep(parent, name);
            if (rt == null)
                return;
            SetLocal(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        }

        static void StretchPanel(string name, float padX, float padY)
        {
            var rt = FindRt(name);
            if (rt == null)
                return;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        public static void LayoutHandPortrait(IList<CardView> cards, int n, RectTransform handRoot)
        {
            if (handRoot == null || cards == null)
                return;
            float width = handRoot.rect.width;
            float height = handRoot.rect.height;
            float margin = 8f;
            float gap = 6f;
            int topCount;
            int botCount;
            if (n <= 0)
                return;
            if (n <= 4)
            {
                topCount = n;
                botCount = 0;
            }
            else if (n == 5)
            {
                topCount = 3;
                botCount = 2;
            }
            else if (n == 6)
            {
                topCount = 3;
                botCount = 3;
            }
            else if (n == 7)
            {
                topCount = 4;
                botCount = 3;
            }
            else
            {
                topCount = 4;
                botCount = n - 4;
            }
            int cols = Mathf.Max(topCount, botCount);
            float cardW = Mathf.Min(89f, (width - margin * 2f - gap * (cols - 1)) / Mathf.Max(1, cols));
            float cardH = Mathf.Min(131f, cardW * (131f / 89f));
            if (botCount > 0 && cardH * 2f + gap > height - 8f)
            {
                cardH = (height - 8f - gap) * 0.5f;
                cardW = Mathf.Min(cardW, cardH * (89f / 131f));
            }
            float rowH = cardH;
            float topY = botCount > 0 ? height - 6f - rowH * 0.5f : 10f + rowH * 0.5f;
            float botY = 8f + rowH * 0.5f;
            PlaceRow(cards, 0, topCount, cardW, cardH, gap, width, topY);
            if (botCount > 0)
                PlaceRow(cards, topCount, botCount, cardW, cardH, gap, width, botY);
        }

        static void PlaceRow(IList<CardView> cards, int start, int count, float cardW, float cardH, float gap, float width, float y)
        {
            float span = count * cardW + (count - 1) * gap;
            float x0 = -span * 0.5f + cardW * 0.5f;
            for (int i = 0; i < count; i++)
            {
                int index = start + i;
                if (index >= cards.Count || cards[index] == null)
                    continue;
                var rt = cards[index].transform as RectTransform;
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(cardW, cardH);
                cards[index].SetHome(new Vector2(x0 + i * (cardW + gap), y));
                cards[index].Relayout();
            }
        }

        public static bool DebugCaptured() { return _captured; }
        public static bool DebugPortraitApplied() { return _portraitApplied; }
        public static string DebugSnap(string name)
        {
            for (int i = 0; i < Landscape.Count; i++)
            {
                if (Landscape[i].Name == name)
                    return Landscape[i].AnchorMin + "-" + Landscape[i].AnchorMax + " size=" + Landscape[i].Size + " pos=" + Landscape[i].Anchored;
            }
            return "missing count=" + Landscape.Count;
        }

        public static int RowCount(int n, bool top)
        {
            if (n <= 0) return 0;
            if (n <= 4) return top ? n : 0;
            if (n == 5) return top ? 3 : 2;
            if (n == 6) return 3;
            if (n == 7) return top ? 4 : 3;
            return 4;
        }

        static void PlaceScreen(string name, Vector2 anchor, Vector2 pos, Vector2 size, int font)
        {
            var rt = FindRt(name);
            if (rt == null)
                return;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            if (font > 0)
            {
                var tmp = rt.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                    tmp.fontSize = font;
            }
        }

        static void PlaceBottom(string name, Vector2 anchor, Vector2 pos, Vector2 size, int font)
        {
            PlaceScreen(name, anchor, pos, size, font);
        }

        static void PlaceChild(RectTransform slot, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = slot.Find(name) as RectTransform;
            if (rt == null)
                return;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void SetLocal(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static RectTransform FindRt(string name)
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                var hit = FindDeep(canvas.transform, name);
                if (hit != null)
                    return hit;
            }
            var go = GameObject.Find(name);
            return go != null ? go.transform as RectTransform : null;
        }

        static RectTransform FindDeep(Transform root, string name)
        {
            if (root == null)
                return null;
            if (root.name == name)
                return root as RectTransform;
            for (int i = 0; i < root.childCount; i++)
            {
                var hit = FindDeep(root.GetChild(i), name);
                if (hit != null)
                    return hit;
            }
            return null;
        }
    }
}
