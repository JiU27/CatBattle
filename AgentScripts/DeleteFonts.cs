using UnityEditor;

public static class DeleteFonts
{
    public static string All()
    {
        AssetDatabase.DeleteAsset("Assets/Art/Fonts/SourceHanSansCN-Medium SDF.asset");
        AssetDatabase.DeleteAsset("Assets/Art/Fonts/SourceHanSansCN-Bold SDF.asset");
        AssetDatabase.Refresh();
        return "deleted";
    }
}
