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

        void Start()
        {
            GameSession.Config = Config;
            if (RulesPanel != null) RulesPanel.SetActive(false);
            if (SettingsPanel != null) SettingsPanel.SetActive(false);
            if (MusicSlider != null)
            {
                MusicSlider.value = GameSession.MusicVolume;
                MusicSlider.onValueChanged.AddListener(v => GameSession.MusicVolume = v);
            }
            if (SfxSlider != null)
            {
                SfxSlider.value = GameSession.SfxVolume;
                SfxSlider.onValueChanged.AddListener(v => GameSession.SfxVolume = v);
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
        }

        static void BindButton(string name, UnityEngine.Events.UnityAction action)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            var button = go.GetComponent<Button>();
            if (button == null) return;
            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
        }

        public void StartGame()
        {
            SceneManager.LoadScene("Battle");
        }

        public void ToggleRules()
        {
            if (RulesPanel != null)
                RulesPanel.SetActive(!RulesPanel.activeSelf);
        }

        public void ToggleSettings()
        {
            if (SettingsPanel != null)
                SettingsPanel.SetActive(!SettingsPanel.activeSelf);
        }
    }
}
