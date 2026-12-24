using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Phase3InspectAudio
{
    public static string All()
    {
        var sb = new StringBuilder();
        var dir = "Assets/Audio/CatHeroes";
        var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { dir });
        sb.AppendLine("clipCount=" + guids.Length);
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            var settings = importer != null ? importer.defaultSampleSettings : default;
            sb.Append(Path.GetFileName(path));
            sb.Append(" guid=").Append(guid);
            if (clip != null)
            {
                sb.Append(" len=").Append(clip.length.ToString("0.###"));
                sb.Append(" ch=").Append(clip.channels);
                sb.Append(" hz=").Append(clip.frequency);
                sb.Append(" samples=").Append(clip.samples);
                sb.Append(" load=").Append(clip.loadType);
            }
            else
            {
                sb.Append(" CLIP_NULL");
            }
            if (importer != null)
            {
                sb.Append(" loadType=").Append(settings.loadType);
                sb.Append(" compress=").Append(settings.compressionFormat);
                sb.Append(" quality=").Append(settings.quality);
                sb.Append(" forceMono=").Append(importer.forceToMono);
                sb.Append(" spatial3D=").Append(importer.ambisonic ? "ambisonic" : "");
                var so = new SerializedObject(importer);
                var threeD = so.FindProperty("m_3D");
                if (threeD != null) sb.Append(" 3D=").Append(threeD.boolValue);
            }
            sb.AppendLine();
        }

        var stage = GameObject.Find("Stage");
        if (stage == null)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            sb.AppendLine("activeScene=" + scene.path);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Stage") { stage = root; break; }
            }
        }
        if (stage != null)
        {
            sb.AppendLine("Stage children:");
            for (int i = 0; i < stage.transform.childCount; i++)
            {
                var t = stage.transform.GetChild(i);
                var sr = t.GetComponent<SpriteRenderer>();
                sb.Append(i).Append(' ').Append(t.name)
                    .Append(" active=").Append(t.gameObject.activeSelf)
                    .Append(" pos=").Append(t.localPosition)
                    .Append(" scale=").Append(t.localScale)
                    .Append(" sprite=").Append(sr != null && sr.sprite != null ? sr.sprite.name : "none")
                    .Append(" order=").Append(sr != null ? sr.sortingOrder.ToString() : "-")
                    .AppendLine();
            }
        }
        else
        {
            sb.AppendLine("Stage not found in active scene");
        }

        return sb.ToString();
    }
}
