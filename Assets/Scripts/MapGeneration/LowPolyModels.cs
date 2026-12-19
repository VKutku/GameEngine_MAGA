using System.Collections.Generic;
using UnityEngine;

namespace LowPolyMapGen
{
    public enum StructureType
    {
        Cabin,
        House,
        Barn,
        Camp,
        Watchtower,
        Outpost,
        StoneArch,
        RockPillar,
        GrapplePole
    }

    /// <summary>
    /// Builds cached procedural Low Poly meshes, URP-ready materials, and
    /// grapple-friendly colliders for trees, rocks, bushes, and vertical structures.
    /// </summary>
    public static class LowPolyModels
    {
        public const string LootAnchorName = "LootAnchor";

        private static Mesh _coneMesh;
        private static Mesh _trunkMesh;
        private static Mesh _rockMesh;
        private static Mesh _roofMesh;

        private static Material _matPineLeaf;
        private static Material _matOakLeaf;
        private static Material _matBush;
        private static Material _matTrunk;
        private static Material _matRock;
        private static Material _matDarkRock;
        private static Material _matFoundation;
        private static Material _matWoodWall;
        private static Material _matHouseWall;
        private static Material _matRedRoof;
        private static Material _matWoodRoof;
        private static Material _matDoor;
        private static Material _matTent;
        private static Material _matFire;
        private static Material _matAccentFlag;
        private static Material _matGoldTrim;

        private static void EnsureAssets()
        {
            if (_coneMesh == null) _coneMesh = BuildConeMesh(6, 1f, 1f);
            if (_trunkMesh == null) _trunkMesh = BuildCylinderMesh(6, 0.25f, 1f);
            if (_rockMesh == null) _rockMesh = BuildRockMesh();
            if (_roofMesh == null) _roofMesh = BuildPitchedRoofMesh();

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            if (_matPineLeaf == null) _matPineLeaf = CreateMaterial(shader, new Color(0.16f, 0.38f, 0.18f));
            if (_matOakLeaf == null) _matOakLeaf = CreateMaterial(shader, new Color(0.30f, 0.56f, 0.22f));
            if (_matBush == null) _matBush = CreateMaterial(shader, new Color(0.24f, 0.48f, 0.20f));
            if (_matTrunk == null) _matTrunk = CreateMaterial(shader, new Color(0.38f, 0.25f, 0.15f));
            if (_matRock == null) _matRock = CreateMaterial(shader, new Color(0.50f, 0.50f, 0.52f));
            if (_matDarkRock == null) _matDarkRock = CreateMaterial(shader, new Color(0.39f, 0.40f, 0.43f));
            if (_matFoundation == null) _matFoundation = CreateMaterial(shader, new Color(0.42f, 0.41f, 0.40f));
            if (_matWoodWall == null) _matWoodWall = CreateMaterial(shader, new Color(0.56f, 0.39f, 0.24f));
            if (_matHouseWall == null) _matHouseWall = CreateMaterial(shader, new Color(0.86f, 0.81f, 0.70f));
            if (_matRedRoof == null) _matRedRoof = CreateMaterial(shader, new Color(0.64f, 0.25f, 0.19f));
            if (_matWoodRoof == null) _matWoodRoof = CreateMaterial(shader, new Color(0.35f, 0.23f, 0.14f));
            if (_matDoor == null) _matDoor = CreateMaterial(shader, new Color(0.24f, 0.16f, 0.10f));
            if (_matTent == null) _matTent = CreateMaterial(shader, new Color(0.78f, 0.52f, 0.20f));
            if (_matFire == null) _matFire = CreateMaterial(shader, new Color(0.95f, 0.45f, 0.10f));
            if (_matAccentFlag == null) _matAccentFlag = CreateMaterial(shader, new Color(0.86f, 0.32f, 0.16f));
            if (_matGoldTrim == null) _matGoldTrim = CreateMaterial(shader, new Color(0.92f, 0.74f, 0.18f));
        }

        public static void ApplyLayerRecursive(GameObject root, int layer)
        {
            if (root == null || layer < 0 || layer > 31) return;
            root.layer = layer;
            foreach (Transform child in root.transform)
                ApplyLayerRecursive(child.gameObject, layer);
        }

        public static GameObject CreatePineTree(Vector3 pos, Quaternion rot, float scale, Transform parent)
        {
            EnsureAssets();
            GameObject root = new GameObject("PineTree");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            root.transform.localScale = Vector3.one * scale;

            // Tall FPS-scale pine (~11m at scale 1.0) for exhilarating forest swinging
            AddPart(root.transform, "Trunk", _trunkMesh, _matTrunk, Vector3.zero, new Vector3(1.25f, 5.2f, 1.25f));
            AddPart(root.transform, "LeavesBottom", _coneMesh, _matPineLeaf, new Vector3(0f, 3.6f, 0f), new Vector3(2.8f, 3.4f, 2.8f));
            AddPart(root.transform, "LeavesMid", _coneMesh, _matPineLeaf, new Vector3(0f, 5.8f, 0f), new Vector3(2.2f, 3.1f, 2.2f));
            AddPart(root.transform, "LeavesTop", _coneMesh, _matPineLeaf, new Vector3(0f, 7.9f, 0f), new Vector3(1.5f, 2.9f, 1.5f));

            CapsuleCollider trunkCol = root.AddComponent<CapsuleCollider>();
            trunkCol.center = new Vector3(0f, 5.0f, 0f);
            trunkCol.radius = 0.55f;
            trunkCol.height = 10.0f;

            // Upper grapple target volume so aiming at the upper pine crown catches reliably
            GameObject crownAnchor = new GameObject("GrappleCrown");
            crownAnchor.transform.SetParent(root.transform, false);
            crownAnchor.transform.localPosition = new Vector3(0f, 6.8f, 0f);
            SphereCollider crownCol = crownAnchor.AddComponent<SphereCollider>();
            crownCol.radius = 1.65f;

            return root;
        }

        public static GameObject CreateOakTree(Vector3 pos, Quaternion rot, float scale, Transform parent)
        {
            EnsureAssets();
            GameObject root = new GameObject("OakTree");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            root.transform.localScale = Vector3.one * scale;

            // Tall broad oak (~9.2m at scale 1.0) with generous canopy for tree-to-tree swinging
            AddPart(root.transform, "Trunk", _trunkMesh, _matTrunk, Vector3.zero, new Vector3(1.65f, 4.6f, 1.65f));
            AddPart(root.transform, "CrownMain", _rockMesh, _matOakLeaf, new Vector3(0f, 6.1f, 0f), new Vector3(3.1f, 2.6f, 3.1f));
            AddPart(root.transform, "CrownSideA", _rockMesh, _matOakLeaf, new Vector3(1.35f, 5.4f, 0.7f), new Vector3(1.85f, 1.65f, 1.85f));
            AddPart(root.transform, "CrownSideB", _rockMesh, _matOakLeaf, new Vector3(-1.15f, 5.7f, -0.65f), new Vector3(1.65f, 1.5f, 1.65f));

            CapsuleCollider trunkCol = root.AddComponent<CapsuleCollider>();
            trunkCol.center = new Vector3(0f, 3.2f, 0f);
            trunkCol.radius = 0.65f;
            trunkCol.height = 6.4f;

            GameObject crownAnchor = new GameObject("GrappleCrown");
            crownAnchor.transform.SetParent(root.transform, false);
            crownAnchor.transform.localPosition = new Vector3(0f, 6.0f, 0f);
            SphereCollider crownCol = crownAnchor.AddComponent<SphereCollider>();
            crownCol.radius = 2.4f;

            return root;
        }

        public static GameObject CreateRock(Vector3 pos, Quaternion rot, Vector3 scale, Transform parent)
        {
            EnsureAssets();
            GameObject root = new GameObject("Rock");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos + Vector3.down * 0.2f, rot);
            root.transform.localScale = scale;

            AddPart(root.transform, "RockMesh", _rockMesh, _matRock, new Vector3(0f, 0.55f, 0f), Vector3.one * 1.25f);
            SphereCollider col = root.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.55f, 0f);
            col.radius = 1.05f;
            return root;
        }

        public static GameObject CreateBush(Vector3 pos, Quaternion rot, float scale, Transform parent)
        {
            EnsureAssets();
            GameObject root = new GameObject("Bush");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            root.transform.localScale = Vector3.one * scale;

            // Bushes intentionally have no collider so they never block shots or steal grapple raycasts
            AddPart(root.transform, "BushMain", _rockMesh, _matBush, new Vector3(0f, 0.4f, 0f), new Vector3(0.95f, 0.72f, 0.95f));
            AddPart(root.transform, "BushSide", _rockMesh, _matBush, new Vector3(0.4f, 0.28f, 0.25f), new Vector3(0.62f, 0.55f, 0.62f));
            return root;
        }

        public static GameObject CreateLootChest(Vector3 pos, Quaternion rot, Transform parent)
        {
            EnsureAssets();
            GameObject root = new GameObject("LootChest");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);

            // Wooden chest body, lid, and bright gold trim so chests stand out on towers & rooftops
            AddBox(root.transform, "ChestBody", new Vector3(0f, 0.32f, 0f), new Vector3(1.15f, 0.64f, 0.75f), _matWoodRoof);
            AddBox(root.transform, "ChestLid", new Vector3(0f, 0.74f, 0f), new Vector3(1.20f, 0.24f, 0.80f), _matWoodWall);
            AddBox(root.transform, "BandLeft", new Vector3(-0.36f, 0.48f, 0f), new Vector3(0.11f, 0.80f, 0.83f), _matGoldTrim);
            AddBox(root.transform, "BandRight", new Vector3(0.36f, 0.48f, 0f), new Vector3(0.11f, 0.80f, 0.83f), _matGoldTrim);
            AddBox(root.transform, "LockClasp", new Vector3(0f, 0.56f, 0.41f), new Vector3(0.22f, 0.26f, 0.10f), _matGoldTrim);

            root.AddComponent<LootChest>();
            return root;
        }

        public static GameObject CreateStructure(StructureType type, Vector3 pos, Quaternion rot, Transform parent)
        {
            EnsureAssets();
            GameObject root = new GameObject(type.ToString());
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);

            switch (type)
            {
                case StructureType.Cabin:
                    AddBox(root.transform, "Foundation", new Vector3(0f, -1.0f, 0f), new Vector3(6.2f, 2.2f, 5.4f), _matFoundation);
                    AddBox(root.transform, "Walls", new Vector3(0f, 2.0f, 0f), new Vector3(5.8f, 3.8f, 5.0f), _matWoodWall);
                    AddPart(root.transform, "Roof", _roofMesh, _matWoodRoof, new Vector3(0f, 3.9f, 0f), new Vector3(6.5f, 2.2f, 5.7f), addMeshCollider: true);
                    AddBox(root.transform, "Chimney", new Vector3(1.65f, 5.3f, -0.9f), new Vector3(0.8f, 2.6f, 0.8f), _matFoundation);
                    AddBox(root.transform, "Door", new Vector3(0f, 1.2f, 2.54f), new Vector3(1.25f, 2.2f, 0.18f), _matDoor);
                    AddBox(root.transform, "Porch", new Vector3(0f, 0.14f, 3.25f), new Vector3(3.2f, 0.28f, 1.4f), _matWoodWall);
                    break;

                case StructureType.House:
                    AddBox(root.transform, "Foundation", new Vector3(0f, -1.0f, 0f), new Vector3(8.2f, 2.2f, 7.0f), _matFoundation);
                    AddBox(root.transform, "WallsLower", new Vector3(0f, 2.2f, 0f), new Vector3(7.8f, 4.2f, 6.6f), _matHouseWall);
                    AddBox(root.transform, "UpperLedge", new Vector3(0f, 4.35f, 0f), new Vector3(8.5f, 0.35f, 7.3f), _matWoodWall);
                    AddBox(root.transform, "WallsUpper", new Vector3(-0.6f, 5.8f, -0.4f), new Vector3(6.0f, 2.6f, 5.2f), _matWoodWall);
                    AddPart(root.transform, "Roof", _roofMesh, _matRedRoof, new Vector3(-0.6f, 7.1f, -0.4f), new Vector3(6.7f, 2.1f, 5.9f), addMeshCollider: true);
                    AddBox(root.transform, "Door", new Vector3(-0.9f, 1.25f, 3.34f), new Vector3(1.25f, 2.3f, 0.18f), _matDoor);
                    AddBox(root.transform, "Porch", new Vector3(-0.9f, 0.14f, 4.1f), new Vector3(2.8f, 0.28f, 1.5f), _matWoodWall);
                    // Side balcony deck at y=4.52 where player can grapple up and loot
                    AddLootAnchor(root.transform, new Vector3(3.2f, 4.55f, 2.4f));
                    break;

                case StructureType.Barn:
                    AddBox(root.transform, "Foundation", new Vector3(0f, -1.0f, 0f), new Vector3(9.2f, 2.2f, 7.4f), _matFoundation);
                    AddBox(root.transform, "Walls", new Vector3(0f, 2.8f, 0f), new Vector3(8.8f, 5.4f, 7.0f), _matRedRoof);
                    AddPart(root.transform, "Roof", _roofMesh, _matWoodRoof, new Vector3(0f, 5.5f, 0f), new Vector3(9.6f, 2.8f, 7.8f), addMeshCollider: true);
                    AddBox(root.transform, "BarnDoor", new Vector3(0f, 1.75f, 3.54f), new Vector3(3.2f, 3.3f, 0.2f), _matWoodWall);
                    // Hayloft grapple beam jutting out at the gable peak
                    AddBox(root.transform, "HoistBeam", new Vector3(0f, 7.2f, 4.6f), new Vector3(0.45f, 0.45f, 2.6f), _matWoodWall);
                    break;

                case StructureType.Watchtower:
                    // Tall 11.5m grapple lookout tower with wide walkable deck and front entry gap
                    AddBox(root.transform, "Foundation", new Vector3(0f, -1.0f, 0f), new Vector3(5.2f, 2.2f, 5.2f), _matFoundation);
                    float o = 2.0f;
                    AddBox(root.transform, "PillarFL", new Vector3(-o, 5.4f, -o), new Vector3(0.45f, 10.8f, 0.45f), _matWoodWall);
                    AddBox(root.transform, "PillarFR", new Vector3(o, 5.4f, -o), new Vector3(0.45f, 10.8f, 0.45f), _matWoodWall);
                    AddBox(root.transform, "PillarBL", new Vector3(-o, 5.4f, o), new Vector3(0.45f, 10.8f, 0.45f), _matWoodWall);
                    AddBox(root.transform, "PillarBR", new Vector3(o, 5.4f, o), new Vector3(0.45f, 10.8f, 0.45f), _matWoodWall);
                    // Mid-level staging platform (y = 4.6m) for multi-step grappling
                    AddBox(root.transform, "MidPlatform", new Vector3(0f, 4.6f, 0f), new Vector3(4.8f, 0.35f, 4.8f), _matWoodWall);
                    // Main lookout deck (y = 9.4m)
                    AddBox(root.transform, "Deck", new Vector3(0f, 9.4f, 0f), new Vector3(5.4f, 0.4f, 5.4f), _matWoodWall);
                    // Low railings with a wide opening on the front (+Z) so ledgeHopBoost lands cleanly
                    AddBox(root.transform, "RailBack", new Vector3(0f, 10.15f, -2.55f), new Vector3(5.2f, 1.0f, 0.22f), _matWoodRoof);
                    AddBox(root.transform, "RailLeft", new Vector3(-2.55f, 10.15f, 0f), new Vector3(0.22f, 1.0f, 5.2f), _matWoodRoof);
                    AddBox(root.transform, "RailRight", new Vector3(2.55f, 10.15f, 0f), new Vector3(0.22f, 1.0f, 5.2f), _matWoodRoof);
                    AddBox(root.transform, "RailFrontL", new Vector3(-1.85f, 10.15f, 2.55f), new Vector3(1.5f, 1.0f, 0.22f), _matWoodRoof);
                    AddBox(root.transform, "RailFrontR", new Vector3(1.85f, 10.15f, 2.55f), new Vector3(1.5f, 1.0f, 0.22f), _matWoodRoof);
                    // Canopy posts and pitched roof
                    AddBox(root.transform, "PostFL", new Vector3(-o, 11.1f, -o), new Vector3(0.32f, 3.0f, 0.32f), _matWoodWall);
                    AddBox(root.transform, "PostFR", new Vector3(o, 11.1f, -o), new Vector3(0.32f, 3.0f, 0.32f), _matWoodWall);
                    AddBox(root.transform, "PostBL", new Vector3(-o, 11.1f, o), new Vector3(0.32f, 3.0f, 0.32f), _matWoodWall);
                    AddBox(root.transform, "PostBR", new Vector3(o, 11.1f, o), new Vector3(0.32f, 3.0f, 0.32f), _matWoodWall);
                    AddPart(root.transform, "Roof", _roofMesh, _matRedRoof, new Vector3(0f, 12.5f, 0f), new Vector3(6.2f, 1.8f, 6.2f), addMeshCollider: true);
                    AddLootAnchor(root.transform, new Vector3(0f, 9.65f, -0.8f));
                    break;

                case StructureType.Outpost:
                    // Flat-roofed 2-story timber/stone fort (~6.8m high) built for rooftop grappling, sliding, and firing down
                    AddBox(root.transform, "Foundation", new Vector3(0f, -1.0f, 0f), new Vector3(8.6f, 2.2f, 8.6f), _matFoundation);
                    AddBox(root.transform, "LowerStoneBase", new Vector3(0f, 1.75f, 0f), new Vector3(8.2f, 3.3f, 8.2f), _matFoundation);
                    AddBox(root.transform, "UpperTimberWalls", new Vector3(0f, 5.0f, 0f), new Vector3(7.8f, 3.2f, 7.8f), _matWoodWall);
                    AddBox(root.transform, "RoofDeck", new Vector3(0f, 6.75f, 0f), new Vector3(8.8f, 0.4f, 8.8f), _matWoodRoof);
                    // Corner crenellations leaving wide grapple landing openings on all 4 sides
                    AddBox(root.transform, "ParapetNW", new Vector3(-3.3f, 7.45f, 3.3f), new Vector3(2.0f, 1.0f, 2.0f), _matFoundation);
                    AddBox(root.transform, "ParapetNE", new Vector3(3.3f, 7.45f, 3.3f), new Vector3(2.0f, 1.0f, 2.0f), _matFoundation);
                    AddBox(root.transform, "ParapetSW", new Vector3(-3.3f, 7.45f, -3.3f), new Vector3(2.0f, 1.0f, 2.0f), _matFoundation);
                    AddBox(root.transform, "ParapetSE", new Vector3(3.3f, 7.45f, -3.3f), new Vector3(2.0f, 1.0f, 2.0f), _matFoundation);
                    // Tall flagpole on one corner for long-range grapple catches
                    AddBox(root.transform, "FlagPole", new Vector3(3.3f, 10.5f, 3.3f), new Vector3(0.32f, 6.2f, 0.32f), _matWoodWall);
                    AddBox(root.transform, "FlagBanner", new Vector3(4.25f, 12.6f, 3.3f), new Vector3(1.8f, 1.1f, 0.14f), _matAccentFlag);
                    AddBox(root.transform, "Door", new Vector3(0f, 1.3f, 4.14f), new Vector3(1.6f, 2.4f, 0.2f), _matDoor);
                    AddLootAnchor(root.transform, new Vector3(0f, 7.0f, 0f));
                    break;

                case StructureType.StoneArch:
                    // Natural 12.5m-tall stone arch (~15m span) for high-speed pendulum swinging
                    AddBox(root.transform, "LeftPillarLower", new Vector3(-6.4f, 3.5f, 0f), new Vector3(3.4f, 9.0f, 3.6f), _matDarkRock);
                    AddBox(root.transform, "LeftPillarUpper", new Vector3(-5.2f, 8.8f, 0f), new Vector3(3.0f, 4.6f, 3.2f), _matRock);
                    AddBox(root.transform, "RightPillarLower", new Vector3(6.4f, 3.5f, 0f), new Vector3(3.4f, 9.0f, 3.6f), _matDarkRock);
                    AddBox(root.transform, "RightPillarUpper", new Vector3(5.2f, 8.8f, 0f), new Vector3(3.0f, 4.6f, 3.2f), _matRock);
                    AddBox(root.transform, "ArchSpan", new Vector3(0f, 11.4f, 0f), new Vector3(13.6f, 2.4f, 3.0f), _matRock);
                    AddBox(root.transform, "ArchKeystone", new Vector3(0f, 12.5f, 0f), new Vector3(4.8f, 1.2f, 3.4f), _matDarkRock);
                    AddLootAnchor(root.transform, new Vector3(0f, 13.15f, 0f));
                    break;

                case StructureType.RockPillar:
                    // High climbable mesa / rock spire (~10.5m) with flat walkable top & loot perch
                    AddBox(root.transform, "BaseTier", new Vector3(0f, 1.2f, 0f), new Vector3(7.4f, 4.8f, 6.8f), _matDarkRock);
                    AddBox(root.transform, "MidTier", new Vector3(0.3f, 5.2f, -0.2f), new Vector3(5.8f, 4.2f, 5.6f), _matRock);
                    AddBox(root.transform, "SummitTier", new Vector3(0f, 8.6f, 0f), new Vector3(5.2f, 3.4f, 5.2f), _matDarkRock);
                    AddBox(root.transform, "SideLedge", new Vector3(-3.3f, 4.8f, 1.2f), new Vector3(2.4f, 1.4f, 2.6f), _matRock);
                    AddLootAnchor(root.transform, new Vector3(0f, 10.35f, 0f));
                    break;

                case StructureType.GrapplePole:
                    // Tall rustic timber trail post (~11m) with overhead crossbeam for chain-grapple highways
                    AddBox(root.transform, "StoneBase", new Vector3(0f, 0.35f, 0f), new Vector3(1.6f, 2.2f, 1.6f), _matFoundation);
                    AddBox(root.transform, "MainPost", new Vector3(0f, 5.6f, 0f), new Vector3(0.55f, 11.2f, 0.55f), _matWoodWall);
                    AddBox(root.transform, "CrossBeam", new Vector3(0f, 10.4f, 0f), new Vector3(4.6f, 0.55f, 0.55f), _matWoodRoof);
                    AddBox(root.transform, "TopPerch", new Vector3(0f, 11.0f, 0f), new Vector3(1.5f, 0.35f, 1.5f), _matWoodWall);
                    AddBox(root.transform, "BannerLeft", new Vector3(-1.9f, 9.75f, 0f), new Vector3(0.55f, 1.0f, 0.18f), _matAccentFlag);
                    AddBox(root.transform, "BannerRight", new Vector3(1.9f, 9.75f, 0f), new Vector3(0.55f, 1.0f, 0.18f), _matAccentFlag);
                    break;

                case StructureType.Camp:
                    AddPart(root.transform, "Tent", _roofMesh, _matTent, new Vector3(-1.8f, 0f, 0.9f), new Vector3(2.8f, 2.1f, 3.4f), addMeshCollider: true);
                    AddBox(root.transform, "LogSeat", new Vector3(1.8f, 0.3f, 0.7f), new Vector3(0.55f, 0.55f, 2.5f), _matTrunk);
                    AddBox(root.transform, "FirewoodA", new Vector3(0.1f, 0.14f, -0.9f), new Vector3(1.2f, 0.2f, 0.22f), _matTrunk);
                    AddBox(root.transform, "FirewoodB", new Vector3(0.1f, 0.14f, -0.9f), new Vector3(0.22f, 0.2f, 1.2f), _matTrunk);
                    AddPart(root.transform, "Flame", _coneMesh, _matFire, new Vector3(0.1f, 0.18f, -0.9f), new Vector3(0.4f, 0.85f, 0.4f));
                    AddLootAnchor(root.transform, new Vector3(1.4f, 0.05f, -1.6f));
                    break;
            }

            return root;
        }

        private static void AddLootAnchor(Transform parent, Vector3 localPos)
        {
            GameObject anchor = new GameObject(LootAnchorName);
            anchor.transform.SetParent(parent, false);
            anchor.transform.localPosition = localPos;
        }

        private static void AddPart(
            Transform parent,
            string name,
            Mesh mesh,
            Material mat,
            Vector3 pos,
            Vector3 scale,
            bool addMeshCollider = false)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = scale;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (addMeshCollider)
            {
                MeshCollider mc = obj.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
            }
        }

        private static void AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = name;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            c.transform.localScale = scale;
            c.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static Material CreateMaterial(Shader shader, Color color)
        {
            Material m = new Material(shader) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.06f);
            return m;
        }

        private static Mesh BuildConeMesh(int sides, float radius, float height)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            Vector3 apex = new Vector3(0f, height, 0f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                AddTriangle(verts, tris, p1, p0, apex);
                AddTriangle(verts, tris, p0, p1, Vector3.zero);
            }
            return FinalizeMesh("Cone", verts, tris);
        }

        private static Mesh BuildCylinderMesh(int sides, float radius, float height)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 b0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 b1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                Vector3 t0 = new Vector3(b0.x * 0.8f, height, b0.z * 0.8f);
                Vector3 t1 = new Vector3(b1.x * 0.8f, height, b1.z * 0.8f);
                AddTriangle(verts, tris, b1, b0, t0);
                AddTriangle(verts, tris, b1, t0, t1);
            }
            return FinalizeMesh("Trunk", verts, tris);
        }

        private static Mesh BuildRockMesh()
        {
            float f = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] raw =
            {
                new Vector3(-1,f,0), new Vector3(1,f,0), new Vector3(-1,-f,0), new Vector3(1,-f,0),
                new Vector3(0,-1,f), new Vector3(0,1,f), new Vector3(0,-1,-f), new Vector3(0,1,-f),
                new Vector3(f,0,-1), new Vector3(f,0,1), new Vector3(-f,0,-1), new Vector3(-f,0,1)
            };
            System.Random rng = new System.Random(42);
            for (int i = 0; i < raw.Length; i++)
            {
                raw[i] = raw[i].normalized * Mathf.Lerp(0.75f, 1.15f, (float)rng.NextDouble());
                raw[i].y *= 0.82f;
            }
            int[] idx =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            List<Vector3> verts = new List<Vector3>(idx.Length);
            List<int> tris = new List<int>(idx.Length);
            for (int i = 0; i < idx.Length; i += 3)
                AddTriangle(verts, tris, raw[idx[i]], raw[idx[i + 1]], raw[idx[i + 2]]);
            return FinalizeMesh("Rock", verts, tris);
        }

        private static Mesh BuildPitchedRoofMesh()
        {
            Vector3 fl = new Vector3(-0.5f, 0f, 0.5f), fr = new Vector3(0.5f, 0f, 0.5f);
            Vector3 bl = new Vector3(-0.5f, 0f, -0.5f), br = new Vector3(0.5f, 0f, -0.5f);
            Vector3 tf = new Vector3(0f, 1f, 0.5f), tb = new Vector3(0f, 1f, -0.5f);

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            AddTriangle(verts, tris, fr, fl, tf); AddTriangle(verts, tris, bl, br, tb);
            AddTriangle(verts, tris, fl, bl, tb); AddTriangle(verts, tris, fl, tb, tf);
            AddTriangle(verts, tris, br, fr, tf); AddTriangle(verts, tris, br, tf, tb);
            AddTriangle(verts, tris, fl, fr, br); AddTriangle(verts, tris, fl, br, bl);
            return FinalizeMesh("PitchedRoof", verts, tris);
        }

        private static void AddTriangle(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int start = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
        }

        private static Mesh FinalizeMesh(string name, List<Vector3> verts, List<int> tris)
        {
            Mesh m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
