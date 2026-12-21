using System;
using System.Collections.Generic;
using UnityEngine;

namespace LowPolyMapGen
{
    public enum RoomTheme { LivingRoom, Office, Bedroom, Kitchen, StorageHall }

    public enum BuildingArchetype
    {
        CornerShop,
        SteppedApartment,
        DowntownOffice,
        CivicClocktower,
        CornerCafe,
        IndustrialLoft
    }

    [Serializable]
    public class ModularBuildingKit
    {
        [Header("Custom Floor Interior Presets (Used FIRST when assigned!)")]
        [Tooltip("Presets for Wide 3x3 (12m x 12m) floors. Saved under Assets/Prefabs/MapGen/FloorPresets/Wide.")]
        public GameObject[] wideFloorPresets;
        [Tooltip("Presets for Narrow 2x3 (8m x 12m) floors. Saved under Assets/Prefabs/MapGen/FloorPresets/Narrow.")]
        public GameObject[] narrowFloorPresets;

        [Header("Fallback DOLLHOUSE Furniture (Used only if a floor has no matching custom preset)")]
        public GameObject[] sofas;
        public GameObject[] armchairs;
        public GameObject[] chairs;
        public GameObject[] coffeeTables;
        public GameObject[] diningTables;
        public GameObject[] tvUnits;
        public GameObject[] bookcases;
        public GameObject[] wardrobes;
        public GameObject[] drawers;
        public GameObject[] beds;
        public GameObject[] nightstands;
        public GameObject[] officeDesks;
        public GameObject[] officeChairs;
        public GameObject[] fileCabinets;
        public GameObject[] monitors;
        public GameObject[] kitchenCounters;
        public GameObject[] fridges;
        public GameObject[] ovens;
        public GameObject[] shelves;
        public GameObject[] storageBoxes;
        public GameObject[] tallPlants;

        [Header("Optional Custom Exterior Wall Prefabs (4m x 3.2m)")]
        public GameObject wallDoor;
        public GameObject wallWindow;
        public GameObject wallSolid;
    }

    /// <summary>
    /// Builds 6 distinct, vibrant Low-Poly ENTERABLE architectural archetypes inspired by stylized
    /// modern cities (white cornice bands, striped shop awnings, stepped penthouses, clocktower,
    /// flower planters, twin rooftop AC units, zero-clipping wooden stairs, and DOLLHOUSE interiors).
    /// </summary>
    public static class CityBuildingBuilder
    {
        public const float ModuleWidth = 4f;
        public const float StoryHeight = 3.2f;

        private static Material _matNavy;
        private static Material _matTeal;
        private static Material _matSkyBlue;
        private static Material _matOchre;
        private static Material _matBrick;
        private static Material _matCream;
        private static Material _matSlate;
        private static Material _matWhiteCornice;
        private static Material _matWindowFrame;
        private static Material _matAwningOrange;
        private static Material _matAwningYellow;
        private static Material _matAwningRed;
        private static Material _matAwningWhite;
        private static Material _matSignBoard;
        private static Material _matDarkRoof;
        private static Material _matWoodFloor;
        private static Material _matTileFloor;
        private static Material _matCeiling;
        private static Material _matStairWood;
        private static Material _matStairRail;
        private static Material _matACGrey;
        private static Material _matPlanterGreen;
        private static Material _matClockFace;

        private static void EnsureMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_matNavy == null) _matNavy = MakeMat(shader, new Color(0.14f, 0.22f, 0.48f), 0.10f);
            if (_matTeal == null) _matTeal = MakeMat(shader, new Color(0.08f, 0.52f, 0.44f), 0.10f);
            if (_matSkyBlue == null) _matSkyBlue = MakeMat(shader, new Color(0.15f, 0.56f, 0.84f), 0.12f);
            if (_matOchre == null) _matOchre = MakeMat(shader, new Color(0.86f, 0.54f, 0.16f), 0.10f);
            if (_matBrick == null) _matBrick = MakeMat(shader, new Color(0.75f, 0.36f, 0.28f), 0.08f);
            if (_matCream == null) _matCream = MakeMat(shader, new Color(0.90f, 0.87f, 0.78f), 0.08f);
            if (_matSlate == null) _matSlate = MakeMat(shader, new Color(0.24f, 0.32f, 0.44f), 0.12f);
            if (_matWhiteCornice == null) _matWhiteCornice = MakeMat(shader, new Color(0.94f, 0.95f, 0.96f), 0.10f);
            if (_matWindowFrame == null) _matWindowFrame = MakeMat(shader, new Color(0.68f, 0.84f, 0.94f), 0.35f);
            if (_matAwningOrange == null) _matAwningOrange = MakeMat(shader, new Color(0.92f, 0.44f, 0.14f), 0.08f);
            if (_matAwningYellow == null) _matAwningYellow = MakeMat(shader, new Color(0.96f, 0.74f, 0.14f), 0.08f);
            if (_matAwningRed == null) _matAwningRed = MakeMat(shader, new Color(0.82f, 0.22f, 0.20f), 0.08f);
            if (_matAwningWhite == null) _matAwningWhite = MakeMat(shader, new Color(0.96f, 0.96f, 0.96f), 0.08f);
            if (_matSignBoard == null) _matSignBoard = MakeMat(shader, new Color(0.88f, 0.45f, 0.18f), 0.14f);
            if (_matDarkRoof == null) _matDarkRoof = MakeMat(shader, new Color(0.24f, 0.30f, 0.38f), 0.08f);
            if (_matWoodFloor == null) _matWoodFloor = MakeMat(shader, new Color(0.64f, 0.48f, 0.32f), 0.14f);
            if (_matTileFloor == null) _matTileFloor = MakeMat(shader, new Color(0.80f, 0.79f, 0.75f), 0.18f);
            if (_matCeiling == null) _matCeiling = MakeMat(shader, new Color(0.93f, 0.93f, 0.91f), 0.05f);
            if (_matStairWood == null) _matStairWood = MakeMat(shader, new Color(0.52f, 0.36f, 0.22f), 0.12f);
            if (_matStairRail == null) _matStairRail = MakeMat(shader, new Color(0.84f, 0.88f, 0.92f), 0.20f);
            if (_matACGrey == null) _matACGrey = MakeMat(shader, new Color(0.52f, 0.56f, 0.60f), 0.18f);
            if (_matPlanterGreen == null) _matPlanterGreen = MakeMat(shader, new Color(0.86f, 0.42f, 0.14f), 0.06f);
            if (_matClockFace == null) _matClockFace = MakeMat(shader, new Color(0.96f, 0.94f, 0.84f), 0.15f);
        }

        private static Material MakeMat(Shader shader, Color color, float smoothness)
        {
            Material m = new Material(shader) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        public static GameObject BuildEnterableBuilding(
            string name,
            Vector3 worldPos,
            float yaw,
            int cellsX,
            int cellsZ,
            int stories,
            BuildingArchetype archetype,
            ModularBuildingKit kit,
            System.Random rng,
            Transform parent,
            int grappleLayer,
            List<Transform> lootAnchorsOut)
        {
            EnsureMaterials();

            stories = Mathf.Clamp(stories, 1, 4);
            cellsX = Mathf.Clamp(cellsX, 2, 4);
            cellsZ = stories >= 2 ? Mathf.Clamp(cellsZ, 3, 4) : Mathf.Clamp(cellsZ, 2, 4);

            float width = cellsX * ModuleWidth;
            float depth = cellsZ * ModuleWidth;
            float halfW = width * 0.5f;
            float halfD = depth * 0.5f;

            GameObject root = new GameObject($"{name}_{archetype}");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(worldPos, Quaternion.Euler(0f, yaw, 0f));

            Material wallMat = PickArchetypeMaterial(archetype, rng);
            Material accentMat = PickSecondaryMaterial(archetype, rng);

            // Fixed doorway bay (cell 1: x=+2m on Narrow 2x3, x=0m on Wide 3x3) so custom Floor Presets always align with doors!
            int frontDoorCell = cellsX > 1 ? 1 : 0;
            int backDoorCell = cellsX > 1 ? 1 : 0;

            // Ground floor slab + subtle white plinth base
            AddBox(root.transform, "BasePlinth", new Vector3(0f, 0.06f, 0f), new Vector3(width + 0.25f, 0.12f, depth + 0.25f), _matWhiteCornice);
            AddBox(root.transform, "Floor_0", new Vector3(0f, 0.08f, 0f), new Vector3(width - 0.14f, 0.10f, depth - 0.14f), _matWoodFloor);

            // Stairwell bay on West (-X) edge with mathematically exact 3-slab cutout (zero clipping!)
            const float wallInset = 0.14f;
            const float stairWellW = 2.2f;
            const float stairHalfRun = 2.6f;
            float stairMinX = -halfW + wallInset;
            float stairMaxX = stairMinX + stairWellW;
            float stairCenterX = (stairMinX + stairMaxX) * 0.5f;

            for (int floor = 0; floor < stories; floor++)
            {
                float y = floor * StoryHeight;
                Transform floorRoot = new GameObject($"Story_{floor}").transform;
                floorRoot.SetParent(root.transform, false);

                RoomTheme theme = PickRoomThemeForArchetype(archetype, floor, rng);
                Material storyWallMat = (floor > 0 && archetype == BuildingArchetype.SteppedApartment) ? accentMat : wallMat;

                // Crisp white cornice band between stories (signature stylized city look!)
                if (floor > 0)
                {
                    AddBox(floorRoot, "CorniceN", new Vector3(0f, y, halfD + 0.10f), new Vector3(width + 0.44f, 0.28f, 0.24f), _matWhiteCornice);
                    AddBox(floorRoot, "CorniceS", new Vector3(0f, y, -halfD - 0.10f), new Vector3(width + 0.44f, 0.28f, 0.24f), _matWhiteCornice);
                    AddBox(floorRoot, "CorniceE", new Vector3(halfW + 0.10f, y, 0f), new Vector3(0.24f, 0.28f, depth + 0.44f), _matWhiteCornice);
                    AddBox(floorRoot, "CorniceW", new Vector3(-halfW - 0.10f, y, 0f), new Vector3(0.24f, 0.28f, depth + 0.44f), _matWhiteCornice);
                }

                // Perimeter walls
                bool wideGarageDoor = (archetype == BuildingArchetype.IndustrialLoft);
                for (int i = 0; i < cellsX; i++)
                {
                    float wx = -halfW + ModuleWidth * 0.5f + i * ModuleWidth;
                    BuildWallSegment(floorRoot, new Vector3(wx, y, -halfD), 180f, floor == 0 && i == frontDoorCell, true, wideGarageDoor, storyWallMat, kit);
                    BuildWallSegment(floorRoot, new Vector3(wx, y, halfD), 0f, floor == 0 && i == backDoorCell, true, false, storyWallMat, kit);
                }

                for (int j = 0; j < cellsZ; j++)
                {
                    float wz = -halfD + ModuleWidth * 0.5f + j * ModuleWidth;
                    BuildWallSegment(floorRoot, new Vector3(halfW, y, wz), 270f, false, j != 1 || archetype == BuildingArchetype.CornerCafe, false, storyWallMat, kit);
                    BuildWallSegment(floorRoot, new Vector3(-halfW, y, wz), 90f, false, false, false, storyWallMat, kit);
                }

                // Clean vertical corner pilasters
                Material cornerMat = (archetype == BuildingArchetype.CivicClocktower) ? _matWhiteCornice : storyWallMat;
                AddBox(floorRoot, "CornerNE", new Vector3(halfW, y + StoryHeight * 0.5f, halfD), new Vector3(0.36f, StoryHeight, 0.36f), cornerMat);
                AddBox(floorRoot, "CornerNW", new Vector3(-halfW, y + StoryHeight * 0.5f, halfD), new Vector3(0.36f, StoryHeight, 0.36f), cornerMat);
                AddBox(floorRoot, "CornerSE", new Vector3(halfW, y + StoryHeight * 0.5f, -halfD), new Vector3(0.36f, StoryHeight, 0.36f), cornerMat);
                AddBox(floorRoot, "CornerSW", new Vector3(-halfW, y + StoryHeight * 0.5f, -halfD), new Vector3(0.36f, StoryHeight, 0.36f), cornerMat);

                // Furnish floor: use custom FloorInteriorPreset if available, otherwise fallback to automatic DOLLHOUSE room theme
                float floorTopY = y + 0.13f;
                bool usedCustomPreset = TrySpawnFloorPreset(floorRoot, floorTopY, cellsX, floor, archetype, kit, rng, lootAnchorsOut);
                if (!usedCustomPreset)
                {
                    float roomMinX = stairMaxX + 0.5f;
                    float roomMaxX = halfW - wallInset - 0.15f;
                    FurnishThemedRoom(floorRoot, theme, floorTopY, roomMinX, roomMaxX, -halfD + wallInset, halfD - wallInset, floor, kit, rng, lootAnchorsOut);
                }

                // Upper floor or Roof slab with exact 3-slab stairwell cutout
                float nextY = (floor + 1) * StoryHeight;
                bool isTopRoof = (floor == stories - 1);
                Material topMat = isTopRoof ? _matWhiteCornice : (theme == RoomTheme.Kitchen ? _matTileFloor : _matWoodFloor);

                float mainSlabW = (halfW - wallInset) - stairMaxX;
                float mainSlabCenterX = stairMaxX + mainSlabW * 0.5f;
                AddTwoToneSlab(floorRoot, isTopRoof ? "Roof_Main" : $"Slab_{floor + 1}_Main",
                    new Vector3(mainSlabCenterX, nextY, 0f), new Vector3(mainSlabW, 0.22f, depth - wallInset * 2f), topMat, _matCeiling);

                float northLandingD = (halfD - wallInset) - stairHalfRun;
                if (northLandingD > 0.2f)
                {
                    AddTwoToneSlab(floorRoot, isTopRoof ? "Roof_NorthLanding" : $"Slab_{floor + 1}_NorthLanding",
                        new Vector3(stairCenterX, nextY, stairHalfRun + northLandingD * 0.5f),
                        new Vector3(stairWellW, 0.22f, northLandingD), topMat, _matCeiling);
                }

                float southLandingD = (halfD - wallInset) - stairHalfRun;
                if (southLandingD > 0.2f)
                {
                    AddTwoToneSlab(floorRoot, isTopRoof ? "Roof_SouthLanding" : $"Slab_{floor + 1}_SouthLanding",
                        new Vector3(stairCenterX, nextY, -stairHalfRun - southLandingD * 0.5f),
                        new Vector3(stairWellW, 0.22f, southLandingD), topMat, _matCeiling);
                }

                // White stairwell guard rail
                AddBox(floorRoot, $"StairwellGuard_{floor + 1}",
                    new Vector3(stairMaxX + 0.08f, nextY + 0.52f, 0f),
                    new Vector3(0.10f, 0.88f, stairHalfRun * 2f), _matStairRail);

                // Stepped wooden staircase + invisible smooth walk collider
                // All flights ascend in the same parallel direction (-Z -> +Z) so every step has a constant ~3.0m vertical headroom!
                BuildSteppedStaircase(floorRoot, $"Staircase_{floor}", stairCenterX, floorTopY, -stairHalfRun, nextY + 0.11f, stairHalfRun, stairWellW - 0.18f);
            }

            // Crisp overhanging white roofline cornice
            float roofY = stories * StoryHeight + 0.11f;
            AddBox(root.transform, "RoofCorniceN", new Vector3(0f, roofY, halfD + 0.16f), new Vector3(width + 0.58f, 0.30f, 0.34f), _matWhiteCornice);
            AddBox(root.transform, "RoofCorniceS", new Vector3(0f, roofY, -halfD - 0.16f), new Vector3(width + 0.58f, 0.30f, 0.34f), _matWhiteCornice);
            AddBox(root.transform, "RoofCorniceE", new Vector3(halfW + 0.16f, roofY, 0f), new Vector3(0.34f, 0.30f, depth + 0.58f), _matWhiteCornice);
            AddBox(root.transform, "RoofCorniceW", new Vector3(-halfW - 0.16f, roofY, 0f), new Vector3(0.34f, 0.30f, depth + 0.58f), _matWhiteCornice);

            // Archetype-specific exterior & rooftop architecture (striped awnings, stepped penthouse, clocktower, AC units, planters!)
            BuildArchetypeSignatureDetails(root.transform, archetype, width, depth, stories, roofY, frontDoorCell, wallMat, accentMat, rng, lootAnchorsOut);

            if (grappleLayer >= 0)
                LowPolyModels.ApplyLayerRecursive(root, grappleLayer);

            return root;
        }

        private static Material PickArchetypeMaterial(BuildingArchetype archetype, System.Random rng)
        {
            return archetype switch
            {
                BuildingArchetype.CornerShop => rng.NextDouble() < 0.5 ? _matTeal : _matNavy,
                BuildingArchetype.SteppedApartment => rng.NextDouble() < 0.5 ? _matNavy : _matOchre,
                BuildingArchetype.DowntownOffice => rng.NextDouble() < 0.55 ? _matSkyBlue : _matSlate,
                BuildingArchetype.CivicClocktower => _matCream,
                BuildingArchetype.CornerCafe => rng.NextDouble() < 0.5 ? _matTeal : _matOchre,
                BuildingArchetype.IndustrialLoft => _matBrick,
                _ => _matNavy
            };
        }

        private static Material PickSecondaryMaterial(BuildingArchetype archetype, System.Random rng)
        {
            return archetype switch
            {
                BuildingArchetype.SteppedApartment => rng.NextDouble() < 0.5 ? _matSkyBlue : _matCream,
                BuildingArchetype.DowntownOffice => _matNavy,
                BuildingArchetype.CivicClocktower => _matDarkRoof,
                _ => _matCream
            };
        }

        private static RoomTheme PickRoomThemeForArchetype(BuildingArchetype archetype, int floor, System.Random rng)
        {
            return archetype switch
            {
                BuildingArchetype.DowntownOffice => RoomTheme.Office,
                BuildingArchetype.CivicClocktower => floor == 0 ? RoomTheme.Office : RoomTheme.LivingRoom,
                BuildingArchetype.CornerCafe => floor == 0 ? RoomTheme.Kitchen : RoomTheme.LivingRoom,
                BuildingArchetype.IndustrialLoft => floor == 0 ? RoomTheme.StorageHall : RoomTheme.Office,
                BuildingArchetype.CornerShop => floor == 0 ? RoomTheme.StorageHall : RoomTheme.Bedroom,
                _ => floor == 0
                    ? (rng.NextDouble() < 0.55 ? RoomTheme.LivingRoom : RoomTheme.Kitchen)
                    : (rng.NextDouble() < 0.65 ? RoomTheme.Bedroom : RoomTheme.Office)
            };
        }

        private static void BuildArchetypeSignatureDetails(
            Transform root,
            BuildingArchetype archetype,
            float width,
            float depth,
            int stories,
            float roofY,
            int frontDoorCell,
            Material primaryMat,
            Material accentMat,
            System.Random rng,
            List<Transform> lootAnchorsOut)
        {
            float halfW = width * 0.5f;
            float halfD = depth * 0.5f;
            float doorX = -halfW + ModuleWidth * 0.5f + frontDoorCell * ModuleWidth;

            // 1. Striped Shopfront Awning + Signboard + Entrance Planter Boxes (for Shops, Cafes, Apartments)
            if (archetype == BuildingArchetype.CornerShop || archetype == BuildingArchetype.CornerCafe || archetype == BuildingArchetype.SteppedApartment)
            {
                Material stripeColor = rng.NextDouble() < 0.5 ? _matAwningOrange : (rng.NextDouble() < 0.5 ? _matAwningYellow : _matAwningRed);
                BuildStripedAwning(root, new Vector3(0f, 2.75f, -halfD - 0.72f), 0f, width * 0.88f, stripeColor);

                // Wrap-around awning on East side for CornerCafe
                if (archetype == BuildingArchetype.CornerCafe)
                    BuildStripedAwning(root, new Vector3(halfW + 0.72f, 2.75f, 0f), 90f, depth * 0.78f, stripeColor);

                // Stylized orange/white signboard above ground floor
                AddBox(root, "SignFrame", new Vector3(0f, 3.65f, -halfD - 0.16f), new Vector3(Mathf.Min(5.2f, width * 0.62f), 0.92f, 0.18f), _matWhiteCornice);
                AddBox(root, "SignInner", new Vector3(0f, 3.65f, -halfD - 0.22f), new Vector3(Mathf.Min(4.8f, width * 0.56f), 0.72f, 0.12f), _matSignBoard);

                // Sidewalk planter boxes flanking front entrance
                BuildPlanterBox(root, new Vector3(doorX - 1.55f, 0.10f, -halfD - 0.55f));
                BuildPlanterBox(root, new Vector3(doorX + 1.55f, 0.10f, -halfD - 0.55f));
            }

            // 2. Front Colonnade Pillars & Iconic Clocktower (CivicClocktower — inspired by Townhall!)
            if (archetype == BuildingArchetype.CivicClocktower)
            {
                // Front portico columns + wide balcony above
                float portW = Mathf.Min(7.2f, width * 0.75f);
                AddBox(root, "PorticoBalcony", new Vector3(0f, StoryHeight + 0.05f, -halfD - 1.1f), new Vector3(portW, 0.24f, 2.0f), _matWhiteCornice);
                AddBox(root, "PorticoRail", new Vector3(0f, StoryHeight + 0.60f, -halfD - 2.0f), new Vector3(portW, 0.86f, 0.12f), _matStairRail);
                for (int c = -1; c <= 1; c++)
                {
                    float px = c * (portW * 0.42f);
                    AddBox(root, $"PorticoCol_{c}", new Vector3(px, StoryHeight * 0.5f, -halfD - 1.8f), new Vector3(0.36f, StoryHeight, 0.36f), _matWhiteCornice);
                }

                // Central Clocktower rising 6.5m above the roof!
                float towerW = 4.2f;
                float towerH = 5.4f;
                AddBox(root, "ClockTowerBody", new Vector3(0.6f, roofY + towerH * 0.5f, -0.5f), new Vector3(towerW, towerH, towerW), _matCream);
                AddBox(root, "ClockTowerTrim", new Vector3(0.6f, roofY + towerH + 0.15f, -0.5f), new Vector3(towerW + 0.4f, 0.30f, towerW + 0.4f), _matWhiteCornice);
                AddBox(root, "ClockTowerRoof", new Vector3(0.6f, roofY + towerH + 1.1f, -0.5f), new Vector3(towerW * 0.82f, 1.6f, towerW * 0.82f), _matDarkRoof);
                // Clock faces on Front & Back
                AddBox(root, "ClockFaceFront", new Vector3(0.6f, roofY + towerH * 0.62f, -0.5f - towerW * 0.5f - 0.06f), new Vector3(1.8f, 1.8f, 0.14f), _matClockFace);
                AddBox(root, "ClockHandA", new Vector3(0.6f, roofY + towerH * 0.66f, -0.5f - towerW * 0.5f - 0.15f), new Vector3(0.12f, 0.65f, 0.08f), _matDarkRoof);
                AddBox(root, "ClockHandB", new Vector3(0.85f, roofY + towerH * 0.62f, -0.5f - towerW * 0.5f - 0.15f), new Vector3(0.55f, 0.12f, 0.08f), _matDarkRoof);
            }

            // 3. Stepped-Back Rooftop Penthouse + White Terrace Railings (SteppedApartment & DowntownOffice)
            if (archetype == BuildingArchetype.SteppedApartment || archetype == BuildingArchetype.DowntownOffice)
            {
                float pentW = Mathf.Max(3.6f, width * 0.48f);
                float pentD = Mathf.Max(4.2f, depth * 0.46f);
                float pentH = archetype == BuildingArchetype.DowntownOffice ? 3.4f : 2.6f;
                Vector3 pentPos = new Vector3(halfW - pentW * 0.5f - 0.8f, roofY + pentH * 0.5f, halfD - pentD * 0.5f - 0.8f);

                AddBox(root, "PenthouseBody", pentPos, new Vector3(pentW, pentH, pentD), primaryMat);
                AddBox(root, "PenthouseCornice", new Vector3(pentPos.x, roofY + pentH + 0.14f, pentPos.z), new Vector3(pentW + 0.4f, 0.28f, pentD + 0.4f), _matWhiteCornice);
                // Bright sky-blue glass window band on penthouse front
                AddBox(root, "PenthouseGlass", new Vector3(pentPos.x, roofY + pentH * 0.55f, pentPos.z - pentD * 0.5f - 0.04f), new Vector3(pentW * 0.72f, pentH * 0.48f, 0.10f), _matWindowFrame);
            }

            // 4. Clean Rooftop Terrace Railings (with wide grapple landing gaps!) + Twin Stylized AC Units
            float segX = Mathf.Min(2.4f, width * 0.28f);
            float segZ = Mathf.Min(2.4f, depth * 0.28f);
            float railH = 0.82f;
            float t = 0.14f;

            AddBox(root, "RoofRail_NW", new Vector3(-halfW + segX * 0.5f, roofY + railH * 0.5f, halfD - 0.2f), new Vector3(segX, railH, t), _matStairRail);
            AddBox(root, "RoofRail_NE", new Vector3(halfW - segX * 0.5f, roofY + railH * 0.5f, halfD - 0.2f), new Vector3(segX, railH, t), _matStairRail);
            AddBox(root, "RoofRail_SW", new Vector3(-halfW + segX * 0.5f, roofY + railH * 0.5f, -halfD + 0.2f), new Vector3(segX, railH, t), _matStairRail);
            AddBox(root, "RoofRail_SE", new Vector3(halfW - segX * 0.5f, roofY + railH * 0.5f, -halfD + 0.2f), new Vector3(segX, railH, t), _matStairRail);

            // Twin stylized AC units (just like the reference image!)
            BuildACUnit(root, new Vector3(halfW - 1.5f, roofY, -halfD + 1.5f));
            if (width >= 10f)
                BuildACUnit(root, new Vector3(halfW - 3.1f, roofY, -halfD + 1.5f));

            // Tall grapple mast on tall office / industrial buildings
            if (stories >= 3 && (archetype == BuildingArchetype.DowntownOffice || archetype == BuildingArchetype.IndustrialLoft))
            {
                AddBox(root, "RoofMast", new Vector3(-halfW + 1.2f, roofY + 3.2f, halfD - 1.2f), new Vector3(0.24f, 6.4f, 0.24f), _matACGrey);
                AddBox(root, "RoofMastCross", new Vector3(-halfW + 1.2f, roofY + 5.6f, halfD - 1.2f), new Vector3(2.2f, 0.20f, 0.20f), _matACGrey);
            }

            // Rooftop LootAnchor
            GameObject roofAnchor = new GameObject(LowPolyModels.LootAnchorName);
            roofAnchor.transform.SetParent(root, false);
            roofAnchor.transform.localPosition = new Vector3(0f, roofY + 0.05f, -halfD + 2.0f);
            lootAnchorsOut?.Add(roofAnchor.transform);
        }

        private static void BuildStripedAwning(Transform parent, Vector3 localPos, float rotY, float length, Material stripeMat)
        {
            Transform awning = new GameObject("StripedAwning").transform;
            awning.SetParent(parent, false);
            awning.localPosition = localPos;
            awning.localRotation = Quaternion.Euler(0f, rotY, 0f);

            int stripes = Mathf.Clamp(Mathf.RoundToInt(length / 0.85f), 4, 12);
            float segW = length / stripes;

            for (int i = 0; i < stripes; i++)
            {
                float x = -length * 0.5f + segW * (i + 0.5f);
                Material mat = (i % 2 == 0) ? stripeMat : _matAwningWhite;
                GameObject s = AddBox(awning, $"Stripe_{i}", new Vector3(x, 0f, 0f), new Vector3(segW + 0.01f, 0.14f, 1.45f), mat);
                s.transform.localRotation = Quaternion.Euler(16f, 0f, 0f);
            }
        }

        private static void BuildPlanterBox(Transform parent, Vector3 localPos)
        {
            Transform p = new GameObject("PlanterBox").transform;
            p.SetParent(parent, false);
            p.localPosition = localPos;
            AddBox(p, "Pot", new Vector3(0f, 0.28f, 0f), new Vector3(0.95f, 0.56f, 0.65f), _matWhiteCornice);
            AddBox(p, "BushA", new Vector3(-0.20f, 0.68f, 0f), new Vector3(0.36f, 0.36f, 0.36f), _matPlanterGreen);
            AddBox(p, "BushB", new Vector3(0.22f, 0.64f, 0f), new Vector3(0.32f, 0.30f, 0.32f), _matPlanterGreen);
        }

        private static void BuildACUnit(Transform parent, Vector3 localPos)
        {
            Transform ac = new GameObject("RoofACUnit").transform;
            ac.SetParent(parent, false);
            ac.localPosition = localPos;
            AddBox(ac, "Body", new Vector3(0f, 0.52f, 0f), new Vector3(1.25f, 1.04f, 1.05f), _matACGrey);
            AddBox(ac, "TopCap", new Vector3(0f, 1.12f, 0f), new Vector3(1.18f, 0.18f, 0.98f), _matAwningYellow);
            AddBox(ac, "Grille", new Vector3(0f, 0.52f, -0.54f), new Vector3(0.92f, 0.62f, 0.06f), _matDarkRoof);
        }

        private static bool TrySpawnFloorPreset(
            Transform floorRoot,
            float floorTopY,
            int cellsX,
            int floorIndex,
            BuildingArchetype archetype,
            ModularBuildingKit kit,
            System.Random rng,
            List<Transform> lootAnchorsOut)
        {
            if (kit == null) return false;
            GameObject[] pool = cellsX >= 3 ? kit.wideFloorPresets : kit.narrowFloorPresets;
            if (pool == null || pool.Length == 0) return false;

            List<(GameObject prefab, int weight)> candidates = new List<(GameObject, int)>();
            int totalWeight = 0;

            for (int i = 0; i < pool.Length; i++)
            {
                GameObject p = pool[i];
                if (p == null) continue;

                FloorInteriorPreset meta = p.GetComponent<FloorInteriorPreset>();
                if (meta != null && !meta.Matches(floorIndex, archetype))
                    continue;

                int w = meta != null ? Mathf.Max(1, meta.weight) : 1;
                candidates.Add((p, w));
                totalWeight += w;
            }

            if (candidates.Count == 0 || totalWeight <= 0) return false;

            int roll = rng.Next(totalWeight);
            GameObject chosen = candidates[0].prefab;
            int acc = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                acc += candidates[i].weight;
                if (roll < acc)
                {
                    chosen = candidates[i].prefab;
                    break;
                }
            }

            GameObject inst = UnityEngine.Object.Instantiate(chosen, floorRoot);
            inst.name = $"FloorPreset_{chosen.name}";
            inst.transform.localPosition = new Vector3(0f, floorTopY, 0f);
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            // Ensure solid colliders on preset meshes & collect all LootAnchor children
            foreach (MeshFilter mf in inst.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
                    mf.gameObject.AddComponent<BoxCollider>();
            }

            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t != inst.transform && t.name == LowPolyModels.LootAnchorName)
                    lootAnchorsOut?.Add(t);
            }

            return true;
        }

        private static void FurnishThemedRoom(
            Transform parent,
            RoomTheme theme,
            float floorY,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            int floor,
            ModularBuildingKit kit,
            System.Random rng,
            List<Transform> lootAnchorsOut)
        {
            float roomW = maxX - minX;
            if (roomW < 2.6f) return;

            float centerX = (minX + maxX) * 0.5f;
            float eastWallX = maxX - 0.55f;
            float westRoomX = minX + 0.75f;
            float northWallZ = maxZ - 0.75f;
            float southWallZ = minZ + 0.75f;

            switch (theme)
            {
                case RoomTheme.LivingRoom:
                    SpawnProp(Pick(kit?.tvUnits, rng), parent, new Vector3(eastWallX, floorY, 0f), -90f, 2.2f);
                    SpawnProp(Pick(kit?.sofas, rng), parent, new Vector3(Mathf.Lerp(westRoomX, centerX, 0.35f), floorY, 0f), 90f, 2.4f);
                    SpawnProp(Pick(kit?.coffeeTables, rng), parent, new Vector3(Mathf.Lerp(centerX, eastWallX, 0.38f), floorY, 0f), 90f, 1.4f);
                    SpawnProp(Pick(kit?.armchairs, rng), parent, new Vector3(centerX, floorY, -2.2f), 25f, 1.2f);
                    SpawnProp(Pick(kit?.bookcases, rng), parent, new Vector3(eastWallX, floorY, 2.8f), -90f, 2.1f);
                    SpawnProp(Pick(kit?.tallPlants, rng), parent, new Vector3(eastWallX, floorY, -3.2f), 0f, 1.6f);
                    break;

                case RoomTheme.Office:
                    GameObject desk = SpawnProp(Pick(kit?.officeDesks, rng), parent, new Vector3(centerX + 0.2f, floorY, 0f), -90f, 2.0f);
                    SpawnProp(Pick(kit?.officeChairs, rng), parent, new Vector3(centerX + 1.15f, floorY, 0f), -90f, 1.2f);
                    if (desk != null)
                    {
                        Bounds db = ComputeWorldBounds(desk);
                        Vector3 deskTopLocal = parent.InverseTransformPoint(new Vector3(db.center.x, db.max.y, db.center.z));
                        SpawnProp(Pick(kit?.monitors, rng), parent, deskTopLocal, -90f, 0.85f, addCollider: false);
                    }
                    SpawnProp(Pick(kit?.fileCabinets, rng), parent, new Vector3(eastWallX, floorY, -2.2f), -90f, 1.5f);
                    SpawnProp(Pick(kit?.bookcases, rng), parent, new Vector3(eastWallX, floorY, 2.2f), -90f, 2.1f);
                    SpawnProp(Pick(kit?.tallPlants, rng), parent, new Vector3(eastWallX, floorY, 3.6f), 0f, 1.5f);
                    break;

                case RoomTheme.Bedroom:
                    SpawnProp(Pick(kit?.beds, rng), parent, new Vector3(eastWallX - 0.6f, floorY, 0f), -90f, 2.5f);
                    SpawnProp(Pick(kit?.nightstands, rng), parent, new Vector3(eastWallX - 0.1f, floorY, 1.75f), -90f, 0.9f);
                    SpawnProp(Pick(kit?.wardrobes, rng), parent, new Vector3(eastWallX, floorY, -2.9f), -90f, 2.2f);
                    SpawnProp(Pick(kit?.drawers, rng), parent, new Vector3(westRoomX + 0.2f, floorY, 2.5f), 90f, 1.4f);
                    SpawnProp(Pick(kit?.tallPlants, rng), parent, new Vector3(eastWallX, floorY, 3.3f), 0f, 1.5f);
                    break;

                case RoomTheme.Kitchen:
                    SpawnProp(Pick(kit?.fridges, rng), parent, new Vector3(eastWallX, floorY, -2.4f), -90f, 2.1f);
                    SpawnProp(Pick(kit?.kitchenCounters, rng), parent, new Vector3(eastWallX, floorY, -0.8f), -90f, 1.3f);
                    SpawnProp(Pick(kit?.ovens, rng), parent, new Vector3(eastWallX, floorY, 0.8f), -90f, 1.3f);
                    SpawnProp(Pick(kit?.kitchenCounters, rng), parent, new Vector3(eastWallX, floorY, 2.4f), -90f, 1.3f);
                    SpawnProp(Pick(kit?.diningTables, rng), parent, new Vector3(centerX - 0.3f, floorY, 0f), 0f, 2.0f);
                    SpawnProp(Pick(kit?.chairs, rng), parent, new Vector3(centerX - 0.3f, floorY, -1.25f), 0f, 1.0f);
                    SpawnProp(Pick(kit?.chairs, rng), parent, new Vector3(centerX - 0.3f, floorY, 1.25f), 180f, 1.0f);
                    break;

                case RoomTheme.StorageHall:
                default:
                    SpawnProp(Pick(kit?.shelves, rng), parent, new Vector3(eastWallX, floorY, -2.2f), -90f, 2.2f);
                    SpawnProp(Pick(kit?.shelves, rng), parent, new Vector3(eastWallX, floorY, 0.2f), -90f, 2.2f);
                    SpawnProp(Pick(kit?.wardrobes, rng), parent, new Vector3(eastWallX, floorY, 2.6f), -90f, 2.2f);
                    SpawnProp(Pick(kit?.storageBoxes, rng), parent, new Vector3(centerX, floorY, -2.4f), 15f, 1.1f);
                    SpawnProp(Pick(kit?.storageBoxes, rng), parent, new Vector3(centerX, floorY, 2.4f), -20f, 1.1f);
                    break;
            }

            if (floor > 0 || rng.NextDouble() < 0.65)
            {
                float lootZ = (floor % 2 == 0) ? (northWallZ - 0.9f) : (southWallZ + 0.9f);
                GameObject anchor = new GameObject(LowPolyModels.LootAnchorName);
                anchor.transform.SetParent(parent, false);
                anchor.transform.localPosition = new Vector3(westRoomX + 0.5f, floorY, lootZ);
                anchor.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                lootAnchorsOut?.Add(anchor.transform);
            }
        }

        private static GameObject SpawnProp(
            GameObject prefab,
            Transform parent,
            Vector3 localPos,
            float yaw,
            float maxDimension,
            bool addCollider = true)
        {
            if (prefab == null) return null;

            GameObject pivot = new GameObject(prefab.name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = localPos;
            pivot.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            pivot.transform.localScale = Vector3.one;

            GameObject inst = UnityEngine.Object.Instantiate(prefab, pivot.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = prefab.transform.localRotation;
            inst.transform.localScale = prefab.transform.localScale;

            Bounds b = ComputeWorldBounds(pivot);
            if (b.size.sqrMagnitude > 0.0001f)
            {
                float maxDim = Mathf.Max(b.size.x, b.size.y, b.size.z);
                if (maxDim > maxDimension)
                    pivot.transform.localScale *= (maxDimension / maxDim);

                b = ComputeWorldBounds(pivot);
                Vector3 desiredWorld = parent.TransformPoint(localPos);
                pivot.transform.position += new Vector3(
                    desiredWorld.x - b.center.x,
                    desiredWorld.y - b.min.y,
                    desiredWorld.z - b.center.z);
            }

            if (addCollider)
            {
                foreach (MeshFilter mf in pivot.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
                        mf.gameObject.AddComponent<BoxCollider>();
                }
            }

            return pivot;
        }

        private static void BuildSteppedStaircase(
            Transform parent,
            string name,
            float centerX,
            float startY,
            float startZ,
            float endY,
            float endZ,
            float width)
        {
            Transform stairRoot = new GameObject(name).transform;
            stairRoot.SetParent(parent, false);

            int steps = 12;
            float totalRise = endY - startY;
            float totalRun = endZ - startZ;
            float stepRise = totalRise / steps;
            float stepTread = Mathf.Abs(totalRun) / steps;
            float dirSign = Mathf.Sign(totalRun);

            for (int i = 0; i < steps; i++)
            {
                float stepY = startY + (i + 0.5f) * stepRise;
                float stepZ = startZ + dirSign * (i + 0.5f) * stepTread;
                GameObject step = AddBox(stairRoot, $"Step_{i}", new Vector3(centerX, stepY, stepZ), new Vector3(width, stepRise + 0.04f, stepTread + 0.04f), _matStairWood);
                SafeDestroy(step.GetComponent<Collider>());
            }

            Vector3 p0 = new Vector3(centerX, startY, startZ);
            Vector3 p1 = new Vector3(centerX, endY, endZ);
            Vector3 mid = (p0 + p1) * 0.5f;
            Vector3 slopeDir = p1 - p0;
            float slopeLen = slopeDir.magnitude;
            Quaternion slopeRot = Quaternion.LookRotation(slopeDir.normalized, Vector3.up);

            GameObject railBeam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            railBeam.name = "Handrail";
            railBeam.transform.SetParent(stairRoot, false);
            railBeam.transform.localPosition = mid + new Vector3(width * 0.48f, 0.92f, 0f);
            railBeam.transform.localRotation = slopeRot;
            railBeam.transform.localScale = new Vector3(0.08f, 0.08f, slopeLen);
            railBeam.GetComponent<MeshRenderer>().sharedMaterial = _matStairRail;

            for (int p = 0; p <= 2; p++)
            {
                float t = p * 0.5f;
                Vector3 postBase = Vector3.Lerp(p0, p1, t) + new Vector3(width * 0.48f, 0.46f, 0f);
                AddBox(stairRoot, $"RailPost_{p}", postBase, new Vector3(0.08f, 0.92f, 0.08f), _matStairRail);
            }

            GameObject colliderRamp = new GameObject("StairWalkCollider");
            colliderRamp.transform.SetParent(stairRoot, false);
            colliderRamp.transform.localPosition = mid - Vector3.up * 0.14f;
            colliderRamp.transform.localRotation = slopeRot;
            BoxCollider bc = colliderRamp.AddComponent<BoxCollider>();
            bc.size = new Vector3(width, 0.28f, slopeLen + 0.2f);
        }

        private static void AddTwoToneSlab(Transform parent, string name, Vector3 localPos, Vector3 scale, Material topMat, Material bottomMat)
        {
            AddBox(parent, name, localPos, scale, topMat);
            GameObject ceil = AddBox(parent, name + "_Ceiling", localPos - new Vector3(0f, scale.y * 0.5f + 0.01f, 0f), new Vector3(scale.x, 0.02f, scale.z), bottomMat);
            SafeDestroy(ceil.GetComponent<Collider>());
        }

        private static void BuildWallSegment(
            Transform parent,
            Vector3 localPos,
            float rotY,
            bool isDoorway,
            bool isWindow,
            bool wideGarage,
            Material wallMat,
            ModularBuildingKit kit)
        {
            if (kit != null)
            {
                GameObject custom = isDoorway ? kit.wallDoor : (isWindow ? kit.wallWindow : kit.wallSolid);
                if (custom != null)
                {
                    GameObject inst = UnityEngine.Object.Instantiate(custom, parent);
                    inst.transform.localPosition = localPos;
                    inst.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
                    return;
                }
            }

            Transform seg = new GameObject(isDoorway ? "WallDoorway" : (isWindow ? "WallWindow" : "WallSolid")).transform;
            seg.SetParent(parent, false);
            seg.localPosition = localPos;
            seg.localRotation = Quaternion.Euler(0f, rotY, 0f);

            float t = 0.26f;
            if (isDoorway)
            {
                float doorW = wideGarage ? 2.8f : 1.95f;
                float doorH = wideGarage ? 2.55f : 2.35f;
                float sideW = (ModuleWidth - doorW) * 0.5f;
                AddBox(seg, "DoorSideL", new Vector3(-(doorW + sideW) * 0.5f, StoryHeight * 0.5f, 0f), new Vector3(sideW, StoryHeight, t), wallMat);
                AddBox(seg, "DoorSideR", new Vector3((doorW + sideW) * 0.5f, StoryHeight * 0.5f, 0f), new Vector3(sideW, StoryHeight, t), wallMat);
                AddBox(seg, "DoorHeader", new Vector3(0f, doorH + (StoryHeight - doorH) * 0.5f, 0f), new Vector3(doorW, StoryHeight - doorH, t), wallMat);
                // Crisp white doorway frame
                AddBox(seg, "DoorFrameTop", new Vector3(0f, doorH + 0.06f, 0f), new Vector3(doorW + 0.24f, 0.14f, t + 0.08f), _matWhiteCornice);
                AddBox(seg, "DoorFrameL", new Vector3(-doorW * 0.5f - 0.05f, doorH * 0.5f, 0f), new Vector3(0.12f, doorH, t + 0.08f), _matWhiteCornice);
                AddBox(seg, "DoorFrameR", new Vector3(doorW * 0.5f + 0.05f, doorH * 0.5f, 0f), new Vector3(0.12f, doorH, t + 0.08f), _matWhiteCornice);
            }
            else if (isWindow)
            {
                float winW = 2.15f;
                float sillH = 0.95f;
                float winH = 1.45f;
                float topH = StoryHeight - sillH - winH;
                float sideW = (ModuleWidth - winW) * 0.5f;

                AddBox(seg, "WinSideL", new Vector3(-(winW + sideW) * 0.5f, StoryHeight * 0.5f, 0f), new Vector3(sideW, StoryHeight, t), wallMat);
                AddBox(seg, "WinSideR", new Vector3((winW + sideW) * 0.5f, StoryHeight * 0.5f, 0f), new Vector3(sideW, StoryHeight, t), wallMat);
                AddBox(seg, "WinSillWall", new Vector3(0f, sillH * 0.5f, 0f), new Vector3(winW, sillH, t), wallMat);
                AddBox(seg, "WinHeader", new Vector3(0f, sillH + winH + topH * 0.5f, 0f), new Vector3(winW, topH, t), wallMat);
                // Crisp white window frame & sill (open inside so you can shoot/grapple right through!)
                AddBox(seg, "WinLedge", new Vector3(0f, sillH, 0f), new Vector3(winW + 0.24f, 0.14f, t + 0.14f), _matWhiteCornice);
                AddBox(seg, "WinTopTrim", new Vector3(0f, sillH + winH, 0f), new Vector3(winW + 0.24f, 0.12f, t + 0.10f), _matWhiteCornice);
                AddBox(seg, "WinFrameL", new Vector3(-winW * 0.5f - 0.04f, sillH + winH * 0.5f, 0f), new Vector3(0.10f, winH, t + 0.08f), _matWindowFrame);
                AddBox(seg, "WinFrameR", new Vector3(winW * 0.5f + 0.04f, sillH + winH * 0.5f, 0f), new Vector3(0.10f, winH, t + 0.08f), _matWindowFrame);
            }
            else
            {
                AddBox(seg, "SolidWall", new Vector3(0f, StoryHeight * 0.5f, 0f), new Vector3(ModuleWidth, StoryHeight, t), wallMat);
            }
        }

        private static Bounds ComputeWorldBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.zero);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static GameObject Pick(GameObject[] pool, System.Random rng)
        {
            if (pool == null || pool.Length == 0) return null;
            return pool[rng.Next(pool.Length)];
        }

        private static GameObject AddBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = name;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = localPos;
            c.transform.localScale = scale;
            c.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return c;
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
