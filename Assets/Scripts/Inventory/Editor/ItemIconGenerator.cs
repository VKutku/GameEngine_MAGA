using System.IO;
using UnityEditor;
using UnityEngine;

public static class ItemIconGenerator
{
    public const string IconsFolder = "Assets/Art/ItemIcons";

    public static Sprite EnsureIconForItem(string key, ItemRarity rarity, ItemCategory category)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(IconsFolder)) AssetDatabase.CreateFolder("Assets/Art", "ItemIcons");

        string assetPath = $"{IconsFolder}/Icon_{key}.png";
        if (!File.Exists(Path.GetFullPath(assetPath)))
            return null;

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null && (importer.textureType != TextureImporterType.Sprite || !importer.alphaIsTransparency || importer.mipmapEnabled || importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }
}
