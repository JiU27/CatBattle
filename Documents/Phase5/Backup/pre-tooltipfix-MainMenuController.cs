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
            }
            else
            {
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }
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
            foreach (var name in names)
            {
                var go = GameObject.Find(name);
                if (go != null) go.SetActive(on);
            }
        }
    }
}
