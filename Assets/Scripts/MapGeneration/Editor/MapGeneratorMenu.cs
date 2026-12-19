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
        private const string BurakScenePath = "Assets/Scenes/Burak.unity";

        [MenuItem("Tools/LowPoly Map/Setup Full Playtest (Player + Hook + Chests + Zombies)")]
        public static void SetupFullPlaytest()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (IsProtectedTeammateScene(activeScene))
            {
                EditorUtility.DisplayDialog(
                    "Protected Scene",
                    $"'{activeScene.name}' is a shared/teammate scene. Please open 'Utku' or 'MapGen' scene first so teammate scenes stay untouched.",
                    "OK");
                return;
            }

            MapGenerator generator = FindOrCreateGenerator();

            // 1. Create & assign LootChest prefab + existing Zombie prefabs
            AssignChestsAndZombiesInternal(generator);

            // 2. Ensure the scene has a Player with GrapplingHook (cloned from Burak.unity without saving Burak.unity)
            GameObject player = EnsurePlaytestPlayer(activeScene);
            if (player != null)
            {
                generator.playerTransform = player.transform;
                generator.teleportPlayerOnGenerate = true;
            }

            // Disable old standalone flat Ground or extra free-cam Main Camera if present
            DisableLegacySceneHelpers(activeScene, player);

            generator.showHUD = false;
            generator.buildNavMeshOnGenerate = true;
            generator.GenerateRandomMap();

            if (player != null)
                generator.TeleportPlayerToSpawn();

            EditorUtility.SetDirty(generator);
            EditorSceneManager.MarkSceneDirty(activeScene);
            Selection.activeGameObject = generator.gameObject;

            Debug.Log("[LowPolyMapGen] Playtest ready! Press Play -> Slot 1: Weapon, Slot 2: Grappling Hook, E: Open Chest, F1: Seed HUD, F5: New Random Map.");
        }

        [MenuItem("Tools/LowPoly Map/Assign Chest & Zombie Prefabs Only")]
        public static void AssignChestsAndZombiesOnly()
        {
            MapGenerator generator = FindOrCreateGenerator();
            AssignChestsAndZombiesInternal(generator);
            generator.RegenerateCurrentSeed();
            EditorUtility.SetDirty(generator);
            Selection.activeGameObject = generator.gameObject;
        }

        [MenuItem("Tools/LowPoly Map/Add MapGenerator To Current Scene (Player Safe)")]
        public static void AddToCurrentScene()
        {
            MapGenerator generator = FindOrCreateGenerator();
            generator.GenerateRandomMap();
            Selection.activeGameObject = generator.gameObject;
        }

        [MenuItem("Tools/LowPoly Map/Setup Free-Cam Preview Scene")]
        public static void SetupPreviewScene()
        {
            MapGenerator generator = FindOrCreateGenerator();

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 130f, -200f);
                cam.transform.LookAt(new Vector3(0f, 15f, 0f));
                cam.farClipPlane = 1200f;

                if (cam.GetComponent<FlyCamera>() == null)
                    cam.gameObject.AddComponent<FlyCamera>();
            }

            generator.showHUD = true;
            generator.GenerateRandomMap();
            Selection.activeGameObject = generator.gameObject;
        }

        [MenuItem("Tools/LowPoly Map/Generate Random Map")]
        public static void GenerateRandomMap()
        {
            MapGenerator generator = FindOrCreateGenerator();
            generator.useFixedSeed = false;
            generator.GenerateRandomMap();
            Selection.activeGameObject = generator.gameObject;
        }

        [MenuItem("Tools/LowPoly Map/Regenerate Current Seed")]
        public static void RegenerateCurrentSeed()
        {
            MapGenerator generator = Object.FindAnyObjectByType<MapGenerator>();
            if (generator == null)
            {
                Debug.LogWarning("[LowPolyMapGen] No MapGenerator found in the active scene.");
                return;
            }
            generator.RegenerateCurrentSeed();
            Selection.activeGameObject = generator.gameObject;
        }

        [MenuItem("Tools/LowPoly Map/Copy Current Seed")]
        public static void CopyCurrentSeed()
        {
            MapGenerator generator = Object.FindAnyObjectByType<MapGenerator>();
            if (generator == null)
            {
                Debug.LogWarning("[LowPolyMapGen] No MapGenerator found in the active scene.");
                return;
            }
            GUIUtility.systemCopyBuffer = generator.LastGeneratedSeed.ToString();
            Debug.Log($"[LowPolyMapGen] Copied seed '{generator.LastGeneratedSeed}' to clipboard.");
        }

        [MenuItem("Tools/LowPoly Map/Create & Assign Default Prefabs")]
        public static void CreateAndAssignDefaultPrefabs()
        {
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "MapGen");
            EnsureFolder(PrefabFolder, "Assets");

            int grappleLayer = LayerMask.NameToLayer("Grappleable");

            Dictionary<Mesh, Mesh> savedMeshes = new Dictionary<Mesh, Mesh>();
            Dictionary<Material, Material> savedMaterials = new Dictionary<Material, Material>();

            GameObject cabin = SaveAsPrefab("Cabin", LowPolyModels.CreateStructure(StructureType.Cabin, Vector3.zero, Quaternion.identity, null), savedMeshes, savedMaterials, grappleLayer);
            GameObject house = SaveAsPrefab("House", LowPolyModels.CreateStructure(StructureType.House, Vector3.zero, Quaternion.identity, null), savedMeshes, savedMaterials, grappleLayer);
            GameObject barn = SaveAsPrefab("Barn", LowPolyModels.CreateStructure(StructureType.Barn, Vector3.zero, Quaternion.identity, null), savedMeshes, savedMaterials, grappleLayer);
            GameObject camp = SaveAsPrefab("Camp", LowPolyModels.CreateStructure(StructureType.Camp, Vector3.zero, Quaternion.identity, null), savedMeshes, savedMaterials, grappleLayer);
            GameObject watchtower = SaveAsPrefab("Watchtower", LowPolyModels.CreateStructure(StructureType.Watchtower, Vector3.zero, Quaternion.identity, null), savedMeshes, savedMaterials, grappleLayer);
            GameObject outpost = SaveAsPrefab("Outpost", LowPolyModels.CreateStructure(StructureType.Outpost, Vector3.zero, Quaternion.identity, null), savedMeshes, savedMaterials, grappleLayer);
            GameObject stoneArch = SaveAsPrefab("StoneArch", LowPolyModels.CreateStructure(StructureType.StoneArch, Vector3.zero, Quaternion.identity, null), savedMeshes, savedMaterials, grappleLayer);
            GameObject rockPillar = SaveAsPrefab("RockPillar", LowPolyModels.CreateStructure(StructureType.RockPillar, Vector3.zero, Quaternion.identity, null), savedMeshes, savedMaterials, grappleLayer);
            GameObject grapplePole = SaveAsPrefab("GrapplePole", LowPolyModels.CreateStructure(StructureType.GrapplePole, Vector3.zero, Quaternion.identity, null), savedMeshes, savedMaterials, grappleLayer);

            GameObject pine = SaveAsPrefab("PineTree", LowPolyModels.CreatePineTree(Vector3.zero, Quaternion.identity, 1f, null), savedMeshes, savedMaterials, grappleLayer);
            GameObject oak = SaveAsPrefab("OakTree", LowPolyModels.CreateOakTree(Vector3.zero, Quaternion.identity, 1f, null), savedMeshes, savedMaterials, grappleLayer);
            GameObject rock = SaveAsPrefab("Rock", LowPolyModels.CreateRock(Vector3.zero, Quaternion.identity, Vector3.one, null), savedMeshes, savedMaterials, grappleLayer);
            // Bushes remain on Default layer with no collider
            GameObject bush = SaveAsPrefab("Bush", LowPolyModels.CreateBush(Vector3.zero, Quaternion.identity, 1f, null), savedMeshes, savedMaterials, -1);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            MapGenerator generator = Object.FindAnyObjectByType<MapGenerator>();
            if (generator != null)
            {
                Undo.RecordObject(generator, "Assign Default Prefabs");
                generator.cabinPrefabs = new[] { cabin };
                generator.housePrefabs = new[] { house };
                generator.barnPrefabs = new[] { barn };
                generator.campPrefabs = new[] { camp };
                generator.watchtowerPrefabs = new[] { watchtower };
                generator.outpostPrefabs = new[] { outpost };
                generator.stoneArchPrefabs = new[] { stoneArch };
                generator.rockPillarPrefabs = new[] { rockPillar };
                generator.grapplePolePrefabs = new[] { grapplePole };
                generator.pineTreePrefabs = new[] { pine };
                generator.oakTreePrefabs = new[] { oak };
                generator.rockPrefabs = new[] { rock };
                generator.bushPrefabs = new[] { bush };
                EditorUtility.SetDirty(generator);
                Selection.activeGameObject = generator.gameObject;
            }

            Debug.Log($"[LowPolyMapGen] Saved 13 grapple-ready prefabs to '{PrefabFolder}' and assigned them to MapGenerator.");
        }

        private static bool IsProtectedTeammateScene(Scene scene)
        {
            string name = scene.name;
            return name == "Burak" || name == "Riza" || name == "Main_Scene";
        }

        private static void AssignChestsAndZombiesInternal(MapGenerator generator)
        {
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "MapGen");
            EnsureFolder(PrefabFolder, "Assets");

            // 1. Build or update Low-Poly LootChest prefab populated with Assets/Items/*
            Dictionary<Mesh, Mesh> savedMeshes = new Dictionary<Mesh, Mesh>();
            Dictionary<Material, Material> savedMaterials = new Dictionary<Material, Material>();
            GameObject tempChest = LowPolyModels.CreateLootChest(Vector3.zero, Quaternion.identity, null);
            PopulateChestLootTable(tempChest.GetComponent<LootChest>());
            GameObject chestPrefab = SaveAsPrefab("LootChest", tempChest, savedMeshes, savedMaterials, -1);

            // 2. Discover existing Zombie prefabs from Assets/Prefabs/Zombie
            List<GameObject> zombies = new List<GameObject>();
            string[] zombieGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Zombie" });
            foreach (string guid in zombieGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null) zombies.Add(prefab);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Undo.RecordObject(generator, "Assign Chest and Zombie Prefabs");
            generator.lootChestPrefab = chestPrefab;
            generator.maxLootChests = Mathf.Max(generator.maxLootChests, 10);
            generator.zombiePrefabs = zombies.ToArray();
            generator.zombieCount = Mathf.Max(generator.zombieCount, 15);
            EditorUtility.SetDirty(generator);

            Debug.Log($"[LowPolyMapGen] Assigned LootChest prefab and {zombies.Count} Zombie prefab(s) to MapGenerator.");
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
                string path = AssetDatabase.GUIDToAssetPath(itemGuids[i]);
                ItemDefinition def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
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
            // Check if targetScene already has a Player equipped with GrapplingHook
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
                Debug.LogWarning($"[LowPolyMapGen] Could not find '{BurakScenePath}' to copy Player with GrapplingHook.");
                return null;
            }

            // Open Burak.unity additively, move copies of Player/Canvas/EventSystem into targetScene, then close Burak.unity WITHOUT saving
            Scene burakScene = EditorSceneManager.OpenScene(BurakScenePath, OpenSceneMode.Additive);
            GameObject importedPlayer = null;
            bool targetHasCanvas = HasRootComponent<Canvas>(targetScene);
            bool targetHasEventSystem = HasRootNamed(targetScene, "EventSystem");

            try
            {
                // Disable any older Player in targetScene (without GrapplingHook) so there are not two Players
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
                // Always close Burak.unity without saving so it stays 100% untouched on disk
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

            // Tune GrapplingHook on this scene's Player instance to 38m (comfortable for our natural map without editing GrapplingHook.cs)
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

            // Ensure Player's camera far clip plane is wide enough for the 350m island
            Camera playerCam = player.GetComponentInChildren<Camera>(true);
            if (playerCam != null && playerCam.farClipPlane < 1000f)
                playerCam.farClipPlane = 1000f;
        }

        private static void DisableLegacySceneHelpers(Scene targetScene, GameObject player)
        {
            foreach (GameObject root in targetScene.GetRootGameObjects())
            {
                if (player != null && root == player) continue;

                // Disable old flat test ground or standalone Main Camera (since Player has its own FPS camera)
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

        private static MapGenerator FindOrCreateGenerator()
        {
            MapGenerator generator = Object.FindAnyObjectByType<MapGenerator>();
            if (generator == null)
            {
                GameObject obj = new GameObject("MapGenerator");
                Undo.RegisterCreatedObjectUndo(obj, "Create MapGenerator");
                generator = obj.AddComponent<MapGenerator>();
            }
            return generator;
        }

        private static GameObject SaveAsPrefab(
            string name,
            GameObject tempObj,
            Dictionary<Mesh, Mesh> meshCache,
            Dictionary<Material, Material> matCache,
            int layer)
        {
            if (layer >= 0)
                LowPolyModels.ApplyLayerRecursive(tempObj, layer);

            foreach (MeshFilter mf in tempObj.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(m))) continue;

                Mesh assetMesh = GetOrCreateSavedMesh(m, meshCache);
                mf.sharedMesh = assetMesh;

                MeshCollider mc = mf.GetComponent<MeshCollider>();
                if (mc != null && mc.sharedMesh == m)
                    mc.sharedMesh = assetMesh;
            }

            foreach (MeshCollider mc in tempObj.GetComponentsInChildren<MeshCollider>(true))
            {
                Mesh m = mc.sharedMesh;
                if (m == null || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(m))) continue;
                mc.sharedMesh = GetOrCreateSavedMesh(m, meshCache);
            }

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

        private static Mesh GetOrCreateSavedMesh(Mesh m, Dictionary<Mesh, Mesh> meshCache)
        {
            if (!meshCache.TryGetValue(m, out Mesh assetMesh))
            {
                string meshPath = $"{AssetFolder}/Mesh_{m.name}.asset";
                assetMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (assetMesh == null)
                {
                    assetMesh = Object.Instantiate(m);
                    AssetDatabase.CreateAsset(assetMesh, meshPath);
                }
                meshCache[m] = assetMesh;
            }
            return assetMesh;
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
