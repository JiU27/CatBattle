using UnityEditor;
using UnityEngine;

public static class RebuildFonts
{
    public static string All()
    {
        AssetDatabase.DeleteAsset("Assets/Art/Fonts/SourceHanSansCN-Medium SDF.asset");
        AssetDatabase.DeleteAsset("Assets/Art/Fonts/SourceHanSansCN-Bold SDF.asset");
        CatHeroes.Editor.CatHeroesSetup.SetupProject();
        var medium = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/SourceHanSansCN-Medium SDF.asset");
        var bold = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/SourceHanSansCN-Bold SDF.asset");
        return "medium=" + (medium != null) + " mat=" + (medium != null && medium.material != null) + " bold=" + (bold != null) + " bmat=" + (bold != null && bold.material != null);
    }
}
