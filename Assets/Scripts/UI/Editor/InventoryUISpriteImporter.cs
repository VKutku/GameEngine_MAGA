using UnityEditor;
using UnityEngine;

public class InventoryUISpriteImporter : AssetPostprocessor
{
    private static readonly (string path, Vector4 border)[] Sprites =
    {
        ("Assets/Resources/UI/UI_InventoryFrame.png", new Vector4(18f, 18f, 18f, 18f)),
        ("Assets/Resources/UI/UI_SlotHole.png", new Vector4(6f, 6f, 6f, 6f)),
        ("Assets/Resources/UI/UI_SlotHover.png", new Vector4(9f, 9f, 9f, 9f)),
        ("Assets/Resources/UI/UI_RarityBorder.png", new Vector4(6f, 6f, 6f, 6f)),
        ("Assets/Resources/UI/Icon_Equip_Rifle.png", Vector4.zero),
        ("Assets/Resources/UI/Icon_Equip_Shotgun.png", Vector4.zero),
        ("Assets/Resources/UI/Icon_Equip_Sniper.png", Vector4.zero),
        ("Assets/Resources/UI/Icon_Equip_Pistol.png", Vector4.zero),
        ("Assets/Resources/UI/Icon_Equip_Melee.png", Vector4.zero),
        ("Assets/Resources/UI/Icon_Equip_Hook.png", Vector4.zero)
    };

    private static readonly string[] MenuBgPaths =
    {
        "Assets/Resources/UI/MainMenu_Background.jpg",
        "Assets/Resources/UI/MainMenu_Background.png"
    };

    [InitializeOnLoadMethod]
    private static void EnsureConfigured()
    {
        EditorApplication.delayCall += () =>
        {
            for (int i = 0; i < Sprites.Length; i++)
            {
                TextureImporter importer = AssetImporter.GetAtPath(Sprites[i].path) as TextureImporter;
                if (importer == null) continue;
                if (ApplySettings(importer, Sprites[i].border))
                    importer.SaveAndReimport();
            }

            for (int i = 0; i < MenuBgPaths.Length; i++)
            {
                TextureImporter bgImporter = AssetImporter.GetAtPath(MenuBgPaths[i]) as TextureImporter;
                if (bgImporter != null && ApplyFullArtSettings(bgImporter))
                    bgImporter.SaveAndReimport();
            }

            string[] iconGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/ItemIcons" });
            for (int i = 0; i < iconGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(iconGuids[i]);
                TextureImporter iconImp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (iconImp != null && ApplySettings(iconImp, Vector4.zero))
                    iconImp.SaveAndReimport();
            }
        };
    }

    private void OnPreprocessTexture()
    {
        for (int i = 0; i < MenuBgPaths.Length; i++)
        {
            if (assetPath == MenuBgPaths[i])
            {
                ApplyFullArtSettings((TextureImporter)assetImporter);
                return;
            }
        }

        if (assetPath.StartsWith("Assets/Art/ItemIcons/"))
        {
            ApplySettings((TextureImporter)assetImporter, Vector4.zero);
            return;
        }

        for (int i = 0; i < Sprites.Length; i++)
        {
            if (assetPath == Sprites[i].path)
            {
                ApplySettings((TextureImporter)assetImporter, Sprites[i].border);
                return;
            }
        }
    }

    private static bool ApplyFullArtSettings(TextureImporter importer)
    {
        bool changed = false;
        if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
        if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
        if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
        if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
        if (importer.maxTextureSize < 2048) { importer.maxTextureSize = 2048; changed = true; }
        return changed;
    }

    private static bool ApplySettings(TextureImporter importer, Vector4 border)
    {
        bool changed = false;
        if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
        if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
        if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
        if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
        if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
        if (importer.spriteBorder != border) { importer.spriteBorder = border; changed = true; }
        return changed;
    }
}
