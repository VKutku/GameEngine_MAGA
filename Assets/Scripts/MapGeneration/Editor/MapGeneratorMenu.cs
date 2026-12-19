using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LowPolyMapGen.Editor
{
    public static class MapGeneratorMenu
    {
        private const string PrefabFolder = "Assets/Prefabs/MapGen";
        private const string AssetFolder = "Assets/Prefabs/MapGen/Assets";
        private const string FloorPresetsRoot = "Assets/Prefabs/MapGen/FloorPresets";
        private const string BurakScenePath = "Assets/Scenes/Burak.unity";
        private const string DollhouseRoot = "Assets/LowPolyInteriorsFree/Prefabs";
        private const string CityBuilderRoot = "Assets/Art/CityBuilder/FBX";

        [MenuItem("Tools/City Map/Create Brand-New City Scene (From Scratch)", false, 0)]
        public static void CreateBrandNewCityScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            SetupFullCityPlaytest();

            string savePath = "Assets/Scenes/City_Playtest.unity";
            EditorSceneManager.SaveScene(newScene, savePath);
            Debug.Log($"[CityMapGen] Brand-new city scene created and saved at '{savePath}'.");
        }

        [MenuItem("Tools/City Map/Setup Full City Playtest (Current Scene)", false, 1)]
        public static void SetupFullCityPlaytest()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (IsProtectedTeammateScene(activeScene))
            {
                EditorUtility.DisplayDialog(
                    "Protected Scene",
                    $"'{activeScene.name}' is a shared/teammate scene. Please open 'City_Playtest', 'Street2', or 'Utku' scene first so teammate scenes stay untouched.",
                    "OK");
                return;
            }

            // Destroy any old CityMapGenerator so we always start clean with fresh default settings
            CityMapGenerator oldCity = Object.FindAnyObjectByType<CityMapGenerator>(FindObjectsInactive.Include);
            if (oldCity != null)
                Undo.DestroyObjectImmediate(oldCity.gameObject);

            GameObject cityObj = new GameObject("CityMapGenerator");
            Undo.RegisterCreatedObjectUndo(cityObj, "Create Fresh CityMapGenerator");
            CityMapGenerator city = cityObj.AddComponent<CityMapGenerator>();

            // Ensure a bright, crisp sunny Directional Light exists
            Light sun = Object.FindAnyObjectByType<Light>();
            if (sun == null)
            {
                GameObject sunObj = new GameObject("Directional Light");
                sun = sunObj.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            if (sun.type == LightType.Directional)
            {
                sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
                sun.color = new Color(1.0f, 0.97f, 0.90f);
                sun.intensity = 1.25f;
                sun.shadows = LightShadows.Soft;
            }

            // 1. Bind curated DOLLHOUSE furniture + CityBuilder vehicles/parks/skyscrapers
            AutoBindCityAssets(city);

            // 2. Create/assign LootChest prefab & Zombie prefabs
            EnsureLootChestAndZombies(out GameObject chestPrefab, out GameObject[] zombies);
            city.lootChestPrefab = chestPrefab;
            city.maxLootChests = 16;
            city.zombiePrefabs = zombies;
            city.zombieCount = 22;

            // 3. Ensure Playtest Player with GrapplingHook + Canvas
            GameObject player = EnsurePlaytestPlayer(activeScene);
            if (player != null)
            {
                city.playerTransform = player.transform;
                city.teleportPlayerOnGenerate = true;
            }

            DisableLegacySceneHelpers(activeScene, player);

            city.showHUD = false;
            city.buildNavMeshOnGenerate = true;
            city.GenerateRandomCity();

            if (player != null)
                city.TeleportPlayerToSpawn();

            EditorUtility.SetDirty(city);
            EditorSceneManager.MarkSceneDirty(activeScene);
            Selection.activeGameObject = city.gameObject;

            Debug.Log("[CityMapGen] Fresh Organic City Playtest ready! Press Play -> 1: Weapon, 2: Grapple Hook, E: Open Chest, F1: Seed HUD, F5: New Random City.");
        }

        [MenuItem("Tools/City Map/Generate Random City", false, 20)]
        public static void GenerateRandomCityMenu()
        {
            CityMapGenerator city = FindOrCreateCityGenerator();
            if (city.modularKit == null || city.modularKit.sofas == null || city.modularKit.sofas.Length == 0)
                AutoBindCityAssets(city);
            city.useFixedSeed = false;
            city.GenerateRandomCity();
            Selection.activeGameObject = city.gameObject;
        }

        [MenuItem("Tools/City Map/Regenerate Current City Seed", false, 21)]
        public static void RegenerateCurrentSeed()
        {
            CityMapGenerator city = Object.FindAnyObjectByType<CityMapGenerator>();
            if (city == null)
            {
                Debug.LogWarning("[CityMapGen] No CityMapGenerator found in the active scene.");
                return;
            }
            city.RegenerateCurrentSeed();
            Selection.activeGameObject = city.gameObject;
        }

        [MenuItem("Tools/City Map/Copy Current City Seed", false, 22)]
        public static void CopyCurrentSeed()
        {
            CityMapGenerator city = Object.FindAnyObjectByType<CityMapGenerator>();
            if (city == null)
            {
                Debug.LogWarning("[CityMapGen] No CityMapGenerator found in the active scene.");
                return;
            }
            GUIUtility.systemCopyBuffer = city.LastGeneratedSeed.ToString();
            Debug.Log($"[CityMapGen] Copied seed '{city.LastGeneratedSeed}' to clipboard.");
        }

        [MenuItem("Tools/City Map/Floor Presets/1. Create Template - Wide (3x3 - 12x12m)", false, 40)]
        public static void CreateWideFloorTemplate()
        {
            CreateFloorPresetTemplate(FloorSizeType.Wide_3x3);
        }

        [MenuItem("Tools/City Map/Floor Presets/2. Create Template - Narrow (2x3 - 8x12m)", false, 41)]
        public static void CreateNarrowFloorTemplate()
        {
            CreateFloorPresetTemplate(FloorSizeType.Narrow_2x3);
        }

        [MenuItem("Tools/City Map/Floor Presets/3. Save Selected Template As Preset", false, 42)]
        public static void SaveSelectedTemplateAsPreset()
        {
            GameObject selected = Selection.activeGameObject;
            FloorInteriorPreset presetComp = null;

            if (selected != null)
            {
                presetComp = selected.GetComponentInParent<FloorInteriorPreset>();
                if (presetComp == null)
                    presetComp = selected.GetComponentInChildren<FloorInteriorPreset>(true);
            }

            if (presetComp == null)
                presetComp = Object.FindAnyObjectByType<FloorInteriorPreset>();

            if (presetComp == null)
            {
                EditorUtility.DisplayDialog(
                    "Template Not Found",
                    "Önce 'Tools > City Map > Floor Presets > Create Template' ile bir kat şablonu oluşturup InteriorContent içini döşeyin.",
                    "Tamam");
                return;
            }

            string subFolder = presetComp.floorSize == FloorSizeType.Wide_3x3 ? "Wide" : "Narrow";
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "MapGen");
            EnsureFolder(PrefabFolder, "FloorPresets");
            EnsureFolder(FloorPresetsRoot, subFolder);

            string targetDir = $"{FloorPresetsRoot}/{subFolder}";
            int existingCount = AssetDatabase.FindAssets("t:Prefab", new[] { targetDir }).Length;
            string defaultName = $"{subFolder}_Preset_{(existingCount + 1):00}";

            string savePath = EditorUtility.SaveFilePanelInProject(
                "Save Floor Interior Preset",
                defaultName,
                "prefab",
                $"Select where to save this {subFolder} floor preset prefab:",
                targetDir);

            if (string.IsNullOrEmpty(savePath))
                return;

            // Clone ONLY InteriorContent (zero guide objects!) at origin and save as clean prefab
            GameObject tempCopy = Object.Instantiate(presetComp.gameObject);
            tempCopy.name = System.IO.Path.GetFileNameWithoutExtension(savePath);
            tempCopy.transform.SetParent(null, false);
            tempCopy.transform.position = Vector3.zero;
            tempCopy.transform.rotation = Quaternion.identity;
            tempCopy.transform.localScale = Vector3.one;

            PrefabUtility.SaveAsPrefabAsset(tempCopy, savePath);
            Object.DestroyImmediate(tempCopy);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            ReloadSavedFloorPresetsMenu();
            Debug.Log($"[CityMapGen] Saved floor preset to '{savePath}' and updated CityMapGenerator!");
        }

        [MenuItem("Tools/City Map/Floor Presets/4. Reload All Saved Presets Into CityMapGenerator", false, 43)]
        public static void ReloadSavedFloorPresetsMenu()
        {
            CityMapGenerator city = Object.FindAnyObjectByType<CityMapGenerator>(FindObjectsInactive.Include);
            if (city == null)
            {
                Debug.Log("[CityMapGen] Preset saved! Open a scene with CityMapGenerator to use it.");
                return;
            }

            BindSavedFloorPresets(city);
            EditorUtility.SetDirty(city);
            Debug.Log($"[CityMapGen] Loaded Floor Presets -> Wide (3x3): {city.modularKit.wideFloorPresets.Length}, Narrow (2x3): {city.modularKit.narrowFloorPresets.Length}");
        }

        private static void CreateFloorPresetTemplate(FloorSizeType sizeType)
        {
            int cellsX = sizeType == FloorSizeType.Wide_3x3 ? 3 : 2;
            int cellsZ = 3;
            float width = cellsX * CityBuildingBuilder.ModuleWidth;
            float depth = cellsZ * CityBuildingBuilder.ModuleWidth;
            float halfW = width * 0.5f;
            float halfD = depth * 0.5f;
            float h = CityBuildingBuilder.StoryHeight;

            // Place off to the side if a city exists in the scene so it never overlaps the city
            Vector3 spawnPos = Object.FindAnyObjectByType<CityMapGenerator>() != null
                ? new Vector3(0f, 0f, 130f)
                : Vector3.zero;

            string rootName = sizeType == FloorSizeType.Wide_3x3 ? "TEMPLATE_Wide_3x3" : "TEMPLATE_Narrow_2x3";
            GameObject existing = GameObject.Find(rootName);
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            GameObject root = new GameObject(rootName);
            Undo.RegisterCreatedObjectUndo(root, "Create Floor Preset Template");
            root.transform.position = spawnPos;

            // 1. Visual authoring guide (NEVER saved into the preset prefab!)
            Transform guide = new GameObject("__GUIDE_DO_NOT_EDIT__").transform;
            guide.SetParent(root.transform, false);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material matFloor = MakeGuideMat(shader, new Color(0.64f, 0.48f, 0.32f));
            Material matWall = MakeGuideMat(shader, new Color(0.82f, 0.84f, 0.88f));
            Material matStairNoGo = MakeGuideMat(shader, new Color(0.88f, 0.22f, 0.20f));
            Material matDoorZone = MakeGuideMat(shader, new Color(0.22f, 0.78f, 0.32f));

            // Floor top sits cleanly at local y = 0.0
            MakeGuideBox(guide, "GuideFloor", new Vector3(0f, -0.06f, 0f), new Vector3(width, 0.12f, depth), matFloor);

            // Back (North +Z) and Left (West -X) full-height reference walls; Front (-Z) & Right (+X) low cutaway walls so you can see inside easily!
            float t = 0.22f;
            MakeGuideBox(guide, "GuideWall_West_Full", new Vector3(-halfW, h * 0.5f, 0f), new Vector3(t, h, depth), matWall);
            MakeGuideBox(guide, "GuideWall_East_Low", new Vector3(halfW, 0.55f, 0f), new Vector3(t, 1.1f, depth), matWall);
            MakeGuideBox(guide, "GuideWall_North_Low", new Vector3(0f, 0.55f, halfD), new Vector3(width, 1.1f, t), matWall);
            MakeGuideBox(guide, "GuideWall_South_Low", new Vector3(0f, 0.55f, -halfD), new Vector3(width, 1.1f, t), matWall);

            // Ceiling height reference frame (y = 3.2m)
            MakeGuideBox(guide, "GuideCeilingRim_N", new Vector3(0f, h, halfD), new Vector3(width, 0.10f, 0.10f), matWall);
            MakeGuideBox(guide, "GuideCeilingRim_S", new Vector3(0f, h, -halfD), new Vector3(width, 0.10f, 0.10f), matWall);
            MakeGuideBox(guide, "GuideCeilingRim_E", new Vector3(halfW, h, 0f), new Vector3(0.10f, 0.10f, depth), matWall);

            // RED NO-GO ZONE: Exact West stairwell & landing strip (x in [-halfW+0.14 .. -halfW+2.34])
            const float stairW = 2.2f;
            float stairCenterX = -halfW + 0.14f + stairW * 0.5f;
            MakeGuideBox(guide, "RED_STAIRWELL_NO_FURNITURE_STRIP", new Vector3(stairCenterX, 0.03f, 0f), new Vector3(stairW, 0.06f, depth - 0.28f), matStairNoGo);
            MakeGuideBox(guide, "RED_STAIR_HOLE_VOLUME", new Vector3(stairCenterX, h * 0.5f, 0f), new Vector3(stairW - 0.15f, h - 0.2f, 5.2f), matStairNoGo);

            // GREEN DOORWAY ZONES: Exact South (-Z) and North (+Z) ground-floor door clearances (cell 1: x=0 on Wide, x=+2 on Narrow)
            float doorX = -halfW + CityBuildingBuilder.ModuleWidth * 1.5f;
            MakeGuideBox(guide, "GREEN_FRONT_DOOR_KEEP_CLEAR", new Vector3(doorX, 0.03f, -halfD + 1.0f), new Vector3(2.1f, 0.06f, 1.8f), matDoorZone);
            MakeGuideBox(guide, "GREEN_BACK_DOOR_KEEP_CLEAR", new Vector3(doorX, 0.03f, halfD - 1.0f), new Vector3(2.1f, 0.06f, 1.8f), matDoorZone);

            // 2. InteriorContent (THIS is where you place DOLLHOUSE furniture & what gets saved as the Prefab!)
            GameObject content = new GameObject("InteriorContent");
            content.transform.SetParent(root.transform, false);
            content.transform.localPosition = Vector3.zero;
            FloorInteriorPreset meta = content.AddComponent<FloorInteriorPreset>();
            meta.floorSize = sizeType;
            meta.allowedFloors = FloorLevelRule.AnyFloor;
            meta.weight = 1;

            // Default movable LootAnchor (shows as a gold wireframe chest in Scene View)
            GameObject lootAnchor = new GameObject(LowPolyModels.LootAnchorName);
            lootAnchor.transform.SetParent(content.transform, false);
            lootAnchor.transform.localPosition = new Vector3(halfW - 1.5f, 0f, 0f);

            Selection.activeGameObject = content;
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.FrameSelected();

            Debug.Log($"[CityMapGen] Created {rootName}! Drag DOLLHOUSE prefabs into 'InteriorContent' (avoid RED stairwell & GREEN doors), then run 'Tools > City Map > Floor Presets > 3. Save Selected Template As Preset'.");
        }

        private static Material MakeGuideMat(Shader shader, Color color)
        {
            Material m = new Material(shader) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            return m;
        }

        private static void MakeGuideBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = name;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            c.transform.localScale = scale;
            c.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void BindSavedFloorPresets(CityMapGenerator city)
        {
            if (city.modularKit == null) city.modularKit = new ModularBuildingKit();
            city.modularKit.wideFloorPresets = LoadAllPrefabsInFolder($"{FloorPresetsRoot}/Wide");
            city.modularKit.narrowFloorPresets = LoadAllPrefabsInFolder($"{FloorPresetsRoot}/Narrow");
        }

        private static GameObject[] LoadAllPrefabsInFolder(string folder)
        {
            List<GameObject> list = new List<GameObject>();
            if (!AssetDatabase.IsValidFolder(folder)) return list.ToArray();

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (p != null) list.Add(p);
            }
            return list.ToArray();
        }

        private static bool IsProtectedTeammateScene(Scene scene)
        {
            string name = scene.name;
            return name == "Burak" || name == "Riza" || name == "Main_Scene";
        }

        private static void EnsureLootChestAndZombies(out GameObject chestPrefab, out GameObject[] zombiesOut)
        {
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "MapGen");
            EnsureFolder(PrefabFolder, "Assets");

            Dictionary<Material, Material> savedMaterials = new Dictionary<Material, Material>();
            GameObject tempChest = LowPolyModels.CreateLootChest(Vector3.zero, Quaternion.identity, null);
            PopulateChestLootTable(tempChest.GetComponent<LootChest>());
            chestPrefab = SaveAsPrefab("LootChest", tempChest, savedMaterials);

            List<GameObject> zombies = new List<GameObject>();
            if (AssetDatabase.IsValidFolder("Assets/Prefabs/Zombie"))
            {
                string[] zombieGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Zombie" });
                foreach (string guid in zombieGuids)
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    if (prefab != null) zombies.Add(prefab);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            zombiesOut = zombies.ToArray();
        }

        private static CityMapGenerator FindOrCreateCityGenerator()
        {
            CityMapGenerator city = Object.FindAnyObjectByType<CityMapGenerator>(FindObjectsInactive.Include);
            if (city == null)
            {
                GameObject obj = new GameObject("CityMapGenerator");
                Undo.RegisterCreatedObjectUndo(obj, "Create CityMapGenerator");
                city = obj.AddComponent<CityMapGenerator>();
            }
            return city;
        }

        private static void AutoBindCityAssets(CityMapGenerator city)
        {
            if (city.modularKit == null) city.modularKit = new ModularBuildingKit();

            // 0. Bind any custom saved Wide (3x3) and Narrow (2x3) Floor Presets first!
            BindSavedFloorPresets(city);

            // 1. Bind curated DOLLHOUSE (LowPolyInteriorsFree) fallback furniture slots
            city.modularKit.sofas = FindPrefabsMatching($"{DollhouseRoot}/04_Seating", "Sofa");
            city.modularKit.armchairs = FindPrefabsMatching($"{DollhouseRoot}/04_Seating", "Armchair");
            city.modularKit.chairs = FindPrefabsMatching($"{DollhouseRoot}/04_Seating", "Chair");
            city.modularKit.coffeeTables = FindPrefabsMatching($"{DollhouseRoot}/05_Tables", "Coffee");
            city.modularKit.diningTables = FindPrefabsMatching($"{DollhouseRoot}/05_Tables", "Dining");
            city.modularKit.tvUnits = FindPrefabsMatching($"{DollhouseRoot}/06_Storage", "TVUnit");
            city.modularKit.bookcases = FindPrefabsMatching($"{DollhouseRoot}/06_Storage", "Bookcase");
            city.modularKit.wardrobes = FindPrefabsMatching($"{DollhouseRoot}/06_Storage", "Wardrobe");
            city.modularKit.drawers = FindPrefabsMatching($"{DollhouseRoot}/06_Storage", "Drawers", "Sideboard", "Cabinet");
            city.modularKit.beds = FindPrefabsMatching($"{DollhouseRoot}/07_Bedroom", "Double", "Bunk");
            city.modularKit.nightstands = FindPrefabsMatching($"{DollhouseRoot}/07_Bedroom", "Nightstand");
            city.modularKit.officeDesks = FindPrefabsMatching($"{DollhouseRoot}/19_Office", "Desk");
            city.modularKit.officeChairs = FindPrefabsMatching($"{DollhouseRoot}/19_Office", "ChairTask");
            city.modularKit.fileCabinets = FindPrefabsMatching($"{DollhouseRoot}/19_Office", "FileCabinet");
            city.modularKit.monitors = FindPrefabsMatching($"{DollhouseRoot}/17_Electronics", "Monitor");
            city.modularKit.kitchenCounters = FindPrefabsMatching($"{DollhouseRoot}/08_Kitchen", "Base", "SinkBase", "Island");
            city.modularKit.fridges = FindPrefabsMatching($"{DollhouseRoot}/09_Appliances", "Fridge");
            city.modularKit.ovens = FindPrefabsMatching($"{DollhouseRoot}/09_Appliances", "Oven");
            city.modularKit.shelves = FindPrefabsMatching($"{DollhouseRoot}/06_Storage", "Shelving", "Cabinet");
            city.modularKit.storageBoxes = FindPrefabsMatching($"{DollhouseRoot}/06_Storage", "Box");
            city.modularKit.tallPlants = FindPrefabsMatching($"{DollhouseRoot}/15_Plants", "FiddleLeaf", "Monstera", "RubberPlant", "SnakePlant");

            // 2. Bind CityBuilder (dglopez 65 models) vehicles, trees, parks, and optional landmarks
            List<GameObject> skyscrapers = new List<GameObject>();
            List<GameObject> monuments = new List<GameObject>();
            List<GameObject> parks = new List<GameObject>();

            if (AssetDatabase.IsValidFolder($"{CityBuilderRoot}/Buildings"))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { $"{CityBuilderRoot}/Buildings" }))
                {
                    GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    if (model == null) continue;
                    string n = model.name;

                    if (n.StartsWith("Monument_")) monuments.Add(model);
                    else if (n.StartsWith("Park_") || n.StartsWith("Transit_")) parks.Add(model);
                    else if (!n.StartsWith("Solar_") && !n.StartsWith("Wind_")) skyscrapers.Add(model);
                }
            }
            city.skyscraperPrefabs = skyscrapers.ToArray();
            city.monumentPrefabs = monuments.ToArray();
            city.parkPrefabs = parks.ToArray();

            List<GameObject> trees = new List<GameObject>();
            if (AssetDatabase.IsValidFolder($"{CityBuilderRoot}/Terrain"))
            {
                foreach (string guid in AssetDatabase.FindAssets("Tree t:Model", new[] { $"{CityBuilderRoot}/Terrain" }))
                {
                    GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    if (model != null) trees.Add(model);
                }
            }
            city.treePrefabs = trees.ToArray();

            List<GameObject> vehicles = new List<GameObject>();
            if (AssetDatabase.IsValidFolder($"{CityBuilderRoot}/Vehicles"))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { $"{CityBuilderRoot}/Vehicles" }))
                {
                    GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    if (model != null) vehicles.Add(model);
                }
            }
            city.vehiclePrefabs = vehicles.ToArray();

            Debug.Log($"[CityMapGen] Bound DOLLHOUSE rooms (Sofas:{city.modularKit.sofas.Length}, Beds:{city.modularKit.beds.Length}, Desks:{city.modularKit.officeDesks.Length}, Plants:{city.modularKit.tallPlants.Length}) + CityBuilder (Vehicles:{vehicles.Count}, Skyscrapers:{skyscrapers.Count}, Trees:{trees.Count})");
        }

        private static GameObject[] FindPrefabsMatching(string folder, params string[] keywords)
        {
            List<GameObject> results = new List<GameObject>();
            if (!AssetDatabase.IsValidFolder(folder)) return results.ToArray();

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (p == null) continue;

                foreach (string kw in keywords)
                {
                    if (p.name.IndexOf(kw, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        results.Add(p);
                        break;
                    }
                }
            }
            return results.ToArray();
        }

        private static void PopulateChestLootTable(LootChest chest)
        {
            if (chest == null) return;

            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/Items" });
            if (itemGuids.Length == 0) return;

            SerializedObject so = new SerializedObject(chest);
            SerializedProperty table = so.FindProperty("lootTable");
            if (table == null) return;

            table.ClearArray();
            for (int i = 0; i < itemGuids.Length; i++)
            {
                ItemDefinition def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(itemGuids[i]));
                if (def == null) continue;

                int idx = table.arraySize;
                table.InsertArrayElementAtIndex(idx);
                SerializedProperty entry = table.GetArrayElementAtIndex(idx);
                entry.FindPropertyRelative("item").objectReferenceValue = def;
                entry.FindPropertyRelative("chance").floatValue = (idx == 0) ? 100f : 80f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject EnsurePlaytestPlayer(Scene targetScene)
        {
            foreach (GameObject root in targetScene.GetRootGameObjects())
            {
                if (root.CompareTag("Player") && root.GetComponentInChildren<GrapplingHook>(true) != null)
                {
                    ConfigurePlaytestPlayer(root);
                    return root;
                }
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BurakScenePath) == null)
            {
                Debug.LogWarning($"[CityMapGen] Could not find '{BurakScenePath}' to copy Player with GrapplingHook.");
                return null;
            }

            Scene burakScene = EditorSceneManager.OpenScene(BurakScenePath, OpenSceneMode.Additive);
            GameObject importedPlayer = null;
            bool targetHasCanvas = HasRootComponent<Canvas>(targetScene);
            bool targetHasEventSystem = HasRootNamed(targetScene, "EventSystem");

            try
            {
                foreach (GameObject root in targetScene.GetRootGameObjects())
                {
                    if (root.CompareTag("Player"))
                        root.SetActive(false);
                }

                List<GameObject> toMove = new List<GameObject>();
                foreach (GameObject root in burakScene.GetRootGameObjects())
                {
                    if (root.CompareTag("Player"))
                    {
                        toMove.Add(root);
                        importedPlayer = root;
                    }
                    else if (!targetHasCanvas && root.GetComponent<Canvas>() != null)
                    {
                        toMove.Add(root);
                    }
                    else if (!targetHasEventSystem && root.name == "EventSystem")
                    {
                        toMove.Add(root);
                    }
                }

                foreach (GameObject obj in toMove)
                    SceneManager.MoveGameObjectToScene(obj, targetScene);
            }
            finally
            {
                EditorSceneManager.CloseScene(burakScene, true);
            }

            if (importedPlayer != null)
                ConfigurePlaytestPlayer(importedPlayer);

            return importedPlayer;
        }

        private static void ConfigurePlaytestPlayer(GameObject player)
        {
            if (player.GetComponent<PlayerHealth>() == null)
                player.AddComponent<PlayerHealth>();

            if (player.GetComponent<PlayerInventory>() == null)
                player.AddComponent<PlayerInventory>();

            if (player.GetComponent<PlayerChestInteraction>() == null)
                player.AddComponent<PlayerChestInteraction>();

            GrapplingHook hook = player.GetComponentInChildren<GrapplingHook>(true);
            if (hook != null)
            {
                SerializedObject so = new SerializedObject(hook);
                SerializedProperty maxDist = so.FindProperty("maxGrappleDistance");
                if (maxDist != null && (maxDist.floatValue > 100f || maxDist.floatValue < 20f))
                    maxDist.floatValue = 38f;

                int grappleLayer = LayerMask.NameToLayer("Grappleable");
                SerializedProperty maskProp = so.FindProperty("whatIsGrappleable");
                if (maskProp != null && grappleLayer >= 0)
                    maskProp.intValue = 1 << grappleLayer;

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Camera playerCam = player.GetComponentInChildren<Camera>(true);
            if (playerCam != null && playerCam.farClipPlane < 1000f)
                playerCam.farClipPlane = 1000f;
        }

        private static void DisableLegacySceneHelpers(Scene targetScene, GameObject player)
        {
            foreach (GameObject root in targetScene.GetRootGameObjects())
            {
                if (player != null && root == player) continue;

                if (root.name == "Ground" || root.name == "Chest" || root.name == "Chest (1)")
                    root.SetActive(false);

                if (player != null && root.GetComponent<Camera>() != null)
                    root.SetActive(false);
            }
        }

        private static bool HasRootComponent<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.GetComponent<T>() != null) return true;
            return false;
        }

        private static bool HasRootNamed(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return true;
            return false;
        }

        private static GameObject SaveAsPrefab(
            string name,
            GameObject tempObj,
            Dictionary<Material, Material> matCache)
        {
            foreach (MeshRenderer mr in tempObj.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material mat = mr.sharedMaterial;
                if (mat == null || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mat))) continue;

                if (!matCache.TryGetValue(mat, out Material assetMat))
                {
                    Color c = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
                    string hex = ColorUtility.ToHtmlStringRGB(c);
                    string matPath = $"{AssetFolder}/Mat_{hex}.mat";
                    assetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (assetMat == null)
                    {
                        assetMat = new Material(mat);
                        AssetDatabase.CreateAsset(assetMat, matPath);
                    }
                    matCache[mat] = assetMat;
                }
                mr.sharedMaterial = assetMat;
            }

            string prefabPath = $"{PrefabFolder}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tempObj, prefabPath);
            Object.DestroyImmediate(tempObj);
            return prefab;
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
