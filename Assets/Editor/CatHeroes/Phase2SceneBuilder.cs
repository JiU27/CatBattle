using CatHeroes;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CatHeroes.Editor
{
    public static class Phase2SceneBuilder
    {
        const string FontRoot = "Assets/Art/Fonts";

        [MenuItem("Tools/Cat Heroes/Rebuild Phase2 UI")]
        public static void Rebuild()
        {
            if (System.IO.File.Exists("Assets/Scenes/Battle.unity"))
            {
                Debug.LogError("[Cat Heroes] 已禁止重建 Battle 场景，以免覆盖手调鼠王姿态。");
                return;
            }
            ImportTeamCut();
            BuildMainMenu();
            BuildBattle();
            Debug.Log("[Cat Heroes] Phase2 UI rebuilt.");
        }

        static void ImportTeamCut()
        {
            string[] paths =
            {
                "Assets/Art/CatHeroes/Cut/Aligned/WarPanel.png",
                "Assets/Art/CatHeroes/Cut/Aligned/RogPanel.png",
                "Assets/Art/CatHeroes/Cut/Aligned/PriPanel.png",
                "Assets/Art/CatHeroes/Cut/Tight/WarPanel.png",
                "Assets/Art/CatHeroes/Cut/Tight/RogPanel.png",
                "Assets/Art/CatHeroes/Cut/Tight/PriPanel.png"
            };
            foreach (var path in paths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }
        }

        static void BuildMainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateEventSystem();
            var canvas = CreateCanvas("MenuCanvas");
            var overlay = CreateImage(canvas.transform, "ModalOverlay", UiWhiteSprite(), new Color(0f, 0f, 0f, 0.55f));
            Stretch(overlay.rectTransform);
            overlay.raycastTarget = true;
            overlay.gameObject.SetActive(false);

            var safe = CreateUi("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            Stretch(safe);
            var bg = CreateImage(safe, "Background", LoadSprite("Assets/Art/CatHeroes/Backgrounds/Castle.png"), Color.white);
            Stretch(bg.rectTransform);

            var title = CreateTmp(safe, "Title", "猫咪英雄 · 三回合试炼", Bold(), 64, new Vector2(0, 220), new Vector2(900, 90));
            title.alignment = TextAlignmentOptions.Center;
            var start = CreateButton(safe, "StartButton", "开始游戏", new Vector2(0, 40));
            var rules = CreateButton(safe, "RulesButton", "规则说明", new Vector2(0, -40));
            var settings = CreateButton(safe, "SettingsButton", "设置", new Vector2(0, -120));

            var rulesPanel = CreatePanel(canvas.transform, "RulesPanel", Vector2.zero, new Vector2(760, 420));
            CreateTmp(rulesPanel.transform, "RulesText",
                "三只猫共用一手牌与每回合 3 点能量。先看鼠王意图，再分配输出、护盾与治疗。\n火克风，水被风克。第 3 张起的伤害牌各 +5。最多 10 回合。",
                Medium(), 26, new Vector2(0, 20), new Vector2(700, 300)).alignment = TextAlignmentOptions.TopLeft;
            CreateButton(rulesPanel.transform, "RulesClose", "关闭", new Vector2(0, -160));

            var settingsPanel = CreatePanel(canvas.transform, "SettingsPanel", Vector2.zero, new Vector2(520, 360));
            var music = CreateSlider(settingsPanel.transform, "Music", new Vector2(0, 80));
            var sfx = CreateSlider(settingsPanel.transform, "Sfx", new Vector2(0, 20));
            var shake = CreateToggle(settingsPanel.transform, "Shake", "屏幕震动", new Vector2(0, -40));
            var numbers = CreateToggle(settingsPanel.transform, "Numbers", "伤害数字", new Vector2(0, -90));
            CreateButton(settingsPanel.transform, "SettingsClose", "关闭", new Vector2(0, -145));

            var stack = canvas.gameObject.AddComponent<UiModalStack>();
            stack.Overlay = overlay;
            var menu = canvas.gameObject.AddComponent<MainMenuController>();
            menu.Config = AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/ScriptableObjects/CatHeroes/BattleConfig.asset");
            menu.RulesPanel = rulesPanel;
            menu.SettingsPanel = settingsPanel;
            menu.MusicSlider = music;
            menu.SfxSlider = sfx;
            menu.ShakeToggle = shake;
            menu.NumbersToggle = numbers;
            menu.Modals = stack;
            rulesPanel.SetActive(false);
            settingsPanel.SetActive(false);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        static void BuildBattle()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateEventSystem();

            var stageGo = new GameObject("Stage");
            var bg = new GameObject("Background").AddComponent<SpriteRenderer>();
            bg.transform.SetParent(stageGo.transform);
            bg.sprite = LoadSprite("Assets/Art/CatHeroes/Backgrounds/Castle.png");
            bg.sortingOrder = -20;
            FitBackground(bg);

            var boss = new GameObject("Boss").AddComponent<SpriteRenderer>();
            boss.transform.SetParent(stageGo.transform);
            boss.sprite = LoadSprite("Assets/Art/CatHeroes/Boss/RatIdle.png");
            boss.sortingOrder = 0;
            boss.transform.position = new Vector3(0.15f, -1.55f, 0f);
            boss.transform.localScale = Vector3.one * 0.22f;

            var sessionGo = new GameObject("BattleSession");
            var session = sessionGo.AddComponent<BattleSession>();
            session.Config = AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/ScriptableObjects/CatHeroes/BattleConfig.asset");

            var stage = stageGo.AddComponent<BattleStage>();
            stage.Background = bg;
            stage.Boss = boss;
            stage.Config = session.Config;
            stage.Session = session;

            var canvas = CreateCanvas("BattleCanvas");
            var overlay = CreateImage(canvas.transform, "ModalOverlay", UiWhiteSprite(), new Color(0f, 0f, 0f, 0.55f));
            Stretch(overlay.rectTransform);
            overlay.raycastTarget = true;
            overlay.gameObject.SetActive(false);

            var safe = CreateUi("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            Stretch(safe);

            var hud = canvas.gameObject.AddComponent<BattleHud>();
            hud.Session = session;
            hud.Config = session.Config;
            hud.MediumFont = Medium();
            hud.BoldFont = Bold();
            hud.CardFrame = LoadSprite("Assets/Art/CatHeroes/Common/Frame.png");
            hud.PanelSprite = LoadSprite("Assets/Art/CatHeroes/Common/Panel.png");

            hud.TurnText = CreateTmp(safe, "TurnText", "回合 1 / 10", Bold(), 26, new Vector2(-820, 490), new Vector2(220, 40));
            var topBar = CreateImage(safe, "TopBar", UiWhiteSprite(), new Color(0.08f, 0.09f, 0.1f, 0.88f));
            topBar.rectTransform.anchoredPosition = new Vector2(40, 490);
            topBar.rectTransform.sizeDelta = new Vector2(620, 54);
            var wind = CreateImage(topBar.transform, "WindIcon", LoadSprite("Assets/Art/CatHeroes/Icons/Wind.png"), Color.white);
            wind.rectTransform.anchoredPosition = new Vector2(-270, 0);
            wind.rectTransform.sizeDelta = new Vector2(36, 36);
            wind.preserveAspect = true;
            hud.BossName = CreateTmp(topBar.transform, "BossName", "机械鼠王", Bold(), 26, new Vector2(-170, 0), new Vector2(160, 36));
            var hpBg = CreateImage(topBar.transform, "BossHpBg", UiWhiteSprite(), new Color(0.2f, 0.08f, 0.08f, 1f));
            hpBg.rectTransform.anchoredPosition = new Vector2(70, 0);
            hpBg.rectTransform.sizeDelta = new Vector2(280, 22);
            hud.BossHpFill = CreateImage(hpBg.transform, "Fill", UiWhiteSprite(), new Color(0.86f, 0.22f, 0.2f, 1f));
            Stretch(hud.BossHpFill.rectTransform);
            hud.BossHpFill.type = Image.Type.Filled;
            hud.BossHpFill.fillMethod = Image.FillMethod.Horizontal;
            hud.BossHpFillRect = hud.BossHpFill.rectTransform;
            hud.BossHpText = CreateTmp(topBar.transform, "BossHpText", "200 / 200", Bold(), 20, new Vector2(70, 0), new Vector2(200, 28));

            var intent = CreateImage(safe, "IntentCapsule", UiWhiteSprite(), new Color(0.1f, 0.1f, 0.12f, 0.9f));
            intent.rectTransform.anchoredPosition = new Vector2(40, 430);
            intent.rectTransform.sizeDelta = new Vector2(360, 42);
            hud.IntentIcon = CreateImage(intent.transform, "IntentIcon", LoadSprite("Assets/Art/CatHeroes/Icons/Hit.png"), Color.white);
            hud.IntentIcon.rectTransform.anchoredPosition = new Vector2(-150, 0);
            hud.IntentIcon.rectTransform.sizeDelta = new Vector2(28, 28);
            hud.IntentText = CreateTmp(intent.transform, "IntentText", "普攻 30", Medium(), 20, new Vector2(20, 0), new Vector2(280, 32));

            var logBtn = CreateIconButton(safe, "LogButton", LoadSprite("Assets/Art/CatHeroes/Icons/Log.png"), new Vector2(780, 490));
            var setBtn = CreateIconButton(safe, "SettingsButton", LoadSprite("Assets/Art/CatHeroes/Icons/Cog.png"), new Vector2(860, 490));
            var speed = CreateButton(safe, "Speed", "1×", new Vector2(680, 490));
            speed.GetComponent<RectTransform>().sizeDelta = new Vector2(80, 48);
            hud.SpeedButton = speed;
            hud.SpeedLabel = speed.GetComponentInChildren<TextMeshProUGUI>();

            hud.Heroes = new HeroHudSlot[3];
            for (int i = 0; i < 3; i++)
                hud.Heroes[i] = CreateHeroSlot(safe, i);

            var bottom = CreateImage(safe, "BottomBar", UiWhiteSprite(), new Color(0.07f, 0.08f, 0.09f, 0.92f));
            bottom.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottom.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottom.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottom.rectTransform.anchoredPosition = Vector2.zero;
            bottom.rectTransform.sizeDelta = new Vector2(0f, 250f);
            bottom.raycastTarget = false;

            var energyIcon = CreateImage(safe, "EnergyIcon", LoadSprite("Assets/Art/CatHeroes/Icons/Energy.png"), Color.white);
            energyIcon.rectTransform.anchoredPosition = new Vector2(-860, -430);
            energyIcon.rectTransform.sizeDelta = new Vector2(36, 36);
            hud.EnergyText = CreateTmp(safe, "EnergyText", "3 / 3", Bold(), 28, new Vector2(-790, -430), new Vector2(100, 36));
            hud.DrawText = CreateTmp(safe, "DrawText", "抽牌 8", Medium(), 20, new Vector2(-820, -480), new Vector2(140, 28));
            hud.HandCountText = CreateTmp(safe, "HandCountText", "手牌 5", Medium(), 20, new Vector2(-680, -480), new Vector2(120, 28));

            var hand = CreateUi("HandRoot", safe);
            hand.anchorMin = new Vector2(0.5f, 0f);
            hand.anchorMax = new Vector2(0.5f, 0f);
            hand.pivot = new Vector2(0.5f, 0f);
            hand.anchoredPosition = new Vector2(20, 18);
            hand.sizeDelta = new Vector2(1180, 230);
            hud.HandRoot = hand;

            var end = CreateButton(safe, "EndTurn", "结束回合", new Vector2(800, -400));
            hud.EndTurnButton = end;
            hud.ComboText = CreateTmp(safe, "ComboText", "连击 0 / 3", Medium(), 18, new Vector2(800, -450), new Vector2(200, 28));
            hud.DiscardText = CreateTmp(safe, "DiscardText", "弃牌 0", Medium(), 18, new Vector2(800, -485), new Vector2(160, 28));
            var seal = CreateImage(safe, "Seal", LoadSprite("Assets/Art/CatHeroes/Common/Seal.png"), Color.white);
            seal.rectTransform.anchoredPosition = new Vector2(800, -520);
            seal.rectTransform.sizeDelta = new Vector2(36, 36);

            var drag = CreateUi("DragLayer", canvas.transform);
            Stretch(drag);
            hud.DragLayer = drag;
            hud.HintText = CreateTmp(safe, "HintText", "", Medium(), 20, new Vector2(0, 80), new Vector2(420, 60));

            var tooltipGo = CreatePanel(canvas.transform, "CardTooltip", new Vector2(0, 80), new Vector2(280, 160));
            var tooltip = canvas.gameObject.AddComponent<CardTooltip>();
            tooltip.Root = tooltipGo.GetComponent<RectTransform>();
            tooltip.Title = CreateTmp(tooltipGo.transform, "Title", "", Bold(), 22, new Vector2(0, 50), new Vector2(250, 30));
            tooltip.Body = CreateTmp(tooltipGo.transform, "Body", "", Medium(), 16, new Vector2(0, -16), new Vector2(250, 110));
            tooltip.Body.alignment = TextAlignmentOptions.TopLeft;
            tooltip.Canvas = canvas;
            tooltip.Arrow = CreateImage(tooltipGo.transform, "Tip", LoadSprite("Assets/Art/CatHeroes/Common/Tip.png"), Color.white);
            tooltip.Arrow.rectTransform.anchoredPosition = new Vector2(0, -88);
            tooltip.Arrow.rectTransform.sizeDelta = new Vector2(28, 18);
            tooltipGo.GetComponent<Image>().raycastTarget = false;
            tooltipGo.SetActive(false);
            hud.Tooltip = tooltip;

            var aimRoot = CreateUi("AimCurve", drag);
            Stretch(aimRoot);
            var aim = canvas.gameObject.AddComponent<AimCurve>();
            aim.Root = aimRoot;
            aim.Dots = new Image[12];
            for (int i = 0; i < 12; i++)
            {
                aim.Dots[i] = CreateImage(aimRoot, "Dot" + i, UiWhiteSprite(), new Color(0.25f, 0.9f, 0.95f, 0.95f));
                aim.Dots[i].rectTransform.sizeDelta = new Vector2(12, 12);
            }
            aim.Forbid = CreateImage(aimRoot, "Forbid", UiWhiteSprite(), new Color(0.9f, 0.2f, 0.2f, 0.9f));
            aim.Forbid.rectTransform.sizeDelta = new Vector2(28, 28);
            aimRoot.gameObject.SetActive(false);
            hud.Aim = aim;

            var logPanel = CreatePanel(canvas.transform, "LogPanel", new Vector2(520, 40), new Vector2(420, 360));
            hud.LogPanel = logPanel;
            hud.LogText = CreateTmp(logPanel.transform, "LogText", "", Medium(), 18, new Vector2(0, 10), new Vector2(390, 280));
            hud.LogText.alignment = TextAlignmentOptions.TopLeft;
            CreateButton(logPanel.transform, "LogClose", "关闭", new Vector2(0, -145));
            logPanel.SetActive(false);

            var settingsPanel = CreatePanel(canvas.transform, "SettingsPanel", Vector2.zero, new Vector2(420, 240));
            hud.SettingsPanel = settingsPanel;
            CreateTmp(settingsPanel.transform, "SettingsLabel", "战斗设置", Bold(), 26, new Vector2(0, 70), new Vector2(300, 36));
            CreateButton(settingsPanel.transform, "SettingsClose", "关闭", new Vector2(0, -70));
            settingsPanel.SetActive(false);

            var result = CreatePanel(canvas.transform, "ResultPanel", Vector2.zero, new Vector2(520, 360));
            hud.ResultPanel = result;
            hud.ResultText = CreateTmp(result.transform, "ResultText", "", Bold(), 28, new Vector2(0, 40), new Vector2(460, 220));
            CreateButton(result.transform, "Restart", "重开", new Vector2(-110, -130));
            CreateButton(result.transform, "Menu", "主菜单", new Vector2(110, -130));
            result.SetActive(false);

            var stack = canvas.gameObject.AddComponent<UiModalStack>();
            stack.Overlay = overlay;
            hud.Modals = stack;

            var fx = canvas.gameObject.AddComponent<BattleFx>();
            fx.Session = session;
            fx.Config = session.Config;
            fx.BoldFont = Bold();
            fx.OverlayRoot = safe;
            fx.Slash = LoadSprite("Assets/Art/CatHeroes/FX/Slash.png");
            fx.Flare = LoadSprite("Assets/Art/CatHeroes/FX/Flare.png");
            fx.Drop = LoadSprite("Assets/Art/CatHeroes/FX/Drop.png");
            fx.Leaf = LoadSprite("Assets/Art/CatHeroes/FX/Leaf.png");
            fx.Steam = LoadSprite("Assets/Art/CatHeroes/FX/Steam.png");
            fx.Spark = LoadSprite("Assets/Art/CatHeroes/FX/Spark.png");
            fx.Halo = LoadSprite("Assets/Art/CatHeroes/FX/Halo.png");
            fx.Dust = LoadSprite("Assets/Art/CatHeroes/FX/Dust.png");
            fx.Divine = LoadSprite("Assets/Art/CatHeroes/FX/Divine.png");
            fx.WarAligned = LoadSprite("Assets/Art/CatHeroes/Cut/Aligned/WarPanel.png");
            fx.RogAligned = LoadSprite("Assets/Art/CatHeroes/Cut/Aligned/RogPanel.png");
            fx.PriAligned = LoadSprite("Assets/Art/CatHeroes/Cut/Aligned/PriPanel.png");
            fx.WarTight = LoadSprite("Assets/Art/CatHeroes/Cut/Tight/WarPanel.png");
            fx.RogTight = LoadSprite("Assets/Art/CatHeroes/Cut/Tight/RogPanel.png");
            fx.PriTight = LoadSprite("Assets/Art/CatHeroes/Cut/Tight/PriPanel.png");
            fx.FxImage = CreateImage(safe, "FxImage", null, Color.white);
            fx.FxImage.rectTransform.sizeDelta = new Vector2(180, 180);
            fx.FxImage.preserveAspect = true;
            fx.FxImage.enabled = false;

            var cutRoot = CreatePanel(canvas.transform, "CutRoot", Vector2.zero, new Vector2(1280, 800));
            fx.CutRoot = cutRoot;
            fx.CutWarrior = CreateImage(cutRoot.transform, "WarCut", fx.WarAligned, Color.white);
            Stretch(fx.CutWarrior.rectTransform);
            fx.CutAssassin = CreateImage(cutRoot.transform, "RogCut", fx.RogAligned, Color.white);
            Stretch(fx.CutAssassin.rectTransform);
            fx.CutPriest = CreateImage(cutRoot.transform, "PriCut", fx.PriAligned, Color.white);
            Stretch(fx.CutPriest.rectTransform);
            cutRoot.SetActive(false);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Battle.unity");
        }

        static HeroHudSlot CreateHeroSlot(Transform parent, int index)
        {
            string[] ids = { "War", "Rog", "Pri" };
            Color[] rings = { new Color(0.95f, 0.62f, 0.2f), new Color(0.85f, 0.25f, 0.22f), new Color(0.9f, 0.82f, 0.45f) };
            var panel = CreatePanel(parent, "Hero" + index, new Vector2(-800, 300 - index * 150), new Vector2(300, 136));
            var slot = panel.AddComponent<HeroHudSlot>();
            slot.Frame = CreateImage(panel.transform, "Ring", UiWhiteSprite(), rings[index]);
            slot.Frame.rectTransform.anchoredPosition = new Vector2(-90, 8);
            slot.Frame.rectTransform.sizeDelta = new Vector2(108, 108);
            slot.Portrait = CreateImage(panel.transform, "Portrait", LoadSprite("Assets/Art/CatHeroes/Portraits/" + ids[index] + "Idle.png"), Color.white);
            slot.Portrait.rectTransform.anchoredPosition = new Vector2(-90, 8);
            slot.Portrait.rectTransform.sizeDelta = new Vector2(96, 96);
            slot.Portrait.preserveAspect = true;
            slot.NameText = CreateTmp(panel.transform, "Name", "英雄", Bold(), 20, new Vector2(40, 40), new Vector2(150, 28));
            slot.HpText = CreateTmp(panel.transform, "Hp", "0/0", Bold(), 18, new Vector2(70, 8), new Vector2(90, 24));
            var hpBg = CreateImage(panel.transform, "HpBg", UiWhiteSprite(), new Color(0.08f, 0.1f, 0.08f, 0.95f));
            hpBg.rectTransform.anchoredPosition = new Vector2(40, -28);
            hpBg.rectTransform.sizeDelta = new Vector2(160, 16);
            slot.HpFill = CreateImage(hpBg.transform, "Fill", UiWhiteSprite(), new Color(0.35f, 0.82f, 0.38f, 1f));
            Stretch(slot.HpFill.rectTransform);
            slot.HpFill.type = Image.Type.Filled;
            slot.HpFill.fillMethod = Image.FillMethod.Horizontal;
            slot.HpFillRect = slot.HpFill.rectTransform;
            slot.ShieldIcon = CreateImage(panel.transform, "ShieldIcon", LoadSprite("Assets/Art/CatHeroes/Icons/Ward.png"), Color.white);
            slot.ShieldIcon.rectTransform.anchoredPosition = new Vector2(120, 40);
            slot.ShieldIcon.rectTransform.sizeDelta = new Vector2(24, 24);
            slot.ShieldText = CreateTmp(panel.transform, "ShieldText", "0", Bold(), 16, new Vector2(120, 16), new Vector2(36, 22));
            slot.PassiveIcon = CreateImage(panel.transform, "PassiveIcon", LoadSprite("Assets/Art/CatHeroes/Icons/" + (index == 0 ? "Armor" : index == 1 ? "Harvest" : "Bless") + ".png"), Color.white);
            slot.PassiveIcon.rectTransform.anchoredPosition = new Vector2(-90, -48);
            slot.PassiveIcon.rectTransform.sizeDelta = new Vector2(24, 24);
            slot.DeathIcon = CreateImage(panel.transform, "DeathIcon", LoadSprite("Assets/Art/CatHeroes/Icons/Death.png"), Color.white);
            slot.DeathIcon.rectTransform.anchoredPosition = new Vector2(-50, -40);
            slot.DeathIcon.rectTransform.sizeDelta = new Vector2(28, 28);
            slot.DeathIcon.enabled = false;
            slot.TargetMark = CreateImage(panel.transform, "TargetMark", LoadSprite("Assets/Art/CatHeroes/Icons/Target.png"), Color.white);
            slot.TargetMark.rectTransform.anchoredPosition = new Vector2(-40, 48);
            slot.TargetMark.rectTransform.sizeDelta = new Vector2(28, 28);
            slot.TargetMark.enabled = false;
            slot.Highlight = CreateImage(panel.transform, "Highlight", UiWhiteSprite(), new Color(1f, 0.85f, 0.3f, 0.2f));
            Stretch(slot.Highlight.rectTransform);
            slot.Highlight.enabled = false;
            slot.SelectRing = CreateImage(panel.transform, "SelectRing", UiWhiteSprite(), new Color(1f, 0.85f, 0.25f, 0.35f));
            Stretch(slot.SelectRing.rectTransform);
            slot.SelectRing.enabled = false;
            return slot;
        }

        static Camera CreateCamera()
        {
            var go = new GameObject("Main Camera");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.backgroundColor = new Color(0.08f, 0.12f, 0.14f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            go.tag = "MainCamera";
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(0, 0, -10);
            return cam;
        }

        static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            var actions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            if (actions != null)
                module.actionsAsset = actions;
        }

        static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        static RectTransform CreateUi(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static TextMeshProUGUI CreateTmp(Transform parent, string name, string text, TMP_FontAsset font, int size, Vector2 pos, Vector2 dim)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = dim;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.font = font;
            tmp.fontSize = size;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }

        static Button CreateButton(Transform parent, string name, string label, Vector2 pos)
        {
            var img = CreateImage(parent, name, LoadSprite("Assets/Art/CatHeroes/Common/Btn.png"), new Color(0.95f, 0.78f, 0.28f, 1f));
            img.raycastTarget = true;
            img.type = Image.Type.Sliced;
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = new Vector2(220, 64);
            var btn = img.gameObject.AddComponent<Button>();
            var text = CreateTmp(img.transform, "Label", label, Bold(), 26, Vector2.zero, new Vector2(200, 50));
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.15f, 0.1f, 0.05f);
            return btn;
        }

        static Button CreateIconButton(Transform parent, string name, Sprite icon, Vector2 pos)
        {
            var img = CreateImage(parent, name, UiWhiteSprite(), new Color(0.12f, 0.13f, 0.15f, 0.9f));
            img.raycastTarget = true;
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = new Vector2(56, 56);
            var btn = img.gameObject.AddComponent<Button>();
            var pic = CreateImage(img.transform, "Icon", icon, Color.white);
            pic.rectTransform.sizeDelta = new Vector2(36, 36);
            pic.preserveAspect = true;
            return btn;
        }

        static GameObject CreatePanel(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var img = CreateImage(parent, name, LoadSprite("Assets/Art/CatHeroes/Common/Panel.png"), new Color(0.08f, 0.1f, 0.12f, 1f));
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = size;
            return img.gameObject;
        }

        static Slider CreateSlider(Transform parent, string name, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(280, 24);
            var slider = go.GetComponent<Slider>();
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = 0.7f;
            return slider;
        }

        static Toggle CreateToggle(Transform parent, string name, string label, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(280, 32);
            CreateTmp(go.transform, "Label", label, Medium(), 22, new Vector2(30, 0), new Vector2(200, 30));
            return go.GetComponent<Toggle>();
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void FitBackground(SpriteRenderer sr)
        {
            if (sr.sprite == null) return;
            float h = sr.sprite.bounds.size.y;
            float w = sr.sprite.bounds.size.x;
            float scale = Mathf.Max(19.2f / w, 10.8f / h);
            sr.transform.localScale = Vector3.one * scale;
        }

        static Sprite LoadSprite(string path) { return AssetDatabase.LoadAssetAtPath<Sprite>(path); }
        static TMP_FontAsset Medium() { return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontRoot + "/SourceHanSansCN-Medium SDF.asset"); }
        static TMP_FontAsset Bold() { return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontRoot + "/SourceHanSansCN-Bold SDF.asset"); }

        static Sprite UiWhiteSprite()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/CatHeroes/Common/Btn.png");
            return tex != null ? LoadSprite("Assets/Art/CatHeroes/Common/Btn.png") : null;
        }
    }
}
