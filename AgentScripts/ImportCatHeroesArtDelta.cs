using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class ImportCatHeroesArtDelta
{
    public static string All()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        ApplyBoss("Assets/Art/CatHeroes/Boss/RatHeavy.png");
        ApplyBoss("Assets/Art/CatHeroes/Boss/RatHurt.png");
        ApplySprite("Assets/Art/CatHeroes/Reference/Combo/ComboTrio.png", true, 2048, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        ApplySprite("Assets/Art/CatHeroes/Reference/Combo/WarPanel.png", true, 2048, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        ApplySprite("Assets/Art/CatHeroes/Reference/Combo/RogPanel.png", true, 2048, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        ApplySprite("Assets/Art/CatHeroes/Reference/Combo/PriPanel.png", true, 2048, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        ApplySprite("Assets/Art/CatHeroes/Reference/BattleMockup.png", false, 2048, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        ApplyFont("Assets/Art/CatHeroes/Fonts/SourceHanSansCN-Bold.otf");
        ApplyFont("Assets/Art/CatHeroes/Fonts/SourceHanSansCN-Medium.otf");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        var heavy = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/CatHeroes/Boss/RatHeavy.png");
        var hurt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/CatHeroes/Boss/RatHurt.png");
        var bold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/CatHeroes/Fonts/SourceHanSansCN-Bold.otf");
        var medium = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/CatHeroes/Fonts/SourceHanSansCN-Medium.otf");
        return "heavy=" + (heavy != null) + " hurt=" + (hurt != null) + " bold=" + (bold != null) + " medium=" + (medium != null);
    }

    static void ApplyBoss(string path)
    {
        ApplySprite(path, true, 2048, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f));
    }

    static void ApplySprite(string path, bool alpha, int maxSize, SpriteAlignment alignment, Vector2 pivot)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            throw new System.Exception("Missing TextureImporter: " + path);

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Sprite;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spriteMeshType = SpriteMeshType.Tight;
        settings.spriteAlignment = (int)alignment;
        settings.spritePivot = pivot;
        settings.spritePixelsPerUnit = 100;
        settings.mipmapEnabled = false;
        settings.wrapMode = TextureWrapMode.Clamp;
        settings.filterMode = FilterMode.Bilinear;
        settings.npotScale = TextureImporterNPOTScale.None;
        settings.alphaIsTransparency = alpha;
        importer.SetTextureSettings(settings);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.spritePivot = pivot;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = alpha;
        importer.maxTextureSize = maxSize;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null)
            throw new System.Exception("No sprite data provider: " + path);
        dataProvider.InitSpriteEditorDataProvider();
        var editCapability = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
        if (editCapability == null)
            throw new System.Exception("Edit capability not supported: " + path);
        var capability = editCapability.GetEditCapability();
        if (!capability.HasCapability(EEditCapability.EditPivot))
            throw new System.Exception("Pivot edit not supported: " + path);

        var rects = dataProvider.GetSpriteRects();
        for (int i = 0; i < rects.Length; i++)
        {
            rects[i].alignment = alignment;
            rects[i].pivot = pivot;
        }
        dataProvider.SetSpriteRects(rects);
        dataProvider.Apply();
        importer.SaveAndReimport();
    }

    static void ApplyFont(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
        if (importer == null)
            throw new System.Exception("Missing TrueTypeFontImporter: " + path);
        importer.fontTextureCase = FontTextureCase.Dynamic;
        importer.includeFontData = true;
        importer.SaveAndReimport();
    }
}
