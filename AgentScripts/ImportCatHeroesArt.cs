using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class ImportCatHeroesArt
{
    struct Spec
    {
        public string Path;
        public bool Alpha;
        public int MaxSize;
        public SpriteAlignment Alignment;
        public Vector2 Pivot;
        public Vector4 Border;
        public SpriteMeshType Mesh;
        public bool Sprite;
    }

    public static string All()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        var specs = BuildSpecs();
        int ok = 0;
        var missing = new List<string>();
        foreach (var spec in specs)
        {
            if (!System.IO.File.Exists(spec.Path))
            {
                missing.Add(spec.Path);
                continue;
            }

            ApplyImporter(spec);
            if (spec.Sprite)
                ApplySpriteMeta(spec);
            ok++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return "imported=" + ok + " missing=" + missing.Count + (missing.Count > 0 ? " [" + string.Join(", ", missing) + "]" : "");
    }

    static List<Spec> BuildSpecs()
    {
        var list = new List<Spec>();
        string root = "Assets/Art/CatHeroes";

        foreach (var id in new[] { "W01", "W02", "W03", "X-A", "A01", "A02", "P01", "P02", "P03", "T01" })
            list.Add(SpriteSpec(root + "/Cards/" + id + ".png", false, 1024, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), Vector4.zero, SpriteMeshType.FullRect));

        foreach (var id in new[]
        {
            "WarIdle", "WarAction", "WarHurt", "WarDanger", "WarVictory",
            "RogIdle", "RogAction", "RogHurt", "RogDanger", "RogVictory",
            "PriIdle", "PriAction", "PriHurt", "PriDanger", "PriVictory"
        })
            list.Add(SpriteSpec(root + "/Portraits/" + id + ".png", true, 512, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), Vector4.zero, SpriteMeshType.Tight));

        foreach (var id in new[] { "WarCut", "RogCut", "PriCut" })
            list.Add(SpriteSpec(root + "/Cut/" + id + ".png", true, 2048, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f), Vector4.zero, SpriteMeshType.Tight));

        foreach (var id in new[] { "RatIdle", "RatBasic", "RatCharge" })
            list.Add(SpriteSpec(root + "/Boss/" + id + ".png", true, 4096, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f), Vector4.zero, SpriteMeshType.Tight));

        list.Add(SpriteSpec(root + "/Backgrounds/Castle.png", false, 4096, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), Vector4.zero, SpriteMeshType.FullRect));

        foreach (var id in new[]
        {
            "Armor", "Harvest", "Bless", "Ward", "Burn", "Taunt", "Death", "Hit", "Power",
            "Smash", "Wind", "Target", "Energy", "Deck", "Discard", "Log", "Cog"
        })
            list.Add(SpriteSpec(root + "/Icons/" + id + ".png", true, 256, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), Vector4.zero, SpriteMeshType.Tight));

        list.Add(SpriteSpec(root + "/Common/Panel.png", true, 128, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), new Vector4(22, 22, 22, 22), SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/Common/Frame.png", true, 128, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), new Vector4(22, 22, 22, 22), SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/Common/Btn.png", true, 128, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), new Vector4(16, 16, 16, 16), SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/Common/Tip.png", true, 128, SpriteAlignment.Custom, new Vector2(0.26f, 0.5f), Vector4.zero, SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/Common/Seal.png", true, 128, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), Vector4.zero, SpriteMeshType.FullRect));

        list.Add(SpriteSpec(root + "/FX/Slash.png", true, 512, SpriteAlignment.Center, new Vector2(0.50f, 0.50f), Vector4.zero, SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/FX/Flare.png", true, 512, SpriteAlignment.Custom, new Vector2(0.34f, 0.06f), Vector4.zero, SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/FX/Drop.png", true, 512, SpriteAlignment.Custom, new Vector2(0.50f, 0.19f), Vector4.zero, SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/FX/Leaf.png", true, 512, SpriteAlignment.Center, new Vector2(0.50f, 0.50f), Vector4.zero, SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/FX/Steam.png", true, 512, SpriteAlignment.Custom, new Vector2(0.44f, 0.06f), Vector4.zero, SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/FX/Spark.png", true, 512, SpriteAlignment.Center, new Vector2(0.50f, 0.50f), Vector4.zero, SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/FX/Halo.png", true, 512, SpriteAlignment.Center, new Vector2(0.50f, 0.50f), Vector4.zero, SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/FX/Dust.png", true, 512, SpriteAlignment.Custom, new Vector2(0.50f, 0.28f), Vector4.zero, SpriteMeshType.FullRect));
        list.Add(SpriteSpec(root + "/FX/Divine.png", true, 512, SpriteAlignment.Center, new Vector2(0.50f, 0.50f), Vector4.zero, SpriteMeshType.FullRect));

        foreach (var id in new[]
        {
            "Castle-early-1672x941", "RatCharge-v2", "KeyArt",
            "Sheet-Portraits", "Sheet-Cards", "Sheet-Icons", "Sheet-CommonUI", "Sheet-FX"
        })
            list.Add(new Spec
            {
                Path = root + "/Reference/" + id + ".png",
                Alpha = true,
                MaxSize = 2048,
                Sprite = false
            });

        return list;
    }

    static Spec SpriteSpec(string path, bool alpha, int maxSize, SpriteAlignment alignment, Vector2 pivot, Vector4 border, SpriteMeshType mesh)
    {
        return new Spec
        {
            Path = path,
            Alpha = alpha,
            MaxSize = maxSize,
            Alignment = alignment,
            Pivot = pivot,
            Border = border,
            Mesh = mesh,
            Sprite = true
        };
    }

    static void ApplyImporter(Spec spec)
    {
        var importer = AssetImporter.GetAtPath(spec.Path) as TextureImporter;
        if (importer == null)
            throw new System.Exception("Missing TextureImporter: " + spec.Path);

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = spec.Sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spriteMeshType = spec.Mesh;
        settings.spriteAlignment = (int)spec.Alignment;
        settings.spritePivot = spec.Pivot;
        settings.spriteBorder = spec.Border;
        settings.spritePixelsPerUnit = 100;
        settings.mipmapEnabled = false;
        settings.wrapMode = TextureWrapMode.Clamp;
        settings.filterMode = FilterMode.Bilinear;
        settings.npotScale = TextureImporterNPOTScale.None;
        settings.alphaIsTransparency = spec.Alpha;
        settings.sRGBTexture = true;
        settings.readable = false;
        importer.SetTextureSettings(settings);
        importer.textureType = settings.textureType;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.spritePivot = spec.Pivot;
        importer.spriteBorder = spec.Border;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = spec.Alpha;
        importer.maxTextureSize = spec.MaxSize;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    static void ApplySpriteMeta(Spec spec)
    {
        var importer = AssetImporter.GetAtPath(spec.Path);
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null)
            throw new System.Exception("No sprite data provider: " + spec.Path);

        dataProvider.InitSpriteEditorDataProvider();
        var editCapability = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
        if (editCapability == null)
            throw new System.Exception("Edit capability not supported: " + spec.Path);

        var capability = editCapability.GetEditCapability();
        if (!capability.HasCapability(EEditCapability.EditPivot) || !capability.HasCapability(EEditCapability.EditBorder))
            throw new System.Exception("Pivot/border edit not supported: " + spec.Path);

        var rects = dataProvider.GetSpriteRects();
        if (rects == null || rects.Length == 0)
            throw new System.Exception("No sprite rects: " + spec.Path);

        for (int i = 0; i < rects.Length; i++)
        {
            rects[i].alignment = spec.Alignment;
            rects[i].pivot = spec.Pivot;
            rects[i].border = spec.Border;
        }

        dataProvider.SetSpriteRects(rects);
        dataProvider.Apply();
        importer.SaveAndReimport();
    }
}
