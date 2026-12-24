using System.IO;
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
    public static class CatHeroesSetup
    {
        const string DataRoot = "Assets/ScriptableObjects/CatHeroes";
        const string FontRoot = "Assets/Art/Fonts";

        [MenuItem("Tools/Cat Heroes/Setup Project")]
        public static void SetupProject()
        {
            ImportTmp();
            ConfigureArt();
            GenerateDefaultData();
            CreateFonts();
            Debug.LogWarning("[Cat Heroes] Setup Project 不再重建场景，以免覆盖手调 Battle。");
            ConfigurePlayer();
            ValidateProject();
            Debug.Log("[Cat Heroes] Setup Project finished.");
        }

        [MenuItem("Tools/Cat Heroes/Generate Default Data")]
        public static void GenerateDefaultData()
        {
            Directory.CreateDirectory(DataRoot);
            var rules = BattleRuleset.CreateGddA();
            var visuals = new CharacterVisualData[3];
            string[] ids = { "War", "Rog", "Pri" };
            for (int i = 0; i < 3; i++)
            {
                visuals[i] = LoadOrCreate<CharacterVisualData>(DataRoot + "/" + ids[i] + "Visual.asset");
                visuals[i].Idle = LoadSprite("Assets/Art/CatHeroes/Portraits/" + ids[i] + "Idle.png");
                visuals[i].Action = LoadSprite("Assets/Art/CatHeroes/Portraits/" + ids[i] + "Action.png");
                visuals[i].Hurt = LoadSprite("Assets/Art/CatHeroes/Portraits/" + ids[i] + "Hurt.png");
                visuals[i].Danger = LoadSprite("Assets/Art/CatHeroes/Portraits/" + ids[i] + "Danger.png");
                visuals[i].Victory = LoadSprite("Assets/Art/CatHeroes/Portraits/" + ids[i] + "Victory.png");
                visuals[i].CutIn = LoadSprite("Assets/Art/CatHeroes/Cut/" + ids[i] + "Cut.png");
                EditorUtility.SetDirty(visuals[i]);
            }

            var heroes = new HeroData[3];
            for (int i = 0; i < 3; i++)
            {
                heroes[i] = LoadOrCreate<HeroData>(DataRoot + "/" + ids[i] + "Hero.asset");
                heroes[i].Id = rules.Heroes[i].Id;
                heroes[i].DisplayName = rules.Heroes[i].DisplayName;
                heroes[i].Role = rules.Heroes[i].Role;
                heroes[i].MaxHp = rules.Heroes[i].MaxHp;
                heroes[i].PassiveValue = rules.Heroes[i].PassiveValue;
                heroes[i].PassiveText = rules.Heroes[i].PassiveText;
                heroes[i].Visual = visuals[i];
                EditorUtility.SetDirty(heroes[i]);
            }

            var boss = LoadOrCreate<BossData>(DataRoot + "/RatKing.asset");
            boss.DisplayName = rules.Boss.DisplayName;
            boss.Element = rules.Boss.Element;
            boss.MaxHp = rules.Boss.MaxHp;
            boss.ShieldCap = rules.Boss.ShieldCap;
            boss.BasicDamage = rules.Boss.BasicDamage;
            boss.HeavyDamage = rules.Boss.HeavyDamage;
            boss.ChargeShield = rules.Boss.ChargeShield;
            boss.ChargeBonus = rules.Boss.ChargeBonus;
            boss.Cycle = rules.Boss.Cycle;
            boss.Idle = LoadSprite("Assets/Art/CatHeroes/Boss/RatIdle.png");
            boss.Basic = LoadSprite("Assets/Art/CatHeroes/Boss/RatBasic.png");
            boss.Charge = LoadSprite("Assets/Art/CatHeroes/Boss/RatCharge.png");
            boss.Heavy = LoadSprite("Assets/Art/CatHeroes/Boss/RatHeavy.png");
            boss.Hurt = LoadSprite("Assets/Art/CatHeroes/Boss/RatHurt.png");
            EditorUtility.SetDirty(boss);

            var cards = new CardData[rules.Cards.Length];
            for (int i = 0; i < rules.Cards.Length; i++)
            {
                var src = rules.Cards[i];
                var pres = LoadOrCreate<CardPresentationData>(DataRoot + "/" + src.Id + "Art.asset");
                pres.Illustration = LoadSprite("Assets/Art/CatHeroes/Cards/" + src.Id + ".png");
                EditorUtility.SetDirty(pres);
                cards[i] = LoadOrCreate<CardData>(DataRoot + "/" + src.Id + ".asset");
                cards[i].Id = src.Id;
                cards[i].DisplayName = src.DisplayName;
                cards[i].Owner = src.Owner;
                cards[i].TeamCard = src.TeamCard;
                cards[i].Element = src.Element;
                cards[i].Cost = src.Cost;
                cards[i].Count = src.Count;
                cards[i].Value = src.Value;
                cards[i].Target = src.Target;
                cards[i].Effect = src.Effect;
                cards[i].CountsAsAttack = src.CountsAsAttack;
                cards[i].ApplyBurn = src.ApplyBurn;
                cards[i].DrawAfter = src.DrawAfter;
                cards[i].CleanseBurn = src.CleanseBurn;
                cards[i].Description = src.Description;
                cards[i].Presentation = pres;
                EditorUtility.SetDirty(cards[i]);
            }

            var deck = LoadOrCreate<DeckData>(DataRoot + "/StarterDeck.asset");
            deck.Cards = cards;
            EditorUtility.SetDirty(deck);

            var profile = LoadOrCreate<BalanceProfile>(DataRoot + "/Baseline.asset");
            profile.Id = "Baseline";
            profile.Notes = "GDD v0.11 方案 A";
            EditorUtility.SetDirty(profile);

            var config = LoadOrCreate<BattleConfig>(DataRoot + "/BattleConfig.asset");
            config.Seed = 27;
            config.Heroes = heroes;
            config.Boss = boss;
            config.Deck = deck;
            config.Profile = profile;
            config.Background = LoadSprite("Assets/Art/CatHeroes/Backgrounds/Castle.png");
            config.DivineFx = LoadSprite("Assets/Art/CatHeroes/FX/Divine.png");
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Cat Heroes/Configure Art Assets")]
        public static void ConfigureArt()
        {
            SetMax("Assets/Art/CatHeroes/Boss/RatIdle.png", 4096);
            SetMax("Assets/Art/CatHeroes/Boss/RatBasic.png", 4096);
            SetMax("Assets/Art/CatHeroes/Boss/RatCharge.png", 4096);
            SetMax("Assets/Art/CatHeroes/Boss/RatHeavy.png", 2048);
            SetMax("Assets/Art/CatHeroes/Boss/RatHurt.png", 2048);
            SetMax("Assets/Art/CatHeroes/Backgrounds/Castle.png", 4096);
        }

        [MenuItem("Tools/Cat Heroes/Build Scenes")]
        public static void BuildScenes()
        {
            GenerateDefaultData();
            CreateFonts();
            Debug.LogError("[Cat Heroes] Build Scenes 已禁用，避免覆盖手调 Battle 场景。");
            return;
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Battle.unity", true)
            };
        }

        [MenuItem("Tools/Cat Heroes/Validate Project")]
        public static void ValidateProject()
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleConfig>(DataRoot + "/BattleConfig.asset");
            if (config == null) Debug.LogError("Missing BattleConfig");
            else
            {
                if (config.Heroes == null || config.Heroes.Length != 3) Debug.LogError("Heroes missing");
                if (config.Boss == null) Debug.LogError("Boss missing");
                if (config.Deck == null || config.Deck.Cards == null || config.Deck.Cards.Length != 10) Debug.LogError("Deck missing");
            }
            if (!File.Exists("Assets/Scenes/MainMenu.unity")) Debug.LogError("MainMenu missing");
            if (!File.Exists("Assets/Scenes/Battle.unity")) Debug.LogError("Battle missing");
        }

        [MenuItem("Tools/Cat Heroes/Open Data Editor")]
        public static void OpenDataEditor()
        {
            CatHeroesDataEditor.Open();
        }

        [MenuItem("Tools/Cat Heroes/Run Battle Tests")]
        public static void RunBattleTests()
        {
            UnityEditor.TestTools.TestRunner.Api.TestRunnerApi api = ScriptableObject.CreateInstance<UnityEditor.TestTools.TestRunner.Api.TestRunnerApi>();
            api.Execute(new UnityEditor.TestTools.TestRunner.Api.ExecutionSettings(new UnityEditor.TestTools.TestRunner.Api.Filter
            {
                testMode = UnityEditor.TestTools.TestRunner.Api.TestMode.EditMode
            }));
        }

        [MenuItem("Tools/Cat Heroes/Build WebGL")]
        public static void BuildWebGL()
        {
            Directory.CreateDirectory("Builds/WebGL");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Battle.unity" },
                locationPathName = "Builds/WebGL",
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Cat Heroes] WebGL build " + report.summary.result);
        }

        static void ImportTmp()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
                TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();
            if (TMP_Settings.instance == null)
                Debug.LogWarning("[Cat Heroes] TMP Settings 尚未就绪，字体创建将在下次 Setup 重试。");
        }

        static void CreateFonts()
        {
            Directory.CreateDirectory(FontRoot);
            CreateFontAsset(FontRoot + "/SourceHanSansCN-Medium.otf", FontRoot + "/SourceHanSansCN-Medium SDF.asset", 42);
            CreateFontAsset(FontRoot + "/SourceHanSansCN-Bold.otf", FontRoot + "/SourceHanSansCN-Bold SDF.asset", 42);
        }

        static void CreateFontAsset(string fontPath, string assetPath, int sampling)
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null)
                return;
            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null)
            {
                Debug.LogError("Missing font " + fontPath);
                return;
            }
            if (TMP_Settings.instance == null)
            {
                Debug.LogError("TMP Settings missing, skip font " + fontPath);
                return;
            }
            var asset = TMP_FontAsset.CreateFontAsset(font, sampling, 5, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic);
            AssetDatabase.CreateAsset(asset, assetPath);
            if (asset.material != null)
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            if (asset.atlasTextures != null)
            {
                foreach (var tex in asset.atlasTextures)
                {
                    if (tex != null)
                        AssetDatabase.AddObjectToAsset(tex, asset);
                }
            }
            asset.TryAddCharacters(CollectCharset(), out _);
            asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
        }

        static string CollectCharset()
        {
            return "猫咪英雄三回合试炼开始规则设置继续结束胜利失败重开战刺客祭司机械鼠王回合能量手牌抽弃牌堆连击日志生命护盾燃烧嘲讽意图普攻蓄力重击物理火风水自然爪击铁尾防御火焰治愈呼噜水幕挑衅喵神降临伤害治疗清除转移目标每造成点获得指定友方当前最低存活额外总计剩余全部角色阵亡超时全员说明音乐效速度震动数字返回菜单确认取消选择目标不足合法等待出牌提交结算统计原因剩余造成承受0123456789×/-+%：，。、《》· ";
        }

        static void BuildMainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = CreateCamera();
            CreateEventSystem();
            var canvas = CreateCanvas("MenuCanvas");
            var safe = CreateUi("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            Stretch(safe);

            var bg = CreateImage(safe, "Background", LoadSprite("Assets/Art/CatHeroes/Backgrounds/Castle.png"), Color.white);
            Stretch(bg.rectTransform);
            bg.preserveAspect = false;

            var title = CreateTmp(safe, "Title", "猫咪英雄 · 三回合试炼", Bold(), 64, new Vector2(0, 220), new Vector2(900, 90));
            title.alignment = TextAlignmentOptions.Center;

            var start = CreateButton(safe, "StartButton", "开始游戏", new Vector2(0, 40));
            var rules = CreateButton(safe, "RulesButton", "规则说明", new Vector2(0, -40));
            var settings = CreateButton(safe, "SettingsButton", "设置", new Vector2(0, -120));

            var rulesPanel = CreatePanel(safe, "RulesPanel", new Vector2(0, 0), new Vector2(760, 420));
            CreateTmp(rulesPanel.transform, "RulesText",
                "三只猫共用一手牌与每回合 3 点能量。先看鼠王意图，再分配输出、护盾与治疗。\n火克风，水被风克。第 3 张起的伤害牌各 +5。最多 10 回合。",
                Medium(), 26, Vector2.zero, new Vector2(700, 360)).alignment = TextAlignmentOptions.TopLeft;

            var settingsPanel = CreatePanel(safe, "SettingsPanel", new Vector2(0, 0), new Vector2(520, 320));
            var music = CreateSlider(settingsPanel.transform, "Music", new Vector2(0, 60));
            var sfx = CreateSlider(settingsPanel.transform, "Sfx", new Vector2(0, 0));
            var shake = CreateToggle(settingsPanel.transform, "Shake", "屏幕震动", new Vector2(0, -60));
            var numbers = CreateToggle(settingsPanel.transform, "Numbers", "伤害数字", new Vector2(0, -110));

            var menu = canvas.gameObject.AddComponent<MainMenuController>();
            menu.Config = AssetDatabase.LoadAssetAtPath<BattleConfig>(DataRoot + "/BattleConfig.asset");
            menu.RulesPanel = rulesPanel;
            menu.SettingsPanel = settingsPanel;
            menu.MusicSlider = music;
            menu.SfxSlider = sfx;
            menu.ShakeToggle = shake;
            menu.NumbersToggle = numbers;
            start.onClick.AddListener(menu.StartGame);
            rules.onClick.AddListener(menu.ToggleRules);
            settings.onClick.AddListener(menu.ToggleSettings);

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
            boss.transform.position = new Vector3(2.6f, -1.35f, 0f);
            boss.transform.localScale = Vector3.one * 0.18f;

            var sessionGo = new GameObject("BattleSession");
            var session = sessionGo.AddComponent<BattleSession>();
            session.Config = AssetDatabase.LoadAssetAtPath<BattleConfig>(DataRoot + "/BattleConfig.asset");

            var stage = stageGo.AddComponent<BattleStage>();
            stage.Background = bg;
            stage.Boss = boss;
            stage.Config = session.Config;
            stage.Session = session;

            var canvas = CreateCanvas("BattleCanvas");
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

            hud.TurnText = CreateTmp(safe, "TurnText", "回合 1 / 10", Bold(), 28, new Vector2(-760, 480), new Vector2(240, 40));
            hud.BossName = CreateTmp(safe, "BossName", "机械鼠王", Bold(), 30, new Vector2(80, 490), new Vector2(360, 40));
            hud.BossHpText = CreateTmp(safe, "BossHpText", "200 / 200", Medium(), 22, new Vector2(80, 450), new Vector2(360, 32));
            var hpBg = CreateImage(safe, "BossHpBg", null, new Color(0.15f, 0.1f, 0.1f, 0.85f));
            hpBg.rectTransform.anchoredPosition = new Vector2(80, 420);
            hpBg.rectTransform.sizeDelta = new Vector2(420, 22);
            hud.BossHpFill = CreateImage(hpBg.transform, "Fill", null, new Color(0.85f, 0.25f, 0.22f, 1f));
            Stretch(hud.BossHpFill.rectTransform);
            hud.BossHpFill.type = Image.Type.Filled;
            hud.BossHpFill.fillMethod = Image.FillMethod.Horizontal;
            hud.IntentText = CreateTmp(safe, "IntentText", "普攻 30", Medium(), 22, new Vector2(80, 360), new Vector2(460, 80));
            hud.IntentText.alignment = TextAlignmentOptions.Center;

            hud.Heroes = new HeroHudSlot[3];
            for (int i = 0; i < 3; i++)
                hud.Heroes[i] = CreateHeroSlot(safe, i);

            var hand = CreateUi("HandRoot", safe);
            hand.anchorMin = new Vector2(0.5f, 0f);
            hand.anchorMax = new Vector2(0.5f, 0f);
            hand.pivot = new Vector2(0.5f, 0f);
            hand.anchoredPosition = new Vector2(80, 16);
            hand.sizeDelta = new Vector2(1100, 230);
            hud.HandRoot = hand;

            var drag = CreateUi("DragLayer", canvas.transform);
            Stretch(drag);
            hud.DragLayer = drag;

            hud.EnergyText = CreateTmp(safe, "EnergyText", "3 / 3", Bold(), 28, new Vector2(-820, -430), new Vector2(140, 40));
            hud.DrawText = CreateTmp(safe, "DrawText", "抽牌 8", Medium(), 20, new Vector2(-620, -470), new Vector2(360, 32));
            hud.ComboText = CreateTmp(safe, "ComboText", "连击 0 / 3", Medium(), 20, new Vector2(420, -470), new Vector2(280, 32));
            hud.HintText = CreateTmp(safe, "HintText", "", Medium(), 22, new Vector2(0, 80), new Vector2(500, 40));

            var end = CreateButton(safe, "EndTurn", "结束回合", new Vector2(760, -430));
            hud.EndTurnButton = end;
            var speed = CreateButton(safe, "Speed", "1×", new Vector2(760, 480));
            hud.SpeedButton = speed;
            hud.SpeedLabel = speed.GetComponentInChildren<TextMeshProUGUI>();
            var logBtn = CreateButton(safe, "LogButton", "日志", new Vector2(620, 480));
            logBtn.onClick.AddListener(hud.ToggleLog);

            var logPanel = CreatePanel(safe, "LogPanel", new Vector2(620, 80), new Vector2(420, 360));
            hud.LogPanel = logPanel;
            hud.LogText = CreateTmp(logPanel.transform, "LogText", "", Medium(), 18, Vector2.zero, new Vector2(390, 330));
            hud.LogText.alignment = TextAlignmentOptions.TopLeft;

            var result = CreatePanel(safe, "ResultPanel", Vector2.zero, new Vector2(520, 360));
            hud.ResultPanel = result;
            hud.ResultText = CreateTmp(result.transform, "ResultText", "", Bold(), 28, new Vector2(0, 40), new Vector2(460, 220));
            var restart = CreateButton(result.transform, "Restart", "重开", new Vector2(-110, -130));
            var menu = CreateButton(result.transform, "Menu", "主菜单", new Vector2(110, -130));
            restart.onClick.AddListener(hud.Restart);
            menu.onClick.AddListener(hud.BackToMenu);
            result.SetActive(false);

            var cutRoot = CreatePanel(safe, "CutRoot", Vector2.zero, new Vector2(1200, 520));
            var fx = canvas.gameObject.AddComponent<BattleFx>();
            fx.Session = session;
            fx.Config = session.Config;
            fx.BoldFont = Bold();
            fx.OverlayRoot = safe;
            fx.CutRoot = cutRoot;
            fx.CutWarrior = CreateImage(cutRoot.transform, "WarCut", LoadSprite("Assets/Art/CatHeroes/Cut/WarCut.png"), Color.white);
            fx.CutWarrior.rectTransform.anchoredPosition = new Vector2(-320, 0);
            fx.CutWarrior.rectTransform.sizeDelta = new Vector2(280, 420);
            fx.CutWarrior.preserveAspect = true;
            fx.CutAssassin = CreateImage(cutRoot.transform, "RogCut", LoadSprite("Assets/Art/CatHeroes/Cut/RogCut.png"), Color.white);
            fx.CutAssassin.rectTransform.sizeDelta = new Vector2(280, 420);
            fx.CutAssassin.preserveAspect = true;
            fx.CutPriest = CreateImage(cutRoot.transform, "PriCut", LoadSprite("Assets/Art/CatHeroes/Cut/PriCut.png"), Color.white);
            fx.CutPriest.rectTransform.anchoredPosition = new Vector2(320, 0);
            fx.CutPriest.rectTransform.sizeDelta = new Vector2(280, 420);
            fx.CutPriest.preserveAspect = true;
            cutRoot.SetActive(false);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Battle.unity");
        }

        static HeroHudSlot CreateHeroSlot(Transform parent, int index)
        {
            var panel = CreatePanel(parent, "Hero" + index, new Vector2(-780, 280 - index * 150), new Vector2(280, 130));
            var slot = panel.AddComponent<HeroHudSlot>();
            string[] ids = { "War", "Rog", "Pri" };
            slot.Portrait = CreateImage(panel.transform, "Portrait", LoadSprite("Assets/Art/CatHeroes/Portraits/" + ids[index] + "Idle.png"), Color.white);
            slot.Portrait.rectTransform.anchoredPosition = new Vector2(-80, 0);
            slot.Portrait.rectTransform.sizeDelta = new Vector2(100, 100);
            slot.Portrait.preserveAspect = true;
            slot.NameText = CreateTmp(panel.transform, "Name", "英雄", Bold(), 22, new Vector2(40, 30), new Vector2(150, 30));
            slot.HpText = CreateTmp(panel.transform, "Hp", "0/0", Medium(), 18, new Vector2(40, 0), new Vector2(150, 26));
            var hpBg = CreateImage(panel.transform, "HpBg", null, new Color(0.1f, 0.15f, 0.1f, 0.9f));
            hpBg.rectTransform.anchoredPosition = new Vector2(40, -32);
            hpBg.rectTransform.sizeDelta = new Vector2(150, 16);
            slot.HpFill = CreateImage(hpBg.transform, "Fill", null, new Color(0.35f, 0.8f, 0.4f, 1f));
            Stretch(slot.HpFill.rectTransform);
            slot.HpFill.type = Image.Type.Filled;
            slot.HpFill.fillMethod = Image.FillMethod.Horizontal;
            slot.Highlight = CreateImage(panel.transform, "Highlight", null, new Color(1f, 0.85f, 0.3f, 0.25f));
            Stretch(slot.Highlight.rectTransform);
            slot.Highlight.enabled = false;
            return slot;
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "CatBattle";
            PlayerSettings.productName = "猫咪英雄";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.catbattle.heroes");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.WebGL, "com.catbattle.heroes");
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.memorySize = 256;
            QualitySettings.SetQualityLevel(3, true);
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
            else
                module.AssignDefaultActions();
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
            var text = CreateTmp(img.transform, "Label", label, Bold(), 28, Vector2.zero, new Vector2(200, 50));
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.15f, 0.1f, 0.05f);
            return btn;
        }

        static GameObject CreatePanel(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var img = CreateImage(parent, name, LoadSprite("Assets/Art/CatHeroes/Common/Panel.png"), new Color(0.08f, 0.1f, 0.12f, 0.92f));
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

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static TMP_FontAsset Medium()
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontRoot + "/SourceHanSansCN-Medium SDF.asset");
        }

        static TMP_FontAsset Bold()
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontRoot + "/SourceHanSansCN-Bold SDF.asset");
        }

        static void SetMax(string path, int size)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.maxTextureSize = size;
            var def = importer.GetDefaultPlatformTextureSettings();
            def.maxTextureSize = size;
            importer.SetPlatformTextureSettings(def);
            foreach (var target in new[] { "Standalone", "WebGL" })
            {
                var ps = importer.GetPlatformTextureSettings(target);
                ps.overridden = true;
                ps.maxTextureSize = size;
                importer.SetPlatformTextureSettings(ps);
            }
            importer.SaveAndReimport();
        }
    }
}
