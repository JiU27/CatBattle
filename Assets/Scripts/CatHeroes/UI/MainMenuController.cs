using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CatHeroes
{
    public sealed class MainMenuController : MonoBehaviour
    {
        public BattleConfig Config;
        public GameObject RulesPanel;
        public GameObject SettingsPanel;
        public Slider MusicSlider;
        public Slider SfxSlider;
        public Toggle ShakeToggle;
        public Toggle NumbersToggle;
        public UiModalStack Modals;

        int _menuW = -1;
        int _menuH = -1;
        bool _menuPortraitApplied;
        bool _menuCaptured;
        Vector2 _rulesPanelSize;
        Vector2 _rulesTextPos;
        Vector2 _rulesTextSize;
        float _rulesFont;
        Vector2 _rulesClosePos;
        Vector2 _rulesCloseSize;
        Vector2 _settingsPanelSize;
        Vector2 _settingsClosePos;
        Vector2 _settingsCloseSize;
        Vector2 _titleSize;
        float _titleFont;

        void Start()
        {
            GameSession.Config = Config;
            ApplyMenuViewport();
            AudioDirector.Ensure();
            AudioDirector.Ensure().StopMusic(0.1f);
            if (Modals == null)
                Modals = FindFirstObjectByType<UiModalStack>();
            if (RulesPanel != null) RulesPanel.SetActive(false);
            if (SettingsPanel != null) SettingsPanel.SetActive(false);
            if (MusicSlider != null)
            {
                MusicSlider.value = GameSession.MusicVolume;
                MusicSlider.onValueChanged.AddListener(v =>
                {
                    GameSession.MusicVolume = v;
                    AudioDirector.Ensure();
                });
            }
            if (SfxSlider != null)
            {
                SfxSlider.value = GameSession.SfxVolume;
                SfxSlider.onValueChanged.AddListener(v =>
                {
                    GameSession.SfxVolume = v;
                    if (v > 0.01f)
                        AudioDirector.Ensure().Play(AudioEventId.UiHover);
                });
            }
            if (ShakeToggle != null)
            {
                ShakeToggle.isOn = GameSession.ScreenShake;
                ShakeToggle.onValueChanged.AddListener(v => GameSession.ScreenShake = v);
            }
            if (NumbersToggle != null)
            {
                NumbersToggle.isOn = GameSession.DamageNumbers;
                NumbersToggle.onValueChanged.AddListener(v => GameSession.DamageNumbers = v);
            }
            BindButton("StartButton", StartGame);
            BindButton("RulesButton", ToggleRules);
            BindButton("SettingsButton", ToggleSettings);
            BindButton("RulesClose", CloseRules);
            BindButton("SettingsClose", CloseSettings);
        }

        void Update()
        {
            if (Screen.width != _menuW || Screen.height != _menuH)
                ApplyMenuViewport();
        }

        void ApplyMenuViewport()
        {
            _menuW = Screen.width;
            _menuH = Screen.height;
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) return;
            if (Screen.height > Screen.width + 8)
            {
                scaler.referenceResolution = new Vector2(390f, 844f);
                scaler.matchWidthOrHeight = 0f;
                Canvas.ForceUpdateCanvases();
                ApplyMenuPortrait();
            }
            else
            {
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                RestoreMenuLandscape();
            }
        }

        void CaptureMenuLandscape()
        {
            if (_menuCaptured)
                return;
            var rules = RulesPanel != null ? RulesPanel.transform as RectTransform : null;
            if (rules != null)
                _rulesPanelSize = rules.sizeDelta;
            var rulesText = FindMenuRt("RulesText");
            if (rulesText != null)
            {
                _rulesTextPos = rulesText.anchoredPosition;
                _rulesTextSize = rulesText.sizeDelta;
                var tmp = rulesText.GetComponent<TextMeshProUGUI>();
                _rulesFont = tmp != null ? tmp.fontSize : 26f;
            }
            var rulesClose = FindMenuRt("RulesClose");
            if (rulesClose != null)
            {
                _rulesClosePos = rulesClose.anchoredPosition;
                _rulesCloseSize = rulesClose.sizeDelta;
            }
            var settings = SettingsPanel != null ? SettingsPanel.transform as RectTransform : null;
            if (settings != null)
                _settingsPanelSize = settings.sizeDelta;
            var settingsClose = FindMenuRt("SettingsClose");
            if (settingsClose != null)
            {
                _settingsClosePos = settingsClose.anchoredPosition;
                _settingsCloseSize = settingsClose.sizeDelta;
            }
            var title = FindMenuRt("Title");
            if (title != null)
            {
                _titleSize = title.sizeDelta;
                var tmp = title.GetComponent<TextMeshProUGUI>();
                _titleFont = tmp != null ? tmp.fontSize : 64f;
            }
            _menuCaptured = true;
        }

        void ApplyMenuPortrait()
        {
            CaptureMenuLandscape();
            var canvas = FindFirstObjectByType<Canvas>();
            var canvasRt = canvas != null ? canvas.transform as RectTransform : null;
            float w = canvasRt != null && canvasRt.rect.width > 8f ? canvasRt.rect.width : 390f;
            float h = canvasRt != null && canvasRt.rect.height > 8f ? canvasRt.rect.height : 844f;
            var title = FindMenuRt("Title");
            if (title != null)
            {
                title.sizeDelta = new Vector2(Mathf.Max(240f, w - 16f), 80f);
                var tmp = title.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.fontSize = 28;
                    tmp.textWrappingMode = TextWrappingModes.Normal;
                    tmp.overflowMode = TextOverflowModes.Overflow;
                    tmp.alignment = TextAlignmentOptions.Center;
                }
            }
            FitMenuPanel(RulesPanel, w, h);
            FitMenuPanel(SettingsPanel, w, h);
            var rules = RulesPanel != null ? RulesPanel.transform as RectTransform : null;
            float pw = rules != null ? Mathf.Max(240f, rules.rect.width) : w - 32f;
            float ph = rules != null ? Mathf.Max(220f, rules.rect.height) : h - 160f;
            var rulesText = FindMenuRt("RulesText");
            if (rulesText != null)
            {
                rulesText.anchorMin = new Vector2(0.5f, 0.5f);
                rulesText.anchorMax = new Vector2(0.5f, 0.5f);
                rulesText.pivot = new Vector2(0.5f, 0.5f);
                rulesText.anchoredPosition = new Vector2(0f, 28f);
                rulesText.sizeDelta = new Vector2(pw - 36f, ph - 120f);
                var tmp = rulesText.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.fontSize = 20;
                    tmp.textWrappingMode = TextWrappingModes.Normal;
                    tmp.overflowMode = TextOverflowModes.Overflow;
                    tmp.alignment = TextAlignmentOptions.TopLeft;
                }
            }
            PlaceMenuButton("RulesClose", new Vector2(0f, -ph * 0.5f + 48f), new Vector2(Mathf.Min(220f, pw - 48f), 52f));
            var settings = SettingsPanel != null ? SettingsPanel.transform as RectTransform : null;
            float sh = settings != null ? Mathf.Max(220f, settings.rect.height) : h - 160f;
            float sw = settings != null ? Mathf.Max(240f, settings.rect.width) : w - 32f;
            PlaceMenuButton("SettingsClose", new Vector2(0f, -sh * 0.5f + 48f), new Vector2(Mathf.Min(220f, sw - 48f), 52f));
            _menuPortraitApplied = true;
        }

        void RestoreMenuLandscape()
        {
            if (!_menuPortraitApplied || !_menuCaptured)
                return;
            var rules = RulesPanel != null ? RulesPanel.transform as RectTransform : null;
            if (rules != null)
            {
                rules.anchorMin = new Vector2(0.5f, 0.5f);
                rules.anchorMax = new Vector2(0.5f, 0.5f);
                rules.pivot = new Vector2(0.5f, 0.5f);
                rules.anchoredPosition = Vector2.zero;
                rules.sizeDelta = _rulesPanelSize;
            }
            var rulesText = FindMenuRt("RulesText");
            if (rulesText != null)
            {
                rulesText.anchoredPosition = _rulesTextPos;
                rulesText.sizeDelta = _rulesTextSize;
                var tmp = rulesText.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                    tmp.fontSize = _rulesFont;
            }
            var rulesClose = FindMenuRt("RulesClose");
            if (rulesClose != null)
            {
                rulesClose.anchoredPosition = _rulesClosePos;
                rulesClose.sizeDelta = _rulesCloseSize;
            }
            var settings = SettingsPanel != null ? SettingsPanel.transform as RectTransform : null;
            if (settings != null)
            {
                settings.anchorMin = new Vector2(0.5f, 0.5f);
                settings.anchorMax = new Vector2(0.5f, 0.5f);
                settings.pivot = new Vector2(0.5f, 0.5f);
                settings.anchoredPosition = Vector2.zero;
                settings.sizeDelta = _settingsPanelSize;
            }
            var settingsClose = FindMenuRt("SettingsClose");
            if (settingsClose != null)
            {
                settingsClose.anchoredPosition = _settingsClosePos;
                settingsClose.sizeDelta = _settingsCloseSize;
            }
            var title = FindMenuRt("Title");
            if (title != null)
            {
                title.sizeDelta = _titleSize;
                var tmp = title.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                    tmp.fontSize = _titleFont;
            }
            _menuPortraitApplied = false;
        }

        static void FitMenuPanel(GameObject panel, float w, float h)
        {
            if (panel == null)
                return;
            var rt = panel.transform as RectTransform;
            if (rt == null)
                return;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(16f, 80f);
            rt.offsetMax = new Vector2(-16f, -80f);
        }

        static void PlaceMenuButton(string name, Vector2 pos, Vector2 size)
        {
            var rt = FindMenuRt(name);
            if (rt == null)
                return;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static RectTransform FindMenuRt(string name)
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
                return null;
            return FindMenuDeep(canvas.transform, name);
        }

        static RectTransform FindMenuDeep(Transform root, string name)
        {
            if (root == null)
                return null;
            if (root.name == name)
                return root as RectTransform;
            for (int i = 0; i < root.childCount; i++)
            {
                var hit = FindMenuDeep(root.GetChild(i), name);
                if (hit != null)
                    return hit;
            }
            return null;
        }

        void OnDestroy()
        {
            if (Modals != null)
                Modals.CloseAll();
        }

        static void BindButton(string name, UnityEngine.Events.UnityAction action)
        {
            var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var button in buttons)
            {
                if (button.gameObject.name != name) continue;
                button.onClick.RemoveListener(action);
                button.onClick.AddListener(action);
            }
        }

        public void StartGame()
        {
            SceneManager.LoadScene("Battle");
        }

        public void ToggleRules()
        {
            if (RulesPanel == null) return;
            if (RulesPanel.activeSelf) CloseRules();
            else
            {
                if (Modals != null) Modals.Open(RulesPanel);
                else RulesPanel.SetActive(true);
                ApplyMenuViewport();
                SetMenuButtons(false);
            }
        }

        public void ToggleSettings()
        {
            if (SettingsPanel == null) return;
            if (SettingsPanel.activeSelf) CloseSettings();
            else
            {
                if (Modals != null) Modals.Open(SettingsPanel);
                else SettingsPanel.SetActive(true);
                ApplyMenuViewport();
                SetMenuButtons(false);
            }
        }

        public void CloseRules()
        {
            if (Modals != null) Modals.Close(RulesPanel);
            else if (RulesPanel != null) RulesPanel.SetActive(false);
            SetMenuButtons(true);
        }

        public void CloseSettings()
        {
            if (Modals != null) Modals.Close(SettingsPanel);
            else if (SettingsPanel != null) SettingsPanel.SetActive(false);
            SetMenuButtons(true);
        }

        static void SetMenuButtons(bool on)
        {
            string[] names = { "StartButton", "RulesButton", "SettingsButton" };
            var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var button in buttons)
            {
                for (int i = 0; i < names.Length; i++)
                {
                    if (button.gameObject.name == names[i])
                        button.gameObject.SetActive(on);
                }
            }
        }
    }
}
