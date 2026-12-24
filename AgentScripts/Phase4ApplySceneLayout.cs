using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Phase4ApplySceneLayout
{
    public static string Run()
    {
        if (EditorApplication.isPlaying)
            return "refuse: stop play mode first";

        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Battle")
            return "refuse: active scene is " + scene.name;

        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null)
            return "missing BattleHud";

        hud.ApplyPhase4Layout();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return DumpStage() + " saved=" + scene.path;
    }

    static string DumpStage()
    {
        var stage = GameObject.Find("Stage");
        if (stage == null) return "Stage missing";
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < stage.transform.childCount; i++)
        {
            var t = stage.transform.GetChild(i);
            sb.Append(t.name)
              .Append(" pos=").Append(t.localPosition.ToString("F4"))
              .Append(" scale=").Append(t.localScale.ToString("F4"))
              .Append('\n');
        }
        return sb.ToString();
    }
}
