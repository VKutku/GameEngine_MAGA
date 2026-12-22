using System.Collections.Generic;
using LowPolyMapGen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LootItemGeneratorMenu
{
    private const string ItemsRoot = "Assets/Items";
    private const string DatabasePath = "Assets/Items/LootDatabase.asset";
    private const string RevolverAmmoPath = "Assets/ScriptableObjects/Ammo/Ammo_Revolver.asset";
    private const string RevolverWeaponPath = "Assets/ScriptableObjects/Weapons/Weapon_Pistol.asset";
    private const string KnifeWeaponPath = "Assets/ScriptableObjects/Weapons/Weapon_Knife.asset";

    private struct ItemSpec
    {
        public string fileName;
        public string displayName;
        public ItemRarity rarity;
        public ItemCategory category;
        public int maxStack;
        public int value;
        public int dropWeight;
        public int minDrop;
        public int maxDrop;
        public int[] dropAmounts;
        public int[] dropChances;
        public string existingAssetPath;
        public string linkedWeaponPath;
    }

    [MenuItem("Tools/Loot System/Generate All Items & Configure 3 Chests")]
    public static void GenerateAllItemsAndConfigureChests()
    {
        EnsureFolder("Assets", "Items");
        EnsureFolder(ItemsRoot, "Common");
        EnsureFolder(ItemsRoot, "Rare");
        EnsureFolder(ItemsRoot, "Epic");
        EnsureFolder(ItemsRoot, "Legendary");
        EnsureFolder("Assets/ScriptableObjects", "Ammo");

        List<ItemSpec> specs = BuildItemSpecs();
        List<ItemDefinition> allItems = new List<ItemDefinition>(specs.Count);

        for (int i = 0; i < specs.Count; i++)
        {
            ItemDefinition asset = CreateOrUpdateItem(specs[i]);
            if (asset != null)
                allItems.Add(asset);
        }

        LinkRevolverAmmo();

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
        ConfigureActiveSceneBalanceAndLoadout();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = database;
        Debug.Log($"[LootSystem] Balanced {allItems.Count} items (values & drop weights), linked Revolver Ammo, configured 3 chest prefabs, and synced scene balance (115 zombies, 58 chests, 2 extractions, Revolver + Knife loadout).");
    }

    private static void LinkRevolverAmmo()
    {
        WeaponData pistol = AssetDatabase.LoadAssetAtPath<WeaponData>(RevolverWeaponPath);
        ItemDefinition revolverAmmo = AssetDatabase.LoadAssetAtPath<ItemDefinition>(RevolverAmmoPath);
        if (pistol == null || revolverAmmo == null) return;

        SerializedObject so = new SerializedObject(pistol);
        SerializedProperty ammoProp = so.FindProperty("ammoItem");
        if (ammoProp != null)
        {
            ammoProp.objectReferenceValue = revolverAmmo;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pistol);
        }
    }

    private static void ConfigureActiveSceneBalanceAndLoadout()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded) return;

        string sceneName = activeScene.name;
        if (string.Equals(sceneName, "Main_Scene", System.StringComparison.OrdinalIgnoreCase)
            || sceneName.IndexOf("Riza", System.StringComparison.OrdinalIgnoreCase) >= 0
            || sceneName.IndexOf("Utku", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return;
        }

        WeaponData pistol = AssetDatabase.LoadAssetAtPath<WeaponData>(RevolverWeaponPath);
        WeaponData knife = AssetDatabase.LoadAssetAtPath<WeaponData>(KnifeWeaponPath);
        bool modified = false;

        foreach (GameObject root in activeScene.GetRootGameObjects())
        {
            EquipmentManager eq = root.GetComponentInChildren<EquipmentManager>(true);
            if (eq != null)
            {
                SerializedObject eqSo = new SerializedObject(eq);
                eqSo.FindProperty("startingRifle").objectReferenceValue = null;
                eqSo.FindProperty("startingPistol").objectReferenceValue = pistol;
                eqSo.FindProperty("startingMelee").objectReferenceValue = knife;
                eqSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(eq);
                modified = true;
            }

            CityMapGenerator city = root.GetComponentInChildren<CityMapGenerator>(true);
            if (city != null)
            {
                city.maxLootChests = 115;
                city.outdoorStreetChests = 20;
                city.militaryChestChance = 20f;
                city.medicalChestChance = 16f;
                city.zombieCount = 180;
                city.initialNearbyZombieCount = 16;
                city.minZombieDistanceFromPlayer = 15f;
                city.maxExtractionPoints = 2;
                EditorUtility.SetDirty(city);
                modified = true;
            }
        }

        if (modified)
            EditorSceneManager.MarkSceneDirty(activeScene);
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
        so.FindProperty("dropWeight").intValue = Mathf.Clamp(spec.dropWeight, 1, 100);

        string keyCheck = !string.IsNullOrEmpty(spec.fileName)
            ? spec.fileName
            : System.IO.Path.GetFileNameWithoutExtension(path);
        if (keyCheck == "Bandage")
        {
            so.FindProperty("healAmount").floatValue = 20f;
            so.FindProperty("infiniteStaminaDuration").floatValue = 0f;
        }
        else if (keyCheck == "First_Aid_Kit")
        {
            so.FindProperty("healAmount").floatValue = 70f;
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

            if (spec.dropAmounts != null && spec.dropAmounts.Length > 0)
            {
                for (int i = 0; i < spec.dropAmounts.Length; i++)
                {
                    drops.InsertArrayElementAtIndex(i);
                    SerializedProperty entry = drops.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("amount").intValue = spec.dropAmounts[i];
                    int chance = (spec.dropChances != null && i < spec.dropChances.Length) ? spec.dropChances[i] : 50;
                    entry.FindPropertyRelative("chance").intValue = chance;
                }
            }
            else if (spec.minDrop >= spec.maxDrop)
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
            so.FindProperty("minNormalItems").intValue = 2;
            so.FindProperty("maxNormalItems").intValue = 4;
            so.FindProperty("commonChance").floatValue = 58f;
            so.FindProperty("rareChance").floatValue = 28f;
            so.FindProperty("epicChance").floatValue = 11f;
            so.FindProperty("legendaryChance").floatValue = 3f;
            so.FindProperty("minMilitaryAmmoTypes").intValue = 2;
            so.FindProperty("maxMilitaryAmmoTypes").intValue = 3;
            so.FindProperty("militaryWeaponsToDrop").intValue = 1;
            so.FindProperty("minMedicalItems").intValue = 2;
            so.FindProperty("maxMedicalItems").intValue = 3;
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
            Existing("Assets/Items/Bandage.asset", ItemRarity.Common, ItemCategory.Medical, 40, 65),
            Existing("Assets/ScriptableObjects/Ammo/Ammo_Rifle.asset", ItemRarity.Common, ItemCategory.MilitaryAmmo, 35, 60),
            Existing("Assets/ScriptableObjects/Ammo/Ammo_Shotgun.asset", ItemRarity.Common, ItemCategory.MilitaryAmmo, 40, 55),
            Ammo(RevolverAmmoPath, "Ammo_Revolver", "Revolver Ammo", ItemRarity.Common, 60, 25, 70, new[] { 6, 12, 18 }, new[] { 50, 35, 15 }),
            Weapon("Bat", "Baseball Bat", ItemRarity.Common, 110, 35, "Assets/ScriptableObjects/Weapons/Weapon_Bat.asset"),
            Existing("Assets/Items/Apple.asset", ItemRarity.Common, ItemCategory.General, 20, 85),
            Make("Bottled_Water", "Bottled Water", ItemRarity.Common, ItemCategory.General, 10, 22, 85, 1, 2),
            Make("Canned_Beans", "Canned Beans", ItemRarity.Common, ItemCategory.General, 10, 28, 75, 1, 2),
            Make("Energy_Bar", "Energy Bar", ItemRarity.Common, ItemCategory.General, 10, 32, 70, 1, 2),
            Make("Coffee_Pack", "Coffee Pack", ItemRarity.Common, ItemCategory.General, 10, 40, 65, 1, 2),
            Make("Duct_Tape", "Duct Tape", ItemRarity.Common, ItemCategory.General, 10, 35, 65, 1, 2),
            Make("Scrap_Metal", "Scrap Metal", ItemRarity.Common, ItemCategory.General, 20, 25, 75, 2, 4),
            Make("Screws_and_Bolts", "Screws & Bolts", ItemRarity.Common, ItemCategory.General, 20, 18, 80, 2, 5),
            Make("Copper_Wire", "Copper Wire", ItemRarity.Common, ItemCategory.General, 20, 42, 58, 1, 3),
            Make("AA_Batteries", "AA Batteries", ItemRarity.Common, ItemCategory.General, 15, 34, 65, 1, 3),
            Make("Lighter", "Lighter", ItemRarity.Common, ItemCategory.General, 10, 24, 78, 1, 2),
            Make("Matches", "Matches", ItemRarity.Common, ItemCategory.General, 15, 14, 90, 1, 3),
            Make("Old_Cloth", "Old Cloth", ItemRarity.Common, ItemCategory.General, 20, 12, 92, 1, 3),
            Make("Plastic_Bottle", "Plastic Bottle", ItemRarity.Common, ItemCategory.General, 15, 10, 95, 1, 2),
            Make("Rusty_Wrench", "Rusty Wrench", ItemRarity.Common, ItemCategory.General, 5, 48, 52, 1, 1),
            Make("Screwdriver", "Screwdriver", ItemRarity.Common, ItemCategory.General, 5, 38, 60, 1, 1),
            Make("Hammer", "Hammer", ItemRarity.Common, ItemCategory.General, 5, 45, 55, 1, 1),
            Make("Flashlight_Bulb", "Flashlight Bulb", ItemRarity.Common, ItemCategory.General, 10, 36, 60, 1, 2),
            Make("Soap_Bar", "Soap Bar", ItemRarity.Common, ItemCategory.General, 10, 18, 86, 1, 2),
            Make("Toothpaste", "Toothpaste", ItemRarity.Common, ItemCategory.General, 10, 20, 84, 1, 2),
            Make("Cigarette_Pack", "Cigarette Pack", ItemRarity.Common, ItemCategory.General, 10, 45, 62, 1, 2),
            Make("Old_Newspaper", "Old Newspaper", ItemRarity.Common, ItemCategory.General, 10, 10, 98, 1, 2),
            Make("Empty_Can", "Empty Can", ItemRarity.Common, ItemCategory.General, 20, 10, 100, 1, 2),
            Make("Rope_Coil", "Rope Coil", ItemRarity.Common, ItemCategory.General, 10, 36, 62, 1, 2),
            Make("Notebook", "Notebook", ItemRarity.Common, ItemCategory.General, 10, 22, 80, 1, 2),
            Make("Ceramic_Mug", "Ceramic Mug", ItemRarity.Common, ItemCategory.General, 10, 26, 76, 1, 2),
            Make("Spark_Plug", "Spark Plug", ItemRarity.Common, ItemCategory.General, 10, 58, 48, 1, 2),

            Weapon("Shotgun", "Shotgun", ItemRarity.Rare, 360, 32, "Assets/ScriptableObjects/Weapons/Weapon_Shotgun.asset"),
            Weapon("Axe", "Fire Axe", ItemRarity.Rare, 275, 40, "Assets/ScriptableObjects/Weapons/Weapon_Axe.asset"),
            Weapon("Revolver", "Revolver", ItemRarity.Rare, 240, 45, RevolverWeaponPath),
            Make("First_Aid_Kit", "First Aid Kit", ItemRarity.Rare, ItemCategory.Medical, 5, 180, 55, 1, 2),
            Existing("Assets/ScriptableObjects/Ammo/Ammo_Sniper.asset", ItemRarity.Rare, ItemCategory.MilitaryAmmo, 95, 45),
            Make("Wristwatch", "Wristwatch", ItemRarity.Rare, ItemCategory.General, 5, 165, 68, 1, 1),
            Make("Smartphone", "Smartphone", ItemRarity.Rare, ItemCategory.General, 5, 210, 55, 1, 1),
            Make("USB_Flash_Drive", "USB Flash Drive", ItemRarity.Rare, ItemCategory.General, 10, 130, 75, 1, 2),
            Make("Walkie_Talkie", "Walkie-Talkie", ItemRarity.Rare, ItemCategory.General, 5, 175, 65, 1, 1),
            Make("Power_Bank", "Power Bank", ItemRarity.Rare, ItemCategory.General, 5, 125, 78, 1, 1),
            Make("Silver_Ring", "Silver Ring", ItemRarity.Rare, ItemCategory.General, 5, 220, 52, 1, 2),
            Make("Silver_Chain", "Silver Chain", ItemRarity.Rare, ItemCategory.General, 5, 240, 48, 1, 1),
            Make("Car_Battery", "Car Battery", ItemRarity.Rare, ItemCategory.General, 2, 260, 45, 1, 1),
            Make("Multitool", "Multitool", ItemRarity.Rare, ItemCategory.General, 5, 190, 60, 1, 1),
            Make("Hard_Drive", "Hard Drive", ItemRarity.Rare, ItemCategory.General, 5, 200, 58, 1, 1),
            Make("Cash_Stack", "Cash Stack", ItemRarity.Rare, ItemCategory.General, 10, 300, 40, 1, 2),
            Make("Vintage_Camera", "Vintage Camera", ItemRarity.Rare, ItemCategory.General, 3, 245, 48, 1, 1),
            Make("Sunglasses", "Sunglasses", ItemRarity.Rare, ItemCategory.General, 5, 110, 85, 1, 1),
            Make("Compass", "Compass", ItemRarity.Rare, ItemCategory.General, 5, 145, 72, 1, 1),
            Make("Binoculars", "Binoculars", ItemRarity.Rare, ItemCategory.General, 3, 225, 52, 1, 1),
            Make("Power_Drill", "Power Drill", ItemRarity.Rare, ItemCategory.General, 2, 195, 58, 1, 1),
            Make("Bluetooth_Speaker", "Bluetooth Speaker", ItemRarity.Rare, ItemCategory.General, 3, 155, 70, 1, 1),

            Weapon("AK_Rifle", "AK Rifle", ItemRarity.Epic, 750, 35, "Assets/ScriptableObjects/Weapons/Weapon_AK47.asset"),
            Weapon("Sniper_Rifle", "Sniper Rifle", ItemRarity.Epic, 850, 28, "Assets/ScriptableObjects/Weapons/Weapon_Sniper.asset"),
            Make("Adrenaline_Syringe", "Adrenaline Syringe", ItemRarity.Epic, ItemCategory.Medical, 5, 420, 50, 1, 1),
            Make("Gold_Necklace", "Gold Necklace", ItemRarity.Epic, ItemCategory.General, 3, 560, 55, 1, 1),
            Make("Gold_Ring", "Gold Ring", ItemRarity.Epic, ItemCategory.General, 5, 480, 65, 1, 1),
            Make("Encrypted_Laptop", "Encrypted Laptop", ItemRarity.Epic, ItemCategory.General, 2, 680, 45, 1, 1),
            Make("Military_Radio", "Military Radio", ItemRarity.Epic, ItemCategory.General, 2, 520, 58, 1, 1),
            Make("Graphics_Card", "Graphics Card (GPU)", ItemRarity.Epic, ItemCategory.General, 2, 780, 40, 1, 1),
            Make("Luxury_Watch", "Luxury Watch", ItemRarity.Epic, ItemCategory.General, 2, 620, 50, 1, 1),
            Make("Night_Vision_Goggles", "Night Vision Goggles", ItemRarity.Epic, ItemCategory.General, 1, 720, 42, 1, 1),

            Make("Gold_Bar", "Gold Bar", ItemRarity.Legendary, ItemCategory.General, 2, 1500, 60, 1, 1),
            Make("Diamond_Ring", "Diamond Ring", ItemRarity.Legendary, ItemCategory.General, 2, 1900, 50, 1, 1),
            Make("Diamond_Watch", "Diamond Watch", ItemRarity.Legendary, ItemCategory.General, 1, 2200, 40, 1, 1),
            Make("Encrypted_Black_Box", "Encrypted Black Box", ItemRarity.Legendary, ItemCategory.General, 1, 2600, 30, 1, 1),
            Make("Classified_Bio_Sample_Case", "Classified Bio-Sample Case", ItemRarity.Legendary, ItemCategory.General, 1, 3200, 20, 1, 1)
        };
    }

    private static ItemSpec Make(string fileName, string displayName, ItemRarity rarity, ItemCategory category, int maxStack, int value, int dropWeight, int minDrop, int maxDrop)
    {
        return new ItemSpec
        {
            fileName = fileName,
            displayName = displayName,
            rarity = rarity,
            category = category,
            maxStack = maxStack,
            value = value,
            dropWeight = dropWeight,
            minDrop = minDrop,
            maxDrop = maxDrop
        };
    }

    private static ItemSpec Weapon(string fileName, string displayName, ItemRarity rarity, int value, int dropWeight, string weaponAssetPath)
    {
        return new ItemSpec
        {
            fileName = fileName,
            displayName = displayName,
            rarity = rarity,
            category = ItemCategory.MilitaryWeapon,
            maxStack = 1,
            value = value,
            dropWeight = dropWeight,
            minDrop = 1,
            maxDrop = 1,
            linkedWeaponPath = weaponAssetPath
        };
    }

    private static ItemSpec Ammo(string assetPath, string fileName, string displayName, ItemRarity rarity, int maxStack, int value, int dropWeight, int[] amounts, int[] chances)
    {
        return new ItemSpec
        {
            existingAssetPath = assetPath,
            fileName = fileName,
            displayName = displayName,
            rarity = rarity,
            category = ItemCategory.MilitaryAmmo,
            maxStack = maxStack,
            value = value,
            dropWeight = dropWeight,
            dropAmounts = amounts,
            dropChances = chances
        };
    }

    private static ItemSpec Existing(string assetPath, ItemRarity rarity, ItemCategory category, int value, int dropWeight)
    {
        return new ItemSpec
        {
            existingAssetPath = assetPath,
            rarity = rarity,
            category = category,
            value = value,
            dropWeight = dropWeight
        };
    }

    private static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
            AssetDatabase.CreateFolder(parent, child);
    }
}
