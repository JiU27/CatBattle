using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Phase4FixBossName
{
    public static string Run()
    {
        if (EditorApplication.isPlaying)
            return "refuse: stop play mode first";
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Battle")
            return "refuse: active scene is " + scene.name;
        var go = GameObject.Find("BossName");
        if (go == null)
            return "BossName missing";
        var rt = go.transform as RectTransform;
        var tmp = go.GetComponent<TextMeshProUGUI>();
        var before = rt.sizeDelta;
        rt.sizeDelta = new Vector2(before.x, 40f);
        if (tmp != null)
        {
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "BossName size " + before + " -> " + rt.sizeDelta + " saved=" + scene.path;
    }
}
