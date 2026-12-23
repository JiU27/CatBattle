using UnityEditor;

public static class DeleteBrokenCatHeroesData
{
    public static string All()
    {
        int deleted = 0;
        foreach (var guid in AssetDatabase.FindAssets("", new[] { "Assets/ScriptableObjects/CatHeroes" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith(".asset") && AssetDatabase.DeleteAsset(path))
                deleted++;
        }
        AssetDatabase.Refresh();
        return "deleted=" + deleted;
    }
}
