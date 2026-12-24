using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatHeroes
{
    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        public AudioLibrary Library;
        public AudioSource MusicSource;
        public AudioSource SfxSource;
        public AudioSource UiSource;
        public AudioSource BossSource;

        readonly Dictionary<AudioEventId, float> _nextTime = new Dictionary<AudioEventId, float>();
        readonly HashSet<AudioEventId> _missing = new HashSet<AudioEventId>();
        bool _comboArmed;
        bool _unlocked;
        float _dealWindow;
        int _dealCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            Ensure();
        }

        public static AudioDirector Ensure()
        {
            if (Instance != null)
                return Instance;
            var existing = FindFirstObjectByType<AudioDirector>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }
            var go = new GameObject("AudioDirector");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AudioDirector>();
            Instance.BuildSources();
            Instance.LoadLibrary();
            return Instance;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildSources();
            LoadLibrary();
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureSingleListener();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        void Update()
        {
            ApplyVolumes();
            if (!_unlocked)
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                var touch = UnityEngine.InputSystem.Touchscreen.current;
                var keyboard = UnityEngine.InputSystem.Keyboard.current;
                if ((mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                    (touch != null && touch.primaryTouch.press.wasPressedThisFrame) ||
                    (keyboard != null && keyboard.anyKey.wasPressedThisFrame))
                    Unlock();
            }
            if (_dealWindow > 0f)
            {
                _dealWindow -= Time.unscaledDeltaTime;
                if (_dealWindow <= 0f)
                    _dealCount = 0;
            }
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureSingleListener();
            if (scene.name == "Battle")
                Play(AudioEventId.BattleBgm);
            else
                StopMusic(0.25f);
        }

        public void Unlock()
        {
            _unlocked = true;
            if (MusicSource != null && MusicSource.clip != null && !MusicSource.isPlaying && SceneManager.GetActiveScene().name == "Battle")
                MusicSource.Play();
        }

        public void Play(AudioEventId id)
        {
            if (Library == null)
                LoadLibrary();
            var binding = Library != null ? Library.Find(id) : null;
            if (binding == null || binding.Clip == null)
            {
                ReportMissing(id);
                return;
            }

            if (id == AudioEventId.CardDeal)
            {
                if (_dealCount >= 3)
                    return;
                _dealCount++;
                _dealWindow = 0.18f;
            }

            float now = Time.unscaledTime;
            float ready;
            if (_nextTime.TryGetValue(id, out ready) && now < ready)
                return;
            _nextTime[id] = now + Mathf.Max(0.01f, binding.Cooldown);

            if (binding.IsMusic || id == AudioEventId.BattleBgm)
            {
                PlayMusic(binding);
                return;
            }

            var src = IsUi(id) ? UiSource : SfxSource;
            if (src == null)
                return;
            src.pitch = 1f;
            src.PlayOneShot(binding.Clip, Mathf.Clamp01(binding.Volume) * GameSession.SfxVolume);
        }

        public float PlayBoss(AudioEventId id, float pitch)
        {
            if (Library == null)
                LoadLibrary();
            var binding = Library != null ? Library.Find(id) : null;
            if (BossSource == null)
                BuildSources();
            if (binding == null || binding.Clip == null || BossSource == null)
            {
                ReportMissing(id);
                return 0f;
            }
            BossSource.Stop();
            BossSource.clip = binding.Clip;
            BossSource.pitch = Mathf.Max(0.5f, pitch);
            BossSource.loop = false;
            BossSource.volume = Mathf.Clamp01(binding.Volume) * GameSession.SfxVolume;
            BossSource.mute = GameSession.SfxVolume <= 0.001f;
            if (_unlocked || Application.isEditor)
                BossSource.Play();
            return binding.Clip.length / BossSource.pitch;
        }

        public void StopBoss()
        {
            if (BossSource != null)
                BossSource.Stop();
        }

        public void PlayCard(CardDef card)
        {
            if (card == null) return;
            if (card.Id == "W01") Play(AudioEventId.ClawWarrior);
            else if (card.Id == "A01") Play(AudioEventId.ClawAssassin);
            else if (card.Id == "W03") Play(AudioEventId.FlameClaw);
            else if (card.Id == "A02") Play(AudioEventId.WindBlade);
            else if (card.Id == "P01") Play(AudioEventId.WaterClaw);
            else if (card.Id == "W02") Play(AudioEventId.IronTail);
            else if (card.Id == "P02") Play(AudioEventId.WaterCurtain);
            else if (card.Id == "X-A") Play(AudioEventId.Taunt);
            else if (card.Id == "P03") Play(AudioEventId.Heal);
            else if (card.Id == "T01") Play(AudioEventId.TeamSummon);
        }

        public void NotifyCombo(int queuedOrResolved)
        {
            if (queuedOrResolved >= 2)
            {
                if (!_comboArmed)
                {
                    _comboArmed = true;
                    Play(AudioEventId.ComboReady);
                }
            }
            else
                _comboArmed = false;
        }

        public void StopMusic(float fade)
        {
            if (MusicSource == null)
                return;
            MusicSource.Stop();
            MusicSource.clip = null;
        }

        public void ClearBattle()
        {
            _comboArmed = false;
            _dealCount = 0;
            if (SfxSource != null) SfxSource.Stop();
            if (UiSource != null) UiSource.Stop();
            StopBoss();
        }

        public int MissingCount { get { return _missing.Count; } }

        void PlayMusic(AudioEventBinding binding)
        {
            if (MusicSource == null)
                return;
            if (MusicSource.clip == binding.Clip && MusicSource.isPlaying)
                return;
            MusicSource.clip = binding.Clip;
            MusicSource.loop = true;
            MusicSource.pitch = 1f;
            MusicSource.volume = Mathf.Clamp01(binding.Volume) * GameSession.MusicVolume;
            if (_unlocked || Application.isEditor)
                MusicSource.Play();
        }

        void ApplyVolumes()
        {
            if (MusicSource != null)
            {
                var binding = Library != null ? Library.Find(AudioEventId.BattleBgm) : null;
                float baseVol = binding != null ? binding.Volume : 1f;
                MusicSource.volume = baseVol * GameSession.MusicVolume;
                MusicSource.mute = GameSession.MusicVolume <= 0.001f;
            }
            if (SfxSource != null)
                SfxSource.mute = GameSession.SfxVolume <= 0.001f;
            if (UiSource != null)
                UiSource.mute = GameSession.SfxVolume <= 0.001f;
            if (BossSource != null)
                BossSource.mute = GameSession.SfxVolume <= 0.001f;
        }

        void BuildSources()
        {
            if (MusicSource == null)
                MusicSource = CreateSource("Music", true);
            if (SfxSource == null)
                SfxSource = CreateSource("Sfx", false);
            if (UiSource == null)
                UiSource = CreateSource("Ui", false);
            if (BossSource == null)
                BossSource = CreateSource("Boss", false);
        }

        AudioSource CreateSource(string name, bool music)
        {
            var child = transform.Find(name);
            var go = child != null ? child.gameObject : new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.GetComponent<AudioSource>();
            if (src == null) src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = music;
            src.spatialBlend = 0f;
            src.dopplerLevel = 0f;
            return src;
        }

        void LoadLibrary()
        {
            if (Library != null)
                return;
            Library = Resources.Load<AudioLibrary>("CatHeroes/AudioLibrary");
        }

        void ReportMissing(AudioEventId id)
        {
            if (_missing.Add(id))
                Debug.Log("[CatHeroes Audio] 缺少音频：" + id);
        }

        static bool IsUi(AudioEventId id)
        {
            return id == AudioEventId.UiHover || id == AudioEventId.UiConfirm || id == AudioEventId.UiClose ||
                   id == AudioEventId.UiDeny || id == AudioEventId.CardDeal || id == AudioEventId.CardSelect ||
                   id == AudioEventId.CardSubmit || id == AudioEventId.CardShuffle || id == AudioEventId.TurnEnd ||
                   id == AudioEventId.ComboReady;
        }

        static void EnsureSingleListener()
        {
            var listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            bool kept = false;
            for (int i = 0; i < listeners.Length; i++)
            {
                if (!kept && listeners[i].enabled)
                {
                    kept = true;
                    continue;
                }
                if (listeners[i].gameObject.scene.name == "DontDestroyOnLoad")
                    continue;
                listeners[i].enabled = !kept;
                if (listeners[i].enabled)
                    kept = true;
            }
        }
    }
}
