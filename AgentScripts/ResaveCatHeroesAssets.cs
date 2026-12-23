using UnityEditor;
using UnityEngine;

public static class ResaveCatHeroesAssets
{
    public static string All()
    {
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/ScriptableObjects/CatHeroes" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var obj = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (obj == null) continue;
            EditorUtility.SetDirty(obj);
            n++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset("Assets/ScriptableObjects/CatHeroes/BattleConfig.asset", ImportAssetOptions.ForceUpdate);
        var cfg = AssetDatabase.LoadAssetAtPath<CatHeroes.BattleConfig>("Assets/ScriptableObjects/CatHeroes/BattleConfig.asset");
        return "saved=" + n + " config=" + (cfg != null) + " heroes=" + (cfg != null && cfg.Heroes != null ? cfg.Heroes.Length : 0);
    }
}
