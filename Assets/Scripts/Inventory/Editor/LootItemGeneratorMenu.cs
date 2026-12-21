using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class LootItemGeneratorMenu
{
    private const string ItemsRoot = "Assets/Items";
    private const string DatabasePath = "Assets/Items/LootDatabase.asset";

    private struct ItemSpec
    {
        public string fileName;
        public string displayName;
        public ItemRarity rarity;
        public ItemCategory category;
        public int maxStack;
        public int value;
        public int minDrop;
        public int maxDrop;
        public string existingAssetPath;
        public string linkedWeaponPath;
    }

    [MenuItem("Tools/Loot System/Generate All 65 Items & Configure 3 Chests")]
    public static void GenerateAllItemsAndConfigureChests()
    {
        EnsureFolder("Assets", "Items");
        EnsureFolder(ItemsRoot, "Common");
        EnsureFolder(ItemsRoot, "Rare");
        EnsureFolder(ItemsRoot, "Epic");
        EnsureFolder(ItemsRoot, "Legendary");

        List<ItemSpec> specs = BuildItemSpecs();
        List<ItemDefinition> allItems = new List<ItemDefinition>(specs.Count);

        for (int i = 0; i < specs.Count; i++)
        {
            ItemDefinition asset = CreateOrUpdateItem(specs[i]);
            if (asset != null)
                allItems.Add(asset);
        }

        LootDatabase database = AssetDatabase.LoadAssetAtPath<LootDatabase>(DatabasePath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<LootDatabase>();
            AssetDatabase.CreateAsset(database, DatabasePath);
        }

        SerializedObject dbSo = new SerializedObject(database);
        SerializedProperty listProp = dbSo.FindProperty("allItems");
        listProp.ClearArray();
        for (int i = 0; i < allItems.Count; i++)
        {
            listProp.InsertArrayElementAtIndex(i);
            listProp.GetArrayElementAtIndex(i).objectReferenceValue = allItems[i];
        }
        dbSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(database);

        ConfigureChestPrefab("Assets/Prefabs/MapGen/Chest_Normal.prefab", ChestType.Normal, database);
        ConfigureChestPrefab("Assets/Prefabs/MapGen/Chest_Military.prefab", ChestType.Military, database);
        ConfigureChestPrefab("Assets/Prefabs/MapGen/Chest_Medical.prefab", ChestType.Medical, database);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = database;
        Debug.Log($"[LootSystem] Generated/updated {allItems.Count} items, saved LootDatabase, and configured Normal, Military & Medical chest prefabs.");
    }

    private static ItemDefinition CreateOrUpdateItem(ItemSpec spec)
    {
        bool keepExistingDropAmounts = !string.IsNullOrEmpty(spec.existingAssetPath);
        string path = keepExistingDropAmounts
            ? spec.existingAssetPath
            : $"{ItemsRoot}/{spec.rarity}/{spec.fileName}.asset";

        ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemDefinition>();
            AssetDatabase.CreateAsset(item, path);
            keepExistingDropAmounts = false;
        }

        SerializedObject so = new SerializedObject(item);
        if (!keepExistingDropAmounts)
        {
            so.FindProperty("itemName").stringValue = spec.displayName;
            so.FindProperty("maxStackSize").intValue = spec.maxStack;
        }

        so.FindProperty("rarity").enumValueIndex = (int)spec.rarity;
        so.FindProperty("category").enumValueIndex = (int)spec.category;
        so.FindProperty("value").intValue = spec.value;

        string keyCheck = !string.IsNullOrEmpty(spec.fileName)
            ? spec.fileName
            : System.IO.Path.GetFileNameWithoutExtension(path);
        if (keyCheck == "Bandage")
        {
            so.FindProperty("healAmount").floatValue = 25f;
            so.FindProperty("infiniteStaminaDuration").floatValue = 0f;
        }
        else if (keyCheck == "First_Aid_Kit")
        {
            so.FindProperty("healAmount").floatValue = 75f;
            so.FindProperty("infiniteStaminaDuration").floatValue = 0f;
        }
        else if (keyCheck == "Adrenaline_Syringe")
        {
            so.FindProperty("healAmount").floatValue = 0f;
            so.FindProperty("infiniteStaminaDuration").floatValue = 10f;
        }

        if (!string.IsNullOrEmpty(spec.linkedWeaponPath))
        {
            WeaponData weapon = AssetDatabase.LoadAssetAtPath<WeaponData>(spec.linkedWeaponPath);
            so.FindProperty("linkedWeapon").objectReferenceValue = weapon;
        }

        string iconKey = !string.IsNullOrEmpty(spec.fileName)
            ? spec.fileName
            : System.IO.Path.GetFileNameWithoutExtension(path);
        Sprite iconSprite = ItemIconGenerator.EnsureIconForItem(iconKey, spec.rarity, spec.category);
        if (iconSprite != null)
        {
            so.FindProperty("icon").objectReferenceValue = iconSprite;
        }

        if (!keepExistingDropAmounts)
        {
            SerializedProperty drops = so.FindProperty("dropAmounts");
            drops.ClearArray();

            if (spec.minDrop >= spec.maxDrop)
            {
                drops.InsertArrayElementAtIndex(0);
                SerializedProperty entry = drops.GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("amount").intValue = spec.minDrop;
                entry.FindPropertyRelative("chance").intValue = 100;
            }
            else
            {
                int count = spec.maxDrop - spec.minDrop + 1;
                for (int i = 0; i < count; i++)
                {
                    drops.InsertArrayElementAtIndex(i);
                    SerializedProperty entry = drops.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("amount").intValue = spec.minDrop + i;
                    entry.FindPropertyRelative("chance").intValue = Mathf.Max(10, 60 - i * 20);
                }
            }
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(item);
        return item;
    }

    private static void ConfigureChestPrefab(string prefabPath, ChestType type, LootDatabase database)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
        {
            Debug.LogWarning($"[LootSystem] Prefab not found at '{prefabPath}'.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            LootChest chest = root.GetComponent<LootChest>();
            if (chest == null)
                chest = root.AddComponent<LootChest>();

            SerializedObject so = new SerializedObject(chest);
            so.FindProperty("chestType").enumValueIndex = (int)type;
            so.FindProperty("lootDatabase").objectReferenceValue = database;
            so.FindProperty("chestSlots").intValue = 16;
            so.FindProperty("minNormalItems").intValue = 3;
            so.FindProperty("maxNormalItems").intValue = 5;
            so.FindProperty("commonChance").floatValue = 60f;
            so.FindProperty("rareChance").floatValue = 27f;
            so.FindProperty("epicChance").floatValue = 10f;
            so.FindProperty("legendaryChance").floatValue = 3f;
            so.FindProperty("militaryWeaponsToDrop").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static List<ItemSpec> BuildItemSpecs()
    {
        return new List<ItemSpec>
        {
            Existing("Assets/Items/Bandage.asset", ItemRarity.Common, ItemCategory.Medical, 25),
            Existing("Assets/ScriptableObjects/Ammo/Ammo_Rifle.asset", ItemRarity.Common, ItemCategory.MilitaryAmmo, 30),
            Existing("Assets/ScriptableObjects/Ammo/Ammo_Shotgun.asset", ItemRarity.Common, ItemCategory.MilitaryAmmo, 35),
            Existing("Assets/Items/Apple.asset", ItemRarity.Common, ItemCategory.General, 15),
            Make("Bottled_Water", "Bottled Water", ItemRarity.Common, ItemCategory.General, 10, 15, 1, 2),
            Make("Canned_Beans", "Canned Beans", ItemRarity.Common, ItemCategory.General, 10, 20, 1, 2),
            Make("Energy_Bar", "Energy Bar", ItemRarity.Common, ItemCategory.General, 10, 25, 1, 2),
            Make("Coffee_Pack", "Coffee Pack", ItemRarity.Common, ItemCategory.General, 10, 30, 1, 2),
            Make("Duct_Tape", "Duct Tape", ItemRarity.Common, ItemCategory.General, 10, 20, 1, 2),
            Make("Scrap_Metal", "Scrap Metal", ItemRarity.Common, ItemCategory.General, 20, 15, 2, 5),
            Make("Screws_and_Bolts", "Screws & Bolts", ItemRarity.Common, ItemCategory.General, 20, 10, 2, 6),
            Make("Copper_Wire", "Copper Wire", ItemRarity.Common, ItemCategory.General, 20, 25, 1, 3),
            Make("AA_Batteries", "AA Batteries", ItemRarity.Common, ItemCategory.General, 15, 20, 1, 4),
            Make("Lighter", "Lighter", ItemRarity.Common, ItemCategory.General, 10, 15, 1, 2),
            Make("Matches", "Matches", ItemRarity.Common, ItemCategory.General, 15, 10, 1, 3),
            Make("Old_Cloth", "Old Cloth", ItemRarity.Common, ItemCategory.General, 20, 10, 1, 3),
            Make("Plastic_Bottle", "Plastic Bottle", ItemRarity.Common, ItemCategory.General, 15, 10, 1, 3),
            Make("Rusty_Wrench", "Rusty Wrench", ItemRarity.Common, ItemCategory.General, 5, 30, 1, 1),
            Make("Screwdriver", "Screwdriver", ItemRarity.Common, ItemCategory.General, 5, 25, 1, 1),
            Make("Hammer", "Hammer", ItemRarity.Common, ItemCategory.General, 5, 30, 1, 1),
            Make("Flashlight_Bulb", "Flashlight Bulb", ItemRarity.Common, ItemCategory.General, 10, 25, 1, 2),
            Make("Soap_Bar", "Soap Bar", ItemRarity.Common, ItemCategory.General, 10, 15, 1, 2),
            Make("Toothpaste", "Toothpaste", ItemRarity.Common, ItemCategory.General, 10, 15, 1, 2),
            Make("Cigarette_Pack", "Cigarette Pack", ItemRarity.Common, ItemCategory.General, 10, 35, 1, 2),
            Make("Old_Newspaper", "Old Newspaper", ItemRarity.Common, ItemCategory.General, 10, 10, 1, 2),
            Make("Empty_Can", "Empty Can", ItemRarity.Common, ItemCategory.General, 20, 10, 1, 3),
            Make("Rope_Coil", "Rope Coil", ItemRarity.Common, ItemCategory.General, 10, 25, 1, 2),
            Make("Notebook", "Notebook", ItemRarity.Common, ItemCategory.General, 10, 15, 1, 2),
            Make("Ceramic_Mug", "Ceramic Mug", ItemRarity.Common, ItemCategory.General, 10, 20, 1, 2),
            Make("Spark_Plug", "Spark Plug", ItemRarity.Common, ItemCategory.General, 10, 40, 1, 2),

            Weapon("Shotgun", "Shotgun", ItemRarity.Rare, 220, "Assets/ScriptableObjects/Weapons/Weapon_Shotgun.asset"),
            Make("First_Aid_Kit", "First Aid Kit", ItemRarity.Rare, ItemCategory.Medical, 5, 120, 1, 2),
            Existing("Assets/ScriptableObjects/Ammo/Ammo_Sniper.asset", ItemRarity.Rare, ItemCategory.MilitaryAmmo, 110),
            Make("Wristwatch", "Wristwatch", ItemRarity.Rare, ItemCategory.General, 5, 120, 1, 1),
            Make("Smartphone", "Smartphone", ItemRarity.Rare, ItemCategory.General, 5, 150, 1, 1),
            Make("USB_Flash_Drive", "USB Flash Drive", ItemRarity.Rare, ItemCategory.General, 10, 110, 1, 2),
            Make("Walkie_Talkie", "Walkie-Talkie", ItemRarity.Rare, ItemCategory.General, 5, 130, 1, 1),
            Make("Power_Bank", "Power Bank", ItemRarity.Rare, ItemCategory.General, 5, 100, 1, 1),
            Make("Silver_Ring", "Silver Ring", ItemRarity.Rare, ItemCategory.General, 5, 160, 1, 2),
            Make("Silver_Chain", "Silver Chain", ItemRarity.Rare, ItemCategory.General, 5, 170, 1, 1),
            Make("Car_Battery", "Car Battery", ItemRarity.Rare, ItemCategory.General, 2, 180, 1, 1),
            Make("Multitool", "Multitool", ItemRarity.Rare, ItemCategory.General, 5, 140, 1, 1),
            Make("Hard_Drive", "Hard Drive", ItemRarity.Rare, ItemCategory.General, 5, 150, 1, 1),
            Make("Cash_Stack", "Cash Stack", ItemRarity.Rare, ItemCategory.General, 10, 200, 1, 3),
            Make("Vintage_Camera", "Vintage Camera", ItemRarity.Rare, ItemCategory.General, 3, 175, 1, 1),
            Make("Sunglasses", "Sunglasses", ItemRarity.Rare, ItemCategory.General, 5, 95, 1, 1),
            Make("Compass", "Compass", ItemRarity.Rare, ItemCategory.General, 5, 115, 1, 1),
            Make("Binoculars", "Binoculars", ItemRarity.Rare, ItemCategory.General, 3, 160, 1, 1),
            Make("Power_Drill", "Power Drill", ItemRarity.Rare, ItemCategory.General, 2, 145, 1, 1),
            Make("Bluetooth_Speaker", "Bluetooth Speaker", ItemRarity.Rare, ItemCategory.General, 3, 125, 1, 1),

            Weapon("AK_Rifle", "AK Rifle", ItemRarity.Epic, 450, "Assets/ScriptableObjects/Weapons/Weapon_AK47.asset"),
            Weapon("Sniper_Rifle", "Sniper Rifle", ItemRarity.Epic, 550, "Assets/ScriptableObjects/Weapons/Weapon_Sniper.asset"),
            Make("Adrenaline_Syringe", "Adrenaline Syringe", ItemRarity.Epic, ItemCategory.Medical, 5, 350, 1, 1),
            Make("Gold_Necklace", "Gold Necklace", ItemRarity.Epic, ItemCategory.General, 3, 450, 1, 1),
            Make("Gold_Ring", "Gold Ring", ItemRarity.Epic, ItemCategory.General, 5, 380, 1, 1),
            Make("Encrypted_Laptop", "Encrypted Laptop", ItemRarity.Epic, ItemCategory.General, 2, 550, 1, 1),
            Make("Military_Radio", "Military Radio", ItemRarity.Epic, ItemCategory.General, 2, 400, 1, 1),
            Make("Graphics_Card", "Graphics Card (GPU)", ItemRarity.Epic, ItemCategory.General, 2, 600, 1, 1),
            Make("Luxury_Watch", "Luxury Watch", ItemRarity.Epic, ItemCategory.General, 2, 500, 1, 1),
            Make("Night_Vision_Goggles", "Night Vision Goggles", ItemRarity.Epic, ItemCategory.General, 1, 580, 1, 1),

            Make("Gold_Bar", "Gold Bar", ItemRarity.Legendary, ItemCategory.General, 2, 1500, 1, 1),
            Make("Diamond_Ring", "Diamond Ring", ItemRarity.Legendary, ItemCategory.General, 2, 1800, 1, 1),
            Make("Diamond_Watch", "Diamond Watch", ItemRarity.Legendary, ItemCategory.General, 1, 2000, 1, 1),
            Make("Classified_Bio_Sample_Case", "Classified Bio-Sample Case", ItemRarity.Legendary, ItemCategory.General, 1, 2500, 1, 1),
            Make("Encrypted_Black_Box", "Encrypted Black Box", ItemRarity.Legendary, ItemCategory.General, 1, 2200, 1, 1)
        };
    }

    private static ItemSpec Make(string fileName, string displayName, ItemRarity rarity, ItemCategory category, int maxStack, int value, int minDrop, int maxDrop)
    {
        return new ItemSpec
        {
            fileName = fileName,
            displayName = displayName,
            rarity = rarity,
            category = category,
            maxStack = maxStack,
            value = value,
            minDrop = minDrop,
            maxDrop = maxDrop
        };
    }

    private static ItemSpec Weapon(string fileName, string displayName, ItemRarity rarity, int value, string weaponAssetPath)
    {
        return new ItemSpec
        {
            fileName = fileName,
            displayName = displayName,
            rarity = rarity,
            category = ItemCategory.MilitaryWeapon,
            maxStack = 1,
            value = value,
            minDrop = 1,
            maxDrop = 1,
            linkedWeaponPath = weaponAssetPath
        };
    }

    private static ItemSpec Existing(string assetPath, ItemRarity rarity, ItemCategory category, int value)
    {
        return new ItemSpec
        {
            existingAssetPath = assetPath,
            rarity = rarity,
            category = category,
            value = value
        };
    }

    private static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
            AssetDatabase.CreateFolder(parent, child);
    }
}
