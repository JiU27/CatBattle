using System.IO;
using System.Text;
using CatHeroes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatHeroes.Editor
{
    public static class Phase3Setup
    {
        const string LibraryPath = "Assets/Resources/CatHeroes/AudioLibrary.asset";

        [MenuItem("Tools/Cat Heroes/Phase3 Bind")]
        public static void Bind()
        {
            ConfigureImporters();
            CreateLibrary();
            BindBattleScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Cat Heroes] Phase3 bind finished.");
        }

        [MenuItem("Tools/Cat Heroes/Audio Preview")]
        public static void PreviewMenu()
        {
            AudioPreviewWindow.Open();
        }

        public static void ConfigureImporters()
        {
            ConfigureClip("Assets/Audio/CatHeroes/背景音乐.wav", true);
            string[] sfx =
            {
                "喵神降临.wav","火焰爪.wav","猫祭祀水盾.wav","鼠王重击.wav","鼠王charge.wav","鼠王普攻.wav",
                "猫祭祀水爪.wav","挑衅.wav","风刃.wav","猫战士&刺客 爪机.wav","猫战士叠盾.wav","游戏失败.wav"
            };
            foreach (var name in sfx)
                ConfigureClip("Assets/Audio/CatHeroes/" + name, false);
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio/CatHeroes/UI", "Assets/Audio/CatHeroes/Cards" }))
                ConfigureClip(AssetDatabase.GUIDToAssetPath(guid), false);
        }

        static void ConfigureClip(string path, bool music)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) return;
            importer.forceToMono = false;
            importer.loadInBackground = music;
            var settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality = 0.7f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = settings;
            var so = new SerializedObject(importer);
            var threeD = so.FindProperty("m_3D");
            if (threeD != null)
            {
                threeD.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            importer.SaveAndReimport();
        }

        public static AudioLibrary CreateLibrary()
        {
            Directory.CreateDirectory("Assets/Resources/CatHeroes");
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            lib.Events = new[]
            {
                Bind(AudioEventId.UiHover, "Assets/Audio/CatHeroes/UI/hover.wav", 0.45f, 0.08f, false),
                Bind(AudioEventId.UiConfirm, "Assets/Audio/CatHeroes/UI/confirm.wav", 0.7f, 0.05f, false),
                Bind(AudioEventId.UiClose, "Assets/Audio/CatHeroes/UI/cancel.wav", 0.65f, 0.05f, false),
                Bind(AudioEventId.UiDeny, "Assets/Audio/CatHeroes/UI/error.wav", 0.7f, 0.08f, false),
                Bind(AudioEventId.CardDeal, "Assets/Audio/CatHeroes/Cards/cardSlide1.ogg", 0.7f, 0.04f, false),
                Bind(AudioEventId.CardSelect, "Assets/Audio/CatHeroes/Cards/cardFan1.ogg", 0.65f, 0.05f, false),
                Bind(AudioEventId.CardSubmit, "Assets/Audio/CatHeroes/Cards/cardPlace1.ogg", 0.75f, 0.05f, false),
                Bind(AudioEventId.CardShuffle, "Assets/Audio/CatHeroes/Cards/cardShuffle.ogg", 0.75f, 0.2f, false),
                Bind(AudioEventId.TurnEnd, "Assets/Audio/CatHeroes/UI/confirm.wav", 0.55f, 0.1f, false),
                Bind(AudioEventId.ComboReady, "Assets/Audio/CatHeroes/UI/notify.wav", 0.55f, 0.2f, false),
                Bind(AudioEventId.ClawWarrior, "Assets/Audio/CatHeroes/猫战士&刺客 爪机.wav", 0.9f, 0.04f, false),
                Bind(AudioEventId.ClawAssassin, "Assets/Audio/CatHeroes/猫战士&刺客 爪机.wav", 0.9f, 0.04f, false),
                Bind(AudioEventId.FlameClaw, "Assets/Audio/CatHeroes/火焰爪.wav", 0.9f, 0.05f, false),
                Bind(AudioEventId.WindBlade, "Assets/Audio/CatHeroes/风刃.wav", 0.85f, 0.05f, false),
                Bind(AudioEventId.WaterClaw, "Assets/Audio/CatHeroes/猫祭祀水爪.wav", 0.9f, 0.04f, false),
                Bind(AudioEventId.IronTail, "Assets/Audio/CatHeroes/猫战士叠盾.wav", 0.85f, 0.05f, false),
                Bind(AudioEventId.WaterCurtain, "Assets/Audio/CatHeroes/猫祭祀水盾.wav", 0.85f, 0.05f, false),
                Bind(AudioEventId.Taunt, "Assets/Audio/CatHeroes/挑衅.wav", 0.85f, 0.05f, false),
                Bind(AudioEventId.Heal, null, 0.8f, 0.05f, false),
                Bind(AudioEventId.Burn, null, 0.7f, 0.1f, false),
                Bind(AudioEventId.BossBasic, "Assets/Audio/CatHeroes/鼠王普攻.wav", 0.95f, 0.05f, false),
                Bind(AudioEventId.BossCharge, "Assets/Audio/CatHeroes/鼠王charge.wav", 0.9f, 0.2f, false),
                Bind(AudioEventId.BossHeavy, "Assets/Audio/CatHeroes/鼠王重击.wav", 1f, 0.05f, false),
                Bind(AudioEventId.BossHurt, null, 0.8f, 0.04f, false),
                Bind(AudioEventId.TeamSummon, "Assets/Audio/CatHeroes/喵神降临.wav", 0.95f, 0.4f, false),
                Bind(AudioEventId.TeamHit, "Assets/Audio/CatHeroes/猫战士&刺客 爪机.wav", 0.7f, 0.04f, false),
                Bind(AudioEventId.BattleBgm, "Assets/Audio/CatHeroes/背景音乐.wav", 0.7f, 0.1f, true),
                Bind(AudioEventId.Defeat, "Assets/Audio/CatHeroes/游戏失败.wav", 0.9f, 0.4f, false),
                Bind(AudioEventId.Victory, null, 0.9f, 0.4f, false)
            };
            EditorUtility.SetDirty(lib);
            return lib;
        }

        static AudioEventBinding Bind(AudioEventId id, string path, float volume, float cooldown, bool music)
        {
            return new AudioEventBinding
            {
                Event = id,
                Clip = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path),
                Volume = volume,
                Cooldown = cooldown,
                Loop = music,
                IsMusic = music
            };
        }

        public static string BindBattleScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/Battle.unity")
                scene = EditorSceneManager.OpenScene("Assets/Scenes/Battle.unity", OpenSceneMode.Single);

            var stage = Object.FindFirstObjectByType<BattleStage>();
            if (stage == null)
                return "missing BattleStage";

            var before = Snapshot(stage);
            stage.BindPoses();
            stage.Background = FindRenderer(stage.transform, "Background");
            stage.BossIdle = FindRenderer(stage.transform, "Boss-Idle");
            stage.BossCharge = FindRenderer(stage.transform, "Boss-Charge");
            stage.BossBasic = FindRenderer(stage.transform, "Boss-Basic");
            stage.BossHeavy = FindRenderer(stage.transform, "Boss-Heavy");
            stage.BossHurt = FindRenderer(stage.transform, "Boss-Hurt");
            stage.Boss = stage.BossIdle;
            EnsureShadow(stage);
            if (stage.BossIdle != null) stage.BossIdle.gameObject.SetActive(true);
            if (stage.BossCharge != null) stage.BossCharge.gameObject.SetActive(false);
            if (stage.BossBasic != null) stage.BossBasic.gameObject.SetActive(false);
            if (stage.BossHeavy != null) stage.BossHeavy.gameObject.SetActive(false);
            if (stage.BossHurt != null) stage.BossHurt.gameObject.SetActive(false);

            var hud = Object.FindFirstObjectByType<BattleHud>();
            if (hud != null)
            {
                hud.HitIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/CatHeroes/Icons/Hit.png");
                hud.PowerIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/CatHeroes/Icons/Power.png");
                hud.SmashIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/CatHeroes/Icons/Smash.png");
                EditorUtility.SetDirty(hud);
            }

            EditorUtility.SetDirty(stage);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            var after = Snapshot(stage);
            File.WriteAllText("Documents/Phase3/Backup/stage-before.txt", before);
            File.WriteAllText("Documents/Phase3/Backup/stage-after.txt", after);
            return before == after ? "stage transforms unchanged" : "STAGE TRANSFORM CHANGED\n" + after;
        }

        static void EnsureShadow(BattleStage stage)
        {
            var existing = stage.transform.Find("Boss-Shadow");
            GameObject go = existing != null ? existing.gameObject : new GameObject("Boss-Shadow");
            go.transform.SetParent(stage.transform, false);
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = -5;
            sr.color = new Color(0f, 0f, 0f, 0.25f);
            var bg = stage.transform.Find("Background");
            if (bg != null)
                go.transform.SetSiblingIndex(bg.GetSiblingIndex() + 1);
            stage.Shadow = sr;
            if (stage.BossIdle != null)
            {
                var b = stage.BossIdle.bounds;
                go.transform.position = new Vector3(b.center.x, b.min.y + 0.08f, 0f);
                float width = Mathf.Max(0.4f, b.size.x * 0.65f);
                go.transform.localScale = new Vector3(width, width * 0.15f, 1f);
            }
        }

        static SpriteRenderer FindRenderer(Transform root, string name)
        {
            var t = root.Find(name);
            return t != null ? t.GetComponent<SpriteRenderer>() : null;
        }

        static string Snapshot(BattleStage stage)
        {
            var sb = new StringBuilder();
            string[] names = { "Background", "Boss-Idle", "Boss-Charge", "Boss-Basic", "Boss-Heavy", "Boss-Hurt" };
            for (int i = 0; i < names.Length; i++)
            {
                var t = stage.transform.Find(names[i]);
                if (t == null)
                {
                    sb.AppendLine(names[i] + " MISSING");
                    continue;
                }
                var sr = t.GetComponent<SpriteRenderer>();
                sb.Append(i).Append(' ').Append(names[i])
                    .Append(" parent=").Append(t.parent != null ? t.parent.name : "")
                    .Append(" sibling=").Append(t.GetSiblingIndex())
                    .Append(" pos=").Append(t.localPosition.ToString("F4"))
                    .Append(" scale=").Append(t.localScale.ToString("F4"))
                    .Append(" active=").Append(t.gameObject.activeSelf)
                    .Append(" sprite=").Append(sr != null && sr.sprite != null ? sr.sprite.name : "none")
                    .Append(" order=").Append(sr != null ? sr.sortingOrder.ToString() : "-")
                    .AppendLine();
            }
            return sb.ToString();
        }
    }

    public sealed class AudioPreviewWindow : EditorWindow
    {
        public static void Open()
        {
            GetWindow<AudioPreviewWindow>("CatHeroes Audio");
        }

        void OnGUI()
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>("Assets/Resources/CatHeroes/AudioLibrary.asset");
            if (lib == null || lib.Events == null)
            {
                EditorGUILayout.HelpBox("先执行 Tools/Cat Heroes/Phase3 Bind", MessageType.Info);
                return;
            }
            foreach (var binding in lib.Events)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(binding.Event.ToString(), GUILayout.Width(140));
                EditorGUILayout.ObjectField(binding.Clip, typeof(AudioClip), false);
                if (GUILayout.Button("Play", GUILayout.Width(60)) && binding.Clip != null)
                    PlayClip(binding.Clip);
                EditorGUILayout.EndHorizontal();
            }
        }

        static void PlayClip(AudioClip clip)
        {
            var method = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
            if (method == null) return;
            var play = method.GetMethod("PlayPreviewClip", new[] { typeof(AudioClip), typeof(int), typeof(bool) });
            if (play != null)
                play.Invoke(null, new object[] { clip, 0, false });
        }
    }
}
