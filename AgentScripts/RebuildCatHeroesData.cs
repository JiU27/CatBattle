using UnityEditor;

public static class RebuildCatHeroesData
{
    public static string All()
    {
        var guids = AssetDatabase.FindAssets("", new[] { "Assets/ScriptableObjects/CatHeroes" });
        int deleted = 0;
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith(".asset") && AssetDatabase.DeleteAsset(path))
                deleted++;
        }
        AssetDatabase.Refresh();
        CatHeroes.Editor.CatHeroesSetup.GenerateDefaultData();
        CatHeroes.Editor.CatHeroesSetup.BuildScenes();
        var cfg = AssetDatabase.LoadAssetAtPath<CatHeroes.BattleConfig>("Assets/ScriptableObjects/CatHeroes/BattleConfig.asset");
        return "deleted=" + deleted + " config=" + (cfg != null) + " deck=" + (cfg != null && cfg.Deck != null && cfg.Deck.Cards != null ? cfg.Deck.Cards.Length : 0);
    }
}
