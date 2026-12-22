using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LowPolyMapGen
{
    public enum CityTileKind : byte { Block, Road }

    /// <summary>
    /// Organic Procedural Low-Poly City Generator for FPS Grappling Hook + Zombie Survival.
    /// Generates irregular non-square street networks (T-junctions, L-turns, crosswalks),
    /// merged 1x1 / 2x1 / 2x2 parcels with 6 distinct enterable building archetypes (DOLLHOUSE interiors),
    /// fountain & pergola parks with autumn/green trees, in-lane vehicles, NavMesh, LootChests & Zombies.
    /// </summary>
    public class CityMapGenerator : MonoBehaviour
    {
        [Header("Seed Control")]
        [Tooltip("Generates a fresh random city every time Play starts (unless Use Fixed Seed is checked).")]
        public bool randomizeOnStart = true;
        [Tooltip("Enable this and enter a favorite Seed to always reproduce that exact city.")]
        public bool useFixedSeed = false;
        public int seed = 2026;

        [Header("Organic City Grid")]
        [Range(9, 25)] public int gridWidth = 17;
        [Range(9, 25)] public int gridDepth = 17;
        public float tileSize = 16f;
        [Tooltip("If OFF, 100% of buildings are enterable (1-4 stories with DOLLHOUSE interiors). Turn ON to also mix in closed exterior-only CityBuilder buildings at human scale.")]
        public bool includeExteriorOnlyBuildings = false;
        [Range(0.10f, 0.35f)] public float parkParcelChance = 0.18f;

        [Header("Grapple Layer Settings")]
        public string grappleableLayerName = "Grappleable";

        [Header("Enterable Building & DOLLHOUSE Interior Kit")]
        public ModularBuildingKit modularKit = new ModularBuildingKit();

        [Header("CityBuilder Models (Vehicles, Trees, Optional Landmarks)")]
        public GameObject[] skyscraperPrefabs;
        public GameObject[] monumentPrefabs;
        public GameObject[] parkPrefabs;
        public GameObject streetLampPrefab;
        public GameObject benchPrefab;
        public GameObject[] treePrefabs;
        public GameObject[] vehiclePrefabs;
        [Range(0, 80)] public int parkedVehicleCount = 28;

        [Header("NavMesh & Gameplay Spawning")]
        public bool buildNavMeshOnGenerate = true;
        public bool teleportPlayerOnGenerate = true;
        public Transform playerTransform;

        [Header("Loot Chests & Zombies")]
        public GameObject lootChestPrefab;
        public GameObject militaryChestPrefab;
        public GameObject medicalChestPrefab;
        [Range(0f, 100f)] public float militaryChestChance = 20f;
        [Range(0f, 100f)] public float medicalChestChance = 16f;
        [Range(0, 250)] public int maxLootChests = 115;
        [Range(0, 60)] public int outdoorStreetChests = 20;
        public float chestYawOffset = 180f;
        public GameObject[] zombiePrefabs;
        [Range(0, 300)] public int zombieCount = 180;
        [Range(0, 40)] public int initialNearbyZombieCount = 16;
        public float minZombieDistanceFromPlayer = 15f;

        [Header("Dynamic Zombie Spawning & Respawn")]
        public bool enableDynamicZombieSpawning = true;
        [Min(2f)] public float zombieSpawnInterval = 12f;
        [Range(1, 10)] public int zombiesPerWave = 3;
        public float minDynamicSpawnDistance = 16f;
        public float maxDynamicSpawnDistance = 40f;
        [Min(5f)] public float zombieRespawnDelay = 25f;
        [Range(20, 300)] public int maxAliveZombies = 220;

        [Header("Extraction Points")]
        public GameObject extractionPointPrefab;
        [Range(1, 3)] public int maxExtractionPoints = 2;
        public float extractionSize = 2.2f;
        public float minExtractionDistanceFromPlayer = 30f;
        public float minDistanceBetweenExtractions = 40f;

        [Header("City Ambience")]
        public AudioClip ambienceClip;
        [Range(0f, 1f)] public float ambienceVolume = 0.45f;

        [Header("Debug & Seed Controls")]
        [Tooltip("F1 toggles Seed HUD, F5 generates a new random city (never conflicts with R).")]
        public bool enableDebugHotkeys = true;
        public bool showHUD = false;

        public int LastGeneratedSeed => seed;
        public Vector3 PlayerSpawnPosition { get; private set; }

        private struct Parcel
        {
            public int x, z, w, d;
        }

        private CityTileKind[,] _tiles;
        private Transform _cityRoot;
        private Transform _spawnPointMarker;
        private NavMeshSurface _navMeshSurface;

        private class TrackedZombie
        {
            public ZombieHealth health;
            public Vector3 homePos;
            public bool pendingRespawn;
            public float respawnTime;
        }

        private readonly List<Transform> _lootAnchors = new List<Transform>();
        private readonly List<(Vector3 pos, bool horizontal)> _roadSpawnLanes = new List<(Vector3, bool)>();
        private readonly List<Vector3> _interiorSpawnHints = new List<Vector3>();
        private readonly List<TrackedZombie> _trackedZombies = new List<TrackedZombie>();
        private Transform _zombiesRoot;
        private PlayerHealth _cachedPlayerHealth;
        private AudioSource _ambienceSource;
        private float _nextZombieWaveTime;

        private int _grappleLayer = -1;
        private int _enterableCount;
        private int _parkCount;
        private int _chestCount;
        private int _zombieSpawnedCount;
        private int _extractionCount;
        private string _seedInputBuffer = "";

        private Material _matAsphalt;
        private Material _matSidewalk;
        private Material _matRoadLine;
        private Material _matParkGrass;
        private Material _matParkPath;
        private Material _matFountainWater;
        private Material _matPergolaWood;
        private Material _matPoleDark;
        private Material _matLampGlow;
        private Material _matAutumnOrange;
        private Material _matAutumnRed;
        private Material _matAutumnGold;
        private Material _matLeafGreen;
        private Material _matTrunk;
        private Material _matBarrier;
        private Material _matManholeIron;
        private Material _matManholeSteel;
        private Material _matExtractionGlow;

        private void Start()
        {
            if (useFixedSeed || !randomizeOnStart)
                GenerateCity(seed);
            else
                GenerateRandomCity();

            StartCityAmbience();
        }

        private void StartCityAmbience()
        {
            AudioClip clip = ambienceClip != null
                ? ambienceClip
                : Resources.Load<AudioClip>("Audio/City_Ambience");

            if (clip == null) return;

            if (_ambienceSource == null)
                _ambienceSource = GetComponent<AudioSource>();
            if (_ambienceSource == null)
                _ambienceSource = gameObject.AddComponent<AudioSource>();

            _ambienceSource.clip = clip;
            _ambienceSource.loop = true;
            _ambienceSource.playOnAwake = false;
            _ambienceSource.spatialBlend = 0f;
            _ambienceSource.volume = ambienceVolume;
            if (!_ambienceSource.isPlaying)
                _ambienceSource.Play();
        }

        private void Update()
        {
            UpdateDynamicZombieSpawner();

            if (!enableDebugHotkeys) return;

            bool pressedF1 = false;
            bool pressedF5 = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.f1Key.wasPressedThisFrame) pressedF1 = true;
                if (Keyboard.current.f5Key.wasPressedThisFrame) pressedF5 = true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.F1)) pressedF1 = true;
            if (Input.GetKeyDown(KeyCode.F5)) pressedF5 = true;
#endif
            if (pressedF1)
            {
                showHUD = !showHUD;
                _seedInputBuffer = seed.ToString();
            }

            if (pressedF5)
            {
                useFixedSeed = false;
                GenerateRandomCity();
            }
        }

        [ContextMenu("Generate Random City")]
        public void GenerateRandomCity()
        {
            GenerateCity(System.Guid.NewGuid().GetHashCode());
        }

        [ContextMenu("Regenerate Current Seed")]
        public void RegenerateCurrentSeed()
        {
            GenerateCity(seed);
        }

        public void GenerateCity(int newSeed)
        {
            if (tileSize < 16f) tileSize = 16f;
            seed = newSeed;
            _seedInputBuffer = seed.ToString();
            _grappleLayer = LayerMask.NameToLayer(grappleableLayerName);
            EnsureBaseMaterials();

            ClearPreviousCity();
            _lootAnchors.Clear();
            _roadSpawnLanes.Clear();
            _interiorSpawnHints.Clear();
            _enterableCount = 0;
            _parkCount = 0;

            System.Random rng = new System.Random(seed);

            // 1. Carve an organic, non-uniform street network (T-junctions, L-turns, irregular spacing)
            CarveOrganicRoadNetwork(rng);

            // 2. Build base asphalt, zebra crosswalks, road lines, streetlights, and perimeter barriers
            BuildRoadTilesAndPerimeter(rng);

            // 3. Partition remaining land tiles into varied 1x1, 2x1, 1x2, and 2x2 parcels
            List<Parcel> parcels = PartitionIntoParcels(rng);

            // 4. Populate parcels with 6 enterable building archetypes, Clocktower plaza, and Fountain/Pergola parks
            PopulateParcels(parcels, rng);

            // 5. Place in-lane vehicles along roads
            SpawnInLaneVehicles(rng);

            // 6. Pick safe Player Spawn on a central avenue facing the Clocktower / vibrant shops
            ComputePlayerSpawnPoint();

            // 7. Sync physics & bake NavMesh across streets, doorways, stairs, interiors, and rooftops
            Physics.SyncTransforms();
            if (buildNavMeshOnGenerate)
                RebuildNavMesh();

            // 8. Spawn LootChests & Zombies
            SpawnLootChests(seed + 101);
            SpawnExtractionPoints(seed + 303);
            if (Application.isPlaying)
            {
                if (teleportPlayerOnGenerate) TeleportPlayerToSpawn();
                SpawnZombies(seed + 202);
            }

            Debug.Log($"[CityMapGen] Organic City ({gridWidth}x{gridDepth}) | Seed: {seed} | Enterable Buildings: {_enterableCount} | Parks: {_parkCount} | Chests: {_chestCount} | Extractions: {_extractionCount} | Zombies: {_zombieSpawnedCount}");
        }

        private void CarveOrganicRoadNetwork(System.Random rng)
        {
            _tiles = new CityTileKind[gridWidth, gridDepth];

            int midX = gridWidth / 2;
            int midZ = gridDepth / 2;

            // Main N-S boulevard and main E-W avenue (slightly jittered around center for variety)
            int mainX = Mathf.Clamp(midX + rng.Next(-1, 2), 2, gridWidth - 3);
            int mainZ = Mathf.Clamp(midZ + rng.Next(-1, 2), 2, gridDepth - 3);

            for (int z = 0; z < gridDepth; z++) _tiles[mainX, z] = CityTileKind.Road;
            for (int x = 0; x < gridWidth; x++) _tiles[x, mainZ] = CityTileKind.Road;

            // Secondary vertical avenues at irregular 2-3 tile spacing (some stop at T-junctions!)
            List<int> vRoads = new List<int> { mainX };
            int xCursor = mainX - rng.Next(2, 4);
            while (xCursor >= 1)
            {
                vRoads.Add(xCursor);
                int zStart = rng.NextDouble() < 0.35 ? mainZ : 0;
                int zEnd = (zStart == 0 && rng.NextDouble() < 0.35) ? mainZ : gridDepth - 1;
                for (int z = zStart; z <= zEnd; z++) _tiles[xCursor, z] = CityTileKind.Road;
                xCursor -= rng.Next(2, 4);
            }
            xCursor = mainX + rng.Next(2, 4);
            while (xCursor <= gridWidth - 2)
            {
                vRoads.Add(xCursor);
                int zStart = rng.NextDouble() < 0.35 ? mainZ : 0;
                int zEnd = (zStart == 0 && rng.NextDouble() < 0.35) ? mainZ : gridDepth - 1;
                for (int z = zStart; z <= zEnd; z++) _tiles[xCursor, z] = CityTileKind.Road;
                xCursor += rng.Next(2, 4);
            }

            // Secondary horizontal avenues at irregular 2-3 tile spacing (creating organic T-junctions & L-turns)
            int zCursor = mainZ - rng.Next(2, 4);
            while (zCursor >= 1)
            {
                int xStart = rng.NextDouble() < 0.35 ? mainX : 0;
                int xEnd = (xStart == 0 && rng.NextDouble() < 0.35) ? mainX : gridWidth - 1;
                for (int x = xStart; x <= xEnd; x++) _tiles[x, zCursor] = CityTileKind.Road;
                zCursor -= rng.Next(2, 4);
            }
            zCursor = mainZ + rng.Next(2, 4);
            while (zCursor <= gridDepth - 2)
            {
                int xStart = rng.NextDouble() < 0.35 ? mainX : 0;
                int xEnd = (xStart == 0 && rng.NextDouble() < 0.35) ? mainX : gridWidth - 1;
                for (int x = xStart; x <= xEnd; x++) _tiles[x, zCursor] = CityTileKind.Road;
                zCursor += rng.Next(2, 4);
            }
        }

        private void BuildRoadTilesAndPerimeter(System.Random rng)
        {
            Transform roadRoot = new GameObject("RoadsAndPerimeter").transform;
            roadRoot.SetParent(_cityRoot, false);

            float totalW = gridWidth * tileSize;
            float totalD = gridDepth * tileSize;

            // Continuous dark charcoal asphalt ground bed
            GameObject asphalt = CreateBox(roadRoot, "AsphaltBase", new Vector3(0f, -0.25f, 0f), new Vector3(totalW + 6f, 0.5f, totalD + 6f), _matAsphalt);
            ApplyGrappleLayer(asphalt);

            Transform markingsRoot = new GameObject("RoadMarkings").transform;
            markingsRoot.SetParent(roadRoot, false);
            Transform lampsRoot = new GameObject("StreetLamps").transform;
            lampsRoot.SetParent(roadRoot, false);

            for (int z = 0; z < gridDepth; z++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    if (_tiles[x, z] != CityTileKind.Road) continue;

                    Vector3 center = TileToWorld(x, z);
                    bool n = IsRoad(x, z + 1);
                    bool s = IsRoad(x, z - 1);
                    bool e = IsRoad(x + 1, z);
                    bool w = IsRoad(x - 1, z);
                    int degree = (n ? 1 : 0) + (s ? 1 : 0) + (e ? 1 : 0) + (w ? 1 : 0);

                    if (degree >= 3)
                    {
                        // Intersection: crisp white zebra crosswalks on every incoming road arm!
                        if (n) BuildCrosswalk(markingsRoot, center + new Vector3(0f, 0.015f, tileSize * 0.40f), true);
                        if (s) BuildCrosswalk(markingsRoot, center + new Vector3(0f, 0.015f, -tileSize * 0.40f), true);
                        if (e) BuildCrosswalk(markingsRoot, center + new Vector3(tileSize * 0.40f, 0.015f, 0f), false);
                        if (w) BuildCrosswalk(markingsRoot, center + new Vector3(-tileSize * 0.40f, 0.015f, 0f), false);
                    }
                    else if (n && s && !e && !w)
                    {
                        // Straight N-S road: white center dashes + lamps on sides
                        CreateVisualStrip(markingsRoot, "DashZ", center + new Vector3(0f, 0.015f, -3.2f), new Vector3(0.24f, 0.02f, 3.0f), _matRoadLine);
                        CreateVisualStrip(markingsRoot, "DashZ", center + new Vector3(0f, 0.015f, 3.2f), new Vector3(0.24f, 0.02f, 3.0f), _matRoadLine);
                        _roadSpawnLanes.Add((center, false));

                        if (z % 2 == 0)
                        {
                            if (!IsRoad(x - 1, z)) BuildStreetLamp(lampsRoot, center + new Vector3(-tileSize * 0.45f, 0.14f, 0f), 90f);
                            if (!IsRoad(x + 1, z)) BuildStreetLamp(lampsRoot, center + new Vector3(tileSize * 0.45f, 0.14f, 0f), -90f);
                        }
                    }
                    else if (e && w && !n && !s)
                    {
                        // Straight E-W road: white center dashes + lamps on sides
                        CreateVisualStrip(markingsRoot, "DashX", center + new Vector3(-3.2f, 0.015f, 0f), new Vector3(3.0f, 0.02f, 0.24f), _matRoadLine);
                        CreateVisualStrip(markingsRoot, "DashX", center + new Vector3(3.2f, 0.015f, 0f), new Vector3(3.0f, 0.02f, 0.24f), _matRoadLine);
                        _roadSpawnLanes.Add((center, true));

                        if (x % 2 == 0)
                        {
                            if (!IsRoad(x, z - 1)) BuildStreetLamp(lampsRoot, center + new Vector3(0f, 0.14f, -tileSize * 0.45f), 0f);
                            if (!IsRoad(x, z + 1)) BuildStreetLamp(lampsRoot, center + new Vector3(0f, 0.14f, tileSize * 0.45f), 180f);
                        }
                    }
                    else
                    {
                        _roadSpawnLanes.Add((center, e || w));
                    }
                }
            }

            // Perimeter walls
            float wallH = 4.5f;
            float wallT = 1.4f;
            ApplyGrappleLayer(CreateBox(roadRoot, "PerimeterN", new Vector3(0f, wallH * 0.5f, totalD * 0.5f + wallT * 0.5f), new Vector3(totalW + wallT * 2f, wallH, wallT), _matBarrier));
            ApplyGrappleLayer(CreateBox(roadRoot, "PerimeterS", new Vector3(0f, wallH * 0.5f, -totalD * 0.5f - wallT * 0.5f), new Vector3(totalW + wallT * 2f, wallH, wallT), _matBarrier));
            ApplyGrappleLayer(CreateBox(roadRoot, "PerimeterE", new Vector3(totalW * 0.5f + wallT * 0.5f, wallH * 0.5f, 0f), new Vector3(wallT, wallH, totalD), _matBarrier));
            ApplyGrappleLayer(CreateBox(roadRoot, "PerimeterW", new Vector3(-totalW * 0.5f - wallT * 0.5f, wallH * 0.5f, 0f), new Vector3(wallT, wallH, totalD), _matBarrier));
        }

        private void BuildCrosswalk(Transform parent, Vector3 pos, bool stripesAlongZ)
        {
            for (int i = -2; i <= 2; i++)
            {
                Vector3 offset = stripesAlongZ ? new Vector3(i * 1.45f, 0f, 0f) : new Vector3(0f, 0f, i * 1.45f);
                Vector3 scale = stripesAlongZ ? new Vector3(0.75f, 0.02f, 2.2f) : new Vector3(2.2f, 0.02f, 0.75f);
                CreateVisualStrip(parent, "Zebra", pos + offset, scale, _matRoadLine);
            }
        }

        private List<Parcel> PartitionIntoParcels(System.Random rng)
        {
            bool[,] used = new bool[gridWidth, gridDepth];
            List<Parcel> parcels = new List<Parcel>();

            for (int z = 0; z < gridDepth; z++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    if (_tiles[x, z] != CityTileKind.Block || used[x, z]) continue;

                    // Try merging into organic 2x2, 2x1, or 1x2 parcels for varied non-square city blocks!
                    bool can2x2 = CanClaim(x, z, 2, 2, used);
                    bool can2x1 = CanClaim(x, z, 2, 1, used);
                    bool can1x2 = CanClaim(x, z, 1, 2, used);

                    int w = 1, d = 1;
                    double r = rng.NextDouble();
                    if (can2x2 && r < 0.35) { w = 2; d = 2; }
                    else if (can2x1 && r < 0.65) { w = 2; d = 1; }
                    else if (can1x2 && r < 0.85) { w = 1; d = 2; }

                    for (int dz = 0; dz < d; dz++)
                        for (int dx = 0; dx < w; dx++)
                            used[x + dx, z + dz] = true;

                    parcels.Add(new Parcel { x = x, z = z, w = w, d = d });
                }
            }
            return parcels;
        }

        private bool CanClaim(int x, int z, int w, int d, bool[,] used)
        {
            if (x + w > gridWidth || z + d > gridDepth) return false;
            for (int dz = 0; dz < d; dz++)
                for (int dx = 0; dx < w; dx++)
                    if (_tiles[x + dx, z + dz] != CityTileKind.Block || used[x + dx, z + dz])
                        return false;
            return true;
        }

        private void PopulateParcels(List<Parcel> parcels, System.Random rng)
        {
            Transform parcelsRoot = new GameObject("CityParcels").transform;
            parcelsRoot.SetParent(_cityRoot, false);

            // Pick the best central parcel for the Iconic Civic Clocktower & another for a Signature Fountain Park
            Vector2 mapCenter = new Vector2(gridWidth * 0.5f, gridDepth * 0.5f);
            int clocktowerIdx = -1;
            int mainParkIdx = -1;
            float bestClockDist = float.MaxValue;
            float bestParkDist = float.MaxValue;

            for (int i = 0; i < parcels.Count; i++)
            {
                Parcel p = parcels[i];
                float dist = Vector2.Distance(new Vector2(p.x + p.w * 0.5f, p.z + p.d * 0.5f), mapCenter);
                if (p.w * p.d >= 2 && dist < bestClockDist)
                {
                    bestClockDist = dist;
                    clocktowerIdx = i;
                }
            }
            for (int i = 0; i < parcels.Count; i++)
            {
                if (i == clocktowerIdx) continue;
                Parcel p = parcels[i];
                float dist = Vector2.Distance(new Vector2(p.x + p.w * 0.5f, p.z + p.d * 0.5f), mapCenter);
                if (dist < bestParkDist)
                {
                    bestParkDist = dist;
                    mainParkIdx = i;
                }
            }

            for (int i = 0; i < parcels.Count; i++)
            {
                Parcel p = parcels[i];
                float pw = p.w * tileSize;
                float pd = p.d * tileSize;
                Vector3 center = ParcelToWorld(p);

                Transform parcelRoot = new GameObject($"Parcel_{p.x}_{p.z}_{p.w}x{p.d}").transform;
                parcelRoot.SetParent(parcelsRoot, false);
                parcelRoot.position = center;

                bool isMainPark = (i == mainParkIdx);
                bool isPark = isMainPark || (i != clocktowerIdx && rng.NextDouble() < parkParcelChance);

                float sidewalkH = 0.14f;
                Material padMat = isPark ? _matParkGrass : _matSidewalk;
                GameObject pad = CreateBox(parcelRoot, "ParcelPad", new Vector3(0f, sidewalkH * 0.5f, 0f), new Vector3(pw, sidewalkH, pd), padMat);
                ApplyGrappleLayer(pad);

                // Clean white curb border around parks so they pop visually against dark asphalt!
                if (isPark)
                {
                    ApplyGrappleLayer(CreateBox(parcelRoot, "CurbN", new Vector3(0f, sidewalkH * 0.55f, pd * 0.5f - 0.55f), new Vector3(pw, sidewalkH + 0.02f, 1.1f), _matSidewalk));
                    ApplyGrappleLayer(CreateBox(parcelRoot, "CurbS", new Vector3(0f, sidewalkH * 0.55f, -pd * 0.5f + 0.55f), new Vector3(pw, sidewalkH + 0.02f, 1.1f), _matSidewalk));
                    ApplyGrappleLayer(CreateBox(parcelRoot, "CurbE", new Vector3(pw * 0.5f - 0.55f, sidewalkH * 0.55f, 0f), new Vector3(1.1f, sidewalkH + 0.02f, pd), _matSidewalk));
                    ApplyGrappleLayer(CreateBox(parcelRoot, "CurbW", new Vector3(-pw * 0.5f + 0.55f, sidewalkH * 0.55f, 0f), new Vector3(1.1f, sidewalkH + 0.02f, pd), _matSidewalk));
                    BuildStylizedPark(parcelRoot, pw, pd, sidewalkH, rng);
                    _parkCount++;
                    continue;
                }

                float streetFacingYaw = FindStreetFacingYaw(p, rng);

                if (i == clocktowerIdx)
                {
                    // Iconic Enterable Civic Clocktower + Front Courtyard Trees!
                    CityBuildingBuilder.BuildEnterableBuilding(
                        "CivicTownhall", center + Vector3.up * sidewalkH, streetFacingYaw, 3, 3, 2,
                        BuildingArchetype.CivicClocktower, modularKit, rng, parcelRoot, _grappleLayer, _lootAnchors);
                    _interiorSpawnHints.Add(center + Vector3.up * 0.5f);
                    _enterableCount++;

                    // Flanking autumn-orange Low-Poly trees (just like the reference image!)
                    BuildStylizedAutumnTree(parcelRoot, new Vector3(-pw * 0.36f, sidewalkH, -pd * 0.36f), 1.25f, rng);
                    BuildStylizedAutumnTree(parcelRoot, new Vector3(pw * 0.36f, sidewalkH, pd * 0.36f), 1.15f, rng);
                    continue;
                }

                // Populate building parcels with guaranteed >= 4m walkable alleys & clear doorways!
                if (p.w == 2 && p.d == 2)
                {
                    // 2x2 parcel (32m x 32m): 3 spaced enterable buildings (2 Narrow + 1 Wide) + open corner courtyard
                    // Slot A (-8.5, -8.0): 8x12 -> X[-12.5..-4.5], Z[-14..-2]
                    // Slot B (+7.5, -8.0): 12x12 -> X[+1.5..+13.5], Z[-14..-2]  (6m alley from A!)
                    // Slot C (-8.5, +8.0): 8x12 -> X[-12.5..-4.5], Z[+2..+14]   (4m courtyard behind A!)
                    PlaceRowBuilding(parcelRoot, center + new Vector3(-8.5f, sidewalkH, -8.0f), 0f, 2, 3, rng);
                    PlaceRowBuilding(parcelRoot, center + new Vector3(7.5f, sidewalkH, -8.0f), 0f, 3, 3, rng);
                    PlaceRowBuilding(parcelRoot, center + new Vector3(-8.5f, sidewalkH, 8.0f), 180f, 2, 3, rng);

                    // Open NE courtyard with autumn tree & wooden pergola
                    BuildStylizedAutumnTree(parcelRoot, new Vector3(9.5f, sidewalkH, 9.5f), 1.3f, rng);
                    BuildWoodenPergola(parcelRoot, new Vector3(6.5f, sidewalkH, 5.5f), 0f);
                }
                else if (p.w == 2 && p.d == 1)
                {
                    // 2x1 row block (32m x 16m): ALWAYS face South (0) or North (180) so doors NEVER face each other!
                    float rowYaw = IsRoad(p.x, p.z - 1) || IsRoad(p.x + 1, p.z - 1)
                        ? 0f
                        : (IsRoad(p.x, p.z + 1) || IsRoad(p.x + 1, p.z + 1) ? 180f : (rng.NextDouble() < 0.5 ? 0f : 180f));
                    PlaceRowBuilding(parcelRoot, center + new Vector3(-9.5f, sidewalkH, 0f), rowYaw, 2, 3, rng);
                    PlaceRowBuilding(parcelRoot, center + new Vector3(7.5f, sidewalkH, 0f), rowYaw, 3, 3, rng);
                }
                else if (p.w == 1 && p.d == 2)
                {
                    // 1x2 row block (16m x 32m): ALWAYS face West (90) or East (-90) so doors NEVER face each other!
                    float rowYaw = IsRoad(p.x - 1, p.z) || IsRoad(p.x - 1, p.z + 1)
                        ? 90f
                        : (IsRoad(p.x + 1, p.z) || IsRoad(p.x + 1, p.z + 1) ? -90f : (rng.NextDouble() < 0.5 ? 90f : -90f));
                    PlaceRowBuilding(parcelRoot, center + new Vector3(0f, sidewalkH, -9.5f), rowYaw, 2, 3, rng);
                    PlaceRowBuilding(parcelRoot, center + new Vector3(0f, sidewalkH, 7.5f), rowYaw, 3, 3, rng);
                }
                else
                {
                    // 1x1 parcel (14m x 14m): Single distinct corner building (or optional scaled CityBuilder landmark)
                    if (includeExteriorOnlyBuildings && skyscraperPrefabs != null && skyscraperPrefabs.Length > 0 && rng.NextDouble() < 0.25)
                    {
                        GameObject prefab = PickRandom(skyscraperPrefabs, rng);
                        GameObject inst = SpawnAutoScaledModel(prefab, parcelRoot, new Vector3(0f, sidewalkH, 0f), streetFacingYaw, 10.5f, 0f, 18f, true);
                        ApplyGrappleLayer(inst);
                    }
                    else
                    {
                        PlaceRowBuilding(parcelRoot, center + Vector3.up * sidewalkH, streetFacingYaw, 2, 3, rng);
                    }
                }
            }
        }

        private void PlaceRowBuilding(Transform parent, Vector3 worldPos, float yaw, int cellsX, int cellsZ, System.Random rng)
        {
            BuildingArchetype arch = PickRandomArchetype(rng);
            int stories = PickStoriesForArchetype(arch, rng);
            CityBuildingBuilder.BuildEnterableBuilding(
                "CityBuilding", worldPos, yaw, cellsX, cellsZ, stories,
                arch, modularKit, rng, parent, _grappleLayer, _lootAnchors);
            _interiorSpawnHints.Add(worldPos + Vector3.up * 0.5f);
            _enterableCount++;
        }

        private static BuildingArchetype PickRandomArchetype(System.Random rng)
        {
            double r = rng.NextDouble();
            if (r < 0.24) return BuildingArchetype.CornerShop;
            if (r < 0.48) return BuildingArchetype.SteppedApartment;
            if (r < 0.70) return BuildingArchetype.DowntownOffice;
            if (r < 0.86) return BuildingArchetype.CornerCafe;
            return BuildingArchetype.IndustrialLoft;
        }

        private static int PickStoriesForArchetype(BuildingArchetype arch, System.Random rng)
        {
            return arch switch
            {
                BuildingArchetype.CornerShop => rng.Next(1, 3),       // 1-2 stories
                BuildingArchetype.CornerCafe => rng.Next(1, 3),       // 1-2 stories
                BuildingArchetype.SteppedApartment => rng.Next(2, 4), // 2-3 stories + penthouse
                BuildingArchetype.DowntownOffice => rng.Next(3, 5),   // 3-4 stories + penthouse + mast!
                BuildingArchetype.IndustrialLoft => rng.Next(2, 4),   // 2-3 stories
                _ => 2
            };
        }

        private void BuildStylizedPark(Transform parent, float pw, float pd, float baseY, System.Random rng)
        {
            // Winding bright stone walkways crossing the warm grass lawn
            CreateVisualStrip(parent, "PathX", new Vector3(0f, baseY + 0.02f, 0f), new Vector3(pw - 1.2f, 0.04f, 2.2f), _matParkPath);
            CreateVisualStrip(parent, "PathZ", new Vector3(0f, baseY + 0.02f, 0f), new Vector3(2.2f, 0.04f, pd - 1.2f), _matParkPath);

            // Stylized Low-Poly Water Fountain in the center!
            BuildFountain(parent, new Vector3(0f, baseY, 0f));

            // Wooden Pergola with Bench (signature detail from the reference image!)
            if (pw >= 18f || pd >= 18f)
            {
                float px = pw >= 18f ? pw * 0.26f : 0f;
                float pz = pd >= 18f ? pd * 0.26f : -pd * 0.24f;
                BuildWoodenPergola(parent, new Vector3(px, baseY, pz), 0f);
            }

            // Vibrant autumn-orange, red & emerald Low-Poly trees around corners (awesome grapple anchors!)
            float ox = pw * 0.34f;
            float oz = pd * 0.34f;
            BuildStylizedAutumnTree(parent, new Vector3(-ox, baseY, -oz), Mathf.Lerp(1.0f, 1.45f, (float)rng.NextDouble()), rng);
            BuildStylizedAutumnTree(parent, new Vector3(ox, baseY, -oz), Mathf.Lerp(0.95f, 1.35f, (float)rng.NextDouble()), rng);
            BuildStylizedAutumnTree(parent, new Vector3(-ox, baseY, oz), Mathf.Lerp(1.0f, 1.45f, (float)rng.NextDouble()), rng);
            if (pw >= 18f && pd >= 18f)
                BuildStylizedAutumnTree(parent, new Vector3(ox, baseY, oz), Mathf.Lerp(1.1f, 1.5f, (float)rng.NextDouble()), rng);

            GameObject parkLoot = new GameObject(LowPolyModels.LootAnchorName);
            parkLoot.transform.SetParent(parent, false);
            parkLoot.transform.localPosition = new Vector3(-3.2f, baseY + 0.05f, 0f);
            _lootAnchors.Add(parkLoot.transform);
        }

        private void BuildFountain(Transform parent, Vector3 localPos)
        {
            Transform f = new GameObject("ParkFountain").transform;
            f.SetParent(parent, false);
            f.localPosition = localPos;
            CreateBox(f, "BasinOuter", new Vector3(0f, 0.35f, 0f), new Vector3(4.2f, 0.70f, 4.2f), _matSidewalk);
            CreateBox(f, "WaterPool", new Vector3(0f, 0.62f, 0f), new Vector3(3.4f, 0.24f, 3.4f), _matFountainWater);
            CreateBox(f, "Pedestal", new Vector3(0f, 1.10f, 0f), new Vector3(0.85f, 1.40f, 0.85f), _matSidewalk);
            CreateBox(f, "TopBowl", new Vector3(0f, 1.85f, 0f), new Vector3(1.85f, 0.30f, 1.85f), _matSidewalk);
            CreateBox(f, "TopWater", new Vector3(0f, 2.04f, 0f), new Vector3(1.45f, 0.14f, 1.45f), _matFountainWater);
            MarkNavMeshNotWalkable(f.gameObject);
            ApplyGrappleLayer(f.gameObject);
        }

        private void BuildWoodenPergola(Transform parent, Vector3 localPos, float rotY)
        {
            Transform p = new GameObject("WoodenPergola").transform;
            p.SetParent(parent, false);
            p.localPosition = localPos;
            p.localRotation = Quaternion.Euler(0f, rotY, 0f);

            float w = 4.4f, d = 3.2f, h = 3.2f;
            CreateBox(p, "PostFL", new Vector3(-w * 0.45f, h * 0.5f, -d * 0.45f), new Vector3(0.24f, h, 0.24f), _matPergolaWood);
            CreateBox(p, "PostFR", new Vector3(w * 0.45f, h * 0.5f, -d * 0.45f), new Vector3(0.24f, h, 0.24f), _matPergolaWood);
            CreateBox(p, "PostBL", new Vector3(-w * 0.45f, h * 0.5f, d * 0.45f), new Vector3(0.24f, h, 0.24f), _matPergolaWood);
            CreateBox(p, "PostBR", new Vector3(w * 0.45f, h * 0.5f, d * 0.45f), new Vector3(0.24f, h, 0.24f), _matPergolaWood);
            MarkNavMeshIgnore(CreateBox(p, "BeamF", new Vector3(0f, h, -d * 0.45f), new Vector3(w + 0.4f, 0.22f, 0.22f), _matPergolaWood));
            MarkNavMeshIgnore(CreateBox(p, "BeamB", new Vector3(0f, h, d * 0.45f), new Vector3(w + 0.4f, 0.22f, 0.22f), _matPergolaWood));
            for (int i = -3; i <= 3; i++)
                MarkNavMeshIgnore(CreateBox(p, $"Rafter_{i}", new Vector3(i * 0.65f, h + 0.16f, 0f), new Vector3(0.16f, 0.16f, d + 0.6f), _matPergolaWood));
            MarkNavMeshNotWalkable(CreateBox(p, "BenchSeat", new Vector3(0f, 0.52f, 0.3f), new Vector3(2.4f, 0.14f, 0.65f), _matPergolaWood));
            MarkNavMeshNotWalkable(CreateBox(p, "BenchBack", new Vector3(0f, 0.92f, 0.60f), new Vector3(2.4f, 0.55f, 0.12f), _matPergolaWood));
            ApplyGrappleLayer(p.gameObject);
        }

        private void BuildStylizedAutumnTree(Transform parent, Vector3 localPos, float scale, System.Random rng)
        {
            GameObject tree = LowPolyModels.CreateOakTree(parent.TransformPoint(localPos), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), scale, parent);
            double r = rng.NextDouble();
            Material leafMat = r < 0.45 ? _matAutumnOrange : (r < 0.68 ? _matAutumnRed : (r < 0.84 ? _matAutumnGold : _matLeafGreen));
            foreach (MeshRenderer mr in tree.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr.name.StartsWith("Crown")) mr.sharedMaterial = leafMat;
                else if (mr.name == "Trunk") mr.sharedMaterial = _matTrunk;
            }
            Transform crown = tree.transform.Find("GrappleCrown");
            if (crown != null) MarkNavMeshIgnore(crown.gameObject);
            ApplyGrappleLayer(tree);
        }

        private void BuildStreetLamp(Transform parent, Vector3 worldPos, float rotY)
        {
            Transform lamp = new GameObject("StreetLamp").transform;
            lamp.SetParent(parent, false);
            lamp.position = worldPos;
            lamp.rotation = Quaternion.Euler(0f, rotY, 0f);

            CreateBox(lamp, "Pole", new Vector3(0f, 3.6f, 0f), new Vector3(0.24f, 7.2f, 0.24f), _matPoleDark);
            CreateBox(lamp, "Arm", new Vector3(0f, 7.05f, 0.95f), new Vector3(0.20f, 0.20f, 2.0f), _matPoleDark);
            CreateBox(lamp, "LampHead", new Vector3(0f, 6.92f, 1.85f), new Vector3(0.45f, 0.16f, 0.68f), _matLampGlow);
            GameObject lightObj = new GameObject("LampLight");
            lightObj.transform.SetParent(lamp, false);
            lightObj.transform.localPosition = new Vector3(0f, 6.75f, 1.85f);
            lightObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Light spot = lightObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1.0f, 0.82f, 0.5f);
            spot.intensity = 22f;
            spot.range = 16f;
            spot.spotAngle = 105f;
            spot.shadows = LightShadows.None;
            
            MarkNavMeshNotWalkable(lamp.gameObject);
            ApplyGrappleLayer(lamp.gameObject);
        }

        private void SpawnInLaneVehicles(System.Random rng)
        {
            if (vehiclePrefabs == null || vehiclePrefabs.Length == 0 || parkedVehicleCount <= 0 || _roadSpawnLanes.Count == 0)
                return;

            Transform vehiclesRoot = new GameObject("StreetVehicles").transform;
            vehiclesRoot.SetParent(_cityRoot, false);

            List<(Vector3 pos, bool horizontal)> shuffled = new List<(Vector3, bool)>(_roadSpawnLanes);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            int toSpawn = Mathf.Min(parkedVehicleCount, shuffled.Count);
            for (int i = 0; i < toSpawn; i++)
            {
                var lane = shuffled[i];
                bool flipDir = rng.NextDouble() < 0.5;
                Vector3 laneOffset = lane.horizontal
                    ? new Vector3(0f, 0f, flipDir ? 2.4f : -2.4f)
                    : new Vector3(flipDir ? 2.4f : -2.4f, 0f, 0f);
                float yaw = lane.horizontal ? (flipDir ? 90f : 270f) : (flipDir ? 0f : 180f);

                GameObject prefab = PickRandom(vehiclePrefabs, rng);
                if (prefab == null) continue;

                bool isLarge = prefab.name.Contains("Bus") || prefab.name.Contains("Truck");
                float targetLen = isLarge ? 7.2f : 4.3f;

                GameObject veh = SpawnAutoScaledModel(
                    prefab, vehiclesRoot, lane.pos + laneOffset, yaw,
                    targetFootprint: targetLen, minHeight: 0f, maxHeight: isLarge ? 3.6f : 2.2f, addMeshColliders: true);
                MarkNavMeshNotWalkable(veh);
                ApplyGrappleLayer(veh);
            }
        }

        private void ComputePlayerSpawnPoint()
        {
            Vector3 bestPos = Vector3.up * 1.4f;
            float bestDist = float.MaxValue;
            foreach (var lane in _roadSpawnLanes)
            {
                float d = lane.pos.sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    bestPos = lane.pos + Vector3.up * 1.3f;
                }
            }

            PlayerSpawnPosition = bestPos;
            GameObject marker = new GameObject("PlayerSpawnPoint");
            marker.transform.SetParent(_cityRoot, false);
            marker.transform.position = PlayerSpawnPosition;
            marker.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            _spawnPointMarker = marker.transform;
        }

        private float FindStreetFacingYaw(Parcel p, System.Random rng)
        {
            // Building front doorway is on local -Z, so rotY=0 faces South (-Z), rotY=180 faces North (+Z), rotY=90 faces West (-X), rotY=-90 faces East (+X)
            List<float> candidates = new List<float>();
            if (IsRoad(p.x, p.z - 1)) candidates.Add(0f);
            if (IsRoad(p.x, p.z + p.d)) candidates.Add(180f);
            if (IsRoad(p.x - 1, p.z)) candidates.Add(90f);
            if (IsRoad(p.x + p.w, p.z)) candidates.Add(-90f);
            if (candidates.Count == 0) return rng.Next(4) * 90f;
            return candidates[rng.Next(candidates.Count)];
        }

        private bool IsRoad(int x, int z)
        {
            if (x < 0 || x >= gridWidth || z < 0 || z >= gridDepth) return false;
            return _tiles[x, z] == CityTileKind.Road;
        }

        private Vector3 TileToWorld(int x, int z)
        {
            float ox = -gridWidth * tileSize * 0.5f;
            float oz = -gridDepth * tileSize * 0.5f;
            return new Vector3(ox + (x + 0.5f) * tileSize, 0f, oz + (z + 0.5f) * tileSize);
        }

        private Vector3 ParcelToWorld(Parcel p)
        {
            float ox = -gridWidth * tileSize * 0.5f;
            float oz = -gridDepth * tileSize * 0.5f;
            return new Vector3(ox + (p.x + p.w * 0.5f) * tileSize, 0f, oz + (p.z + p.d * 0.5f) * tileSize);
        }

        private GameObject SpawnAutoScaledModel(
            GameObject prefab,
            Transform parent,
            Vector3 localPos,
            float yaw,
            float targetFootprint,
            float minHeight,
            float maxHeight,
            bool addMeshColliders)
        {
            GameObject pivot = new GameObject(prefab.name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = localPos;
            pivot.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            pivot.transform.localScale = Vector3.one;

            GameObject inst = Instantiate(prefab, pivot.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = prefab.transform.localRotation;
            inst.transform.localScale = prefab.transform.localScale;

            Bounds b = ComputeWorldRendererBounds(pivot);
            if (b.size.sqrMagnitude > 0.0001f)
            {
                float horizMax = Mathf.Max(b.size.x, b.size.z, 0.01f);
                float scale = targetFootprint / horizMax;
                if (minHeight > 0f && b.size.y * scale < minHeight && b.size.y > horizMax * 0.45f)
                    scale = Mathf.Min(minHeight / b.size.y, (targetFootprint * 1.18f) / horizMax);
                if (b.size.y * scale > maxHeight && b.size.y > 0.01f)
                    scale = maxHeight / b.size.y;

                pivot.transform.localScale = Vector3.one * Mathf.Clamp(scale, 0.15f, 30f);

                b = ComputeWorldRendererBounds(pivot);
                Vector3 desiredWorld = parent.TransformPoint(localPos);
                pivot.transform.position += new Vector3(
                    desiredWorld.x - b.center.x,
                    desiredWorld.y - b.min.y,
                    desiredWorld.z - b.center.z);
            }

            if (addMeshColliders) EnsureColliders(pivot);
            return pivot;
        }

        private static Bounds ComputeWorldRendererBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.zero);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static void EnsureColliders(GameObject root)
        {
            if (root == null) return;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
                {
                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
        }

        [ContextMenu("Rebuild NavMesh Now")]
        public void RebuildNavMesh()
        {
            if (_navMeshSurface == null)
                _navMeshSurface = GetComponent<NavMeshSurface>();
            if (_navMeshSurface == null)
                _navMeshSurface = gameObject.AddComponent<NavMeshSurface>();

            int waterLayer = LayerMask.NameToLayer("Water");
            int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
            int mask = ~0;
            if (waterLayer >= 0) mask &= ~(1 << waterLayer);
            if (ignoreRaycastLayer >= 0) mask &= ~(1 << ignoreRaycastLayer);

            _navMeshSurface.RemoveData();
            _navMeshSurface.collectObjects = CollectObjects.Children;
            _navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            _navMeshSurface.layerMask = mask;
            _navMeshSurface.BuildNavMesh();
        }

        private static void MarkNavMeshNotWalkable(GameObject obj)
        {
            if (obj == null) return;
            NavMeshModifier mod = obj.GetComponent<NavMeshModifier>();
            if (mod == null) mod = obj.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1;
        }

        private static void MarkNavMeshIgnore(GameObject obj)
        {
            if (obj == null) return;
            NavMeshModifier mod = obj.GetComponent<NavMeshModifier>();
            if (mod == null) mod = obj.AddComponent<NavMeshModifier>();
            mod.ignoreFromBuild = true;
        }

        public void TeleportPlayerToSpawn()
        {
            Transform target = playerTransform;
            if (target == null)
            {
                GameObject tagged = GameObject.FindGameObjectWithTag("Player");
                if (tagged != null) target = tagged.transform;
            }
            if (target == null) return;

            CharacterController cc = target.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            target.position = PlayerSpawnPosition;
            if (_spawnPointMarker != null)
                target.rotation = _spawnPointMarker.rotation;

            if (cc != null) cc.enabled = true;

            PlayerMovement pm = target.GetComponent<PlayerMovement>();
            if (pm != null) pm.ResetFallTracking();
        }

        private void SpawnLootChests(int s)
        {
            _chestCount = 0;
            bool hasAnyChest = lootChestPrefab != null || militaryChestPrefab != null || medicalChestPrefab != null;
            if (!hasAnyChest || (maxLootChests <= 0 && outdoorStreetChests <= 0)) return;

            System.Random rng = new System.Random(s);
            List<Transform> groundAnchors = new List<Transform>();
            List<Transform> upperAnchors = new List<Transform>();
            for (int i = 0; i < _lootAnchors.Count; i++)
            {
                if (_lootAnchors[i] == null) continue;
                if (_lootAnchors[i].position.y < 2.2f)
                    groundAnchors.Add(_lootAnchors[i]);
                else
                    upperAnchors.Add(_lootAnchors[i]);
            }

            ShuffleList(groundAnchors, rng);
            ShuffleList(upperAnchors, rng);

            List<Transform> ordered = new List<Transform>(groundAnchors.Count + upperAnchors.Count);
            ordered.AddRange(groundAnchors);
            ordered.AddRange(upperAnchors);

            Transform root = new GameObject("LootChests").transform;
            root.SetParent(_cityRoot, false);

            int toSpawn = Mathf.Min(maxLootChests, ordered.Count);
            for (int i = 0; i < toSpawn; i++)
            {
                Transform anchor = ordered[i];
                GameObject chestPrefab = PickChestPrefab(_chestCount, rng);
                if (chestPrefab == null) continue;

                Instantiate(chestPrefab, anchor.position, anchor.rotation * Quaternion.Euler(0f, chestYawOffset, 0f), root);
                _chestCount++;
            }

            SpawnOutdoorStreetChests(root, rng);

            if (Application.isPlaying)
            {
                PlayerChestInteraction chestInteraction = FindAnyObjectByType<PlayerChestInteraction>();
                if (chestInteraction != null)
                    chestInteraction.RefreshChests();
            }
        }

        private void SpawnOutdoorStreetChests(Transform root, System.Random rng)
        {
            if (outdoorStreetChests <= 0 || _roadSpawnLanes.Count == 0) return;

            List<(Vector3 pos, bool horizontal)> candidates = new List<(Vector3, bool)>(_roadSpawnLanes);
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }

            int placed = 0;
            for (int i = 0; i < candidates.Count && placed < outdoorStreetChests; i++)
            {
                var lane = candidates[i];
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                Vector3 offset = lane.horizontal
                    ? new Vector3(Mathf.Lerp(-3f, 3f, (float)rng.NextDouble()), 0f, side * 5.2f)
                    : new Vector3(side * 5.2f, 0f, Mathf.Lerp(-3f, 3f, (float)rng.NextDouble()));

                Vector3 pos = new Vector3(lane.pos.x + offset.x, 0.14f, lane.pos.z + offset.z);
                if (Vector3.Distance(pos, PlayerSpawnPosition) < 8f) continue;

                Vector3 worldPos = _cityRoot.TransformPoint(pos);
                if (Physics.CheckSphere(worldPos + Vector3.up * 0.7f, 0.85f, ~0, QueryTriggerInteraction.Ignore))
                    continue;

                GameObject chestPrefab = PickChestPrefab(_chestCount, rng);
                if (chestPrefab == null) continue;

                float yaw = lane.horizontal ? (side > 0f ? 180f : 0f) : (side > 0f ? 270f : 90f);
                Instantiate(chestPrefab, worldPos, Quaternion.Euler(0f, yaw + chestYawOffset, 0f), root);
                _chestCount++;
                placed++;
            }
        }

        private static void ShuffleList<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private GameObject PickChestPrefab(int index, System.Random rng)
        {
            if (index == 0 && militaryChestPrefab != null)
                return militaryChestPrefab;

            if (index == 1 && medicalChestPrefab != null)
                return medicalChestPrefab;

            double roll = rng.NextDouble() * 100.0;

            if (roll < militaryChestChance && militaryChestPrefab != null)
                return militaryChestPrefab;

            if (roll < militaryChestChance + medicalChestChance && medicalChestPrefab != null)
                return medicalChestPrefab;

            if (lootChestPrefab != null)
                return lootChestPrefab;

            return militaryChestPrefab != null ? militaryChestPrefab : medicalChestPrefab;
        }

        private void SpawnZombies(int s)
        {
            _zombieSpawnedCount = 0;
            _trackedZombies.Clear();
            _nextZombieWaveTime = Time.time + zombieSpawnInterval;
            if (zombiePrefabs == null || zombiePrefabs.Length == 0 || (zombieCount <= 0 && initialNearbyZombieCount <= 0)) return;

            System.Random rng = new System.Random(s);
            Transform root = new GameObject("Zombies").transform;
            root.SetParent(_cityRoot, false);
            _zombiesRoot = root;

            Vector3 playerRefPos = PlayerSpawnPosition;
            int nearbySpawned = 0;
            int nearbyAttempts = 0;
            int maxNearbyAttempts = Mathf.Max(1, initialNearbyZombieCount) * 25;
            float nearMin = Mathf.Max(12f, minZombieDistanceFromPlayer);
            float nearMax = nearMin + 34f;

            while (nearbySpawned < initialNearbyZombieCount && nearbyAttempts < maxNearbyAttempts)
            {
                nearbyAttempts++;
                float angle = (float)(rng.NextDouble() * System.Math.PI * 2.0);
                float dist = Mathf.Lerp(nearMin, nearMax, (float)rng.NextDouble());
                Vector3 candidate = new Vector3(
                    playerRefPos.x + Mathf.Cos(angle) * dist,
                    playerRefPos.y + 0.5f,
                    playerRefPos.z + Mathf.Sin(angle) * dist);

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - playerRefPos.y) > 4.5f) continue;
                if (!Physics.Raycast(hit.position + Vector3.up * 0.5f, Vector3.down, 1.5f)) continue;
                if (Vector3.Distance(hit.position, playerRefPos) < nearMin) continue;

                GameObject prefab = PickRandom(zombiePrefabs, rng);
                if (prefab == null) break;
                SpawnAndTrackZombie(prefab, hit.position, (float)rng.NextDouble() * 360f, root);
                nearbySpawned++;
            }

            int attempts = 0;
            int maxAttempts = Mathf.Max(1, zombieCount) * 20;

            while (_zombieSpawnedCount < zombieCount + nearbySpawned && attempts < maxAttempts)
            {
                attempts++;
                Vector3 candidate;

                if (_interiorSpawnHints.Count > 0 && rng.NextDouble() < 0.40)
                {
                    Vector3 hint = _interiorSpawnHints[rng.Next(_interiorSpawnHints.Count)];
                    candidate = hint + new Vector3(Mathf.Lerp(-3.5f, 3.5f, (float)rng.NextDouble()), 0.4f, Mathf.Lerp(-3.5f, 3.5f, (float)rng.NextDouble()));
                }
                else if (_roadSpawnLanes.Count > 0)
                {
                    Vector3 st = _roadSpawnLanes[rng.Next(_roadSpawnLanes.Count)].pos;
                    candidate = st + new Vector3(Mathf.Lerp(-5f, 5f, (float)rng.NextDouble()), 0.5f, Mathf.Lerp(-5f, 5f, (float)rng.NextDouble()));
                }
                else break;

                if (Vector3.Distance(candidate, playerRefPos) < minZombieDistanceFromPlayer) continue;

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
                {
                    if (Mathf.Abs(hit.position.y - candidate.y) > 1.2f) continue;
                    if (!Physics.Raycast(hit.position + Vector3.up * 0.5f, Vector3.down, 1.5f)) continue;
                    if (Vector3.Distance(hit.position, playerRefPos) < minZombieDistanceFromPlayer) continue;
                    GameObject prefab = PickRandom(zombiePrefabs, rng);
                    if (prefab == null) break;
                    SpawnAndTrackZombie(prefab, hit.position, (float)rng.NextDouble() * 360f, root);
                }
            }
        }

        private void SpawnAndTrackZombie(GameObject prefab, Vector3 pos, float yaw, Transform parent)
        {
            GameObject zObj = Instantiate(prefab, pos, Quaternion.Euler(0f, yaw, 0f), parent);
            NavMeshAgent agent = zObj.GetComponent<NavMeshAgent>();
            if (agent != null) agent.Warp(pos);
            ZombieHealth zh = zObj.GetComponent<ZombieHealth>();
            _trackedZombies.Add(new TrackedZombie
            {
                health = zh,
                homePos = pos,
                pendingRespawn = false,
                respawnTime = 0f
            });
            _zombieSpawnedCount++;
        }

        private void UpdateDynamicZombieSpawner()
        {
            if (!Application.isPlaying || !enableDynamicZombieSpawning || Time.timeScale <= 0f) return;
            if (zombiePrefabs == null || zombiePrefabs.Length == 0 || _cityRoot == null) return;

            if (playerTransform == null)
            {
                GameObject tagged = GameObject.FindGameObjectWithTag("Player");
                if (tagged != null) playerTransform = tagged.transform;
            }
            if (playerTransform == null) return;

            if (_cachedPlayerHealth == null)
                _cachedPlayerHealth = playerTransform.GetComponent<PlayerHealth>();
            if (_cachedPlayerHealth != null && _cachedPlayerHealth.IsDead) return;

            if (_zombiesRoot == null)
            {
                GameObject r = new GameObject("Zombies");
                r.transform.SetParent(_cityRoot, false);
                _zombiesRoot = r.transform;
            }

            Vector3 playerPos = playerTransform.position;
            float now = Time.time;
            int aliveCount = 0;

            for (int i = 0; i < _trackedZombies.Count; i++)
            {
                TrackedZombie entry = _trackedZombies[i];
                bool dead = entry.health == null || entry.health.IsDead;

                if (!dead)
                {
                    aliveCount++;
                    continue;
                }

                if (!entry.pendingRespawn)
                {
                    entry.pendingRespawn = true;
                    entry.respawnTime = now + Mathf.Max(5f, zombieRespawnDelay);
                    continue;
                }

                if (now >= entry.respawnTime && aliveCount < maxAliveZombies)
                {
                    if (TryFindSameZoneRespawnPoint(entry.homePos, playerPos, out Vector3 respawnPos))
                    {
                        GameObject prefab = zombiePrefabs[Random.Range(0, zombiePrefabs.Length)];
                        if (prefab != null)
                        {
                            GameObject zObj = Instantiate(prefab, respawnPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), _zombiesRoot);
                            NavMeshAgent agent = zObj.GetComponent<NavMeshAgent>();
                            if (agent != null) agent.Warp(respawnPos);
                            entry.health = zObj.GetComponent<ZombieHealth>();
                            entry.pendingRespawn = false;
                            aliveCount++;
                            _zombieSpawnedCount++;
                        }
                    }
                    else
                    {
                        entry.respawnTime = now + 4f;
                    }
                }
            }

            if (now < _nextZombieWaveTime) return;
            _nextZombieWaveTime = now + Mathf.Max(2f, zombieSpawnInterval);

            int slotsLeft = maxAliveZombies - aliveCount;
            if (slotsLeft <= 0) return;

            int toSpawn = Mathf.Min(zombiesPerWave, slotsLeft);
            Vector3 fwd = playerTransform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();

            float minDist = Mathf.Max(10f, minDynamicSpawnDistance);
            float maxDist = Mathf.Max(minDist + 4f, maxDynamicSpawnDistance);

            for (int i = 0; i < toSpawn; i++)
            {
                if (!TryFindDynamicSpawnPoint(playerPos, fwd, minDist, maxDist, true, out Vector3 spawnPos))
                {
                    if (!TryFindDynamicSpawnPoint(playerPos, fwd, minDist, maxDist, false, out spawnPos))
                        continue;
                }

                GameObject prefab = zombiePrefabs[Random.Range(0, zombiePrefabs.Length)];
                if (prefab == null) continue;
                SpawnAndTrackZombie(prefab, spawnPos, Random.Range(0f, 360f), _zombiesRoot);
            }
        }

        private static bool TryFindSameZoneRespawnPoint(Vector3 homePos, Vector3 playerPos, out Vector3 spawnPos)
        {
            const float minPlayerClearance = 13f;

            for (int attempt = 0; attempt < 12; attempt++)
            {
                float radius = attempt < 6 ? Random.Range(0f, 6f) : Random.Range(6f, 16f);
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                Vector3 candidate = new Vector3(
                    homePos.x + Mathf.Cos(angle) * radius,
                    homePos.y + 0.5f,
                    homePos.z + Mathf.Sin(angle) * radius);

                if (Vector3.Distance(candidate, playerPos) < minPlayerClearance)
                    continue;

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                    continue;

                if (Mathf.Abs(hit.position.y - homePos.y) > 3.5f)
                    continue;

                if (!Physics.Raycast(hit.position + Vector3.up * 0.5f, Vector3.down, 1.5f))
                    continue;

                if (Vector3.Distance(hit.position, playerPos) < minPlayerClearance)
                    continue;

                spawnPos = hit.position;
                return true;
            }

            spawnPos = Vector3.zero;
            return false;
        }

        private static bool TryFindDynamicSpawnPoint(Vector3 playerPos, Vector3 playerFwd, float minDist, float maxDist, bool avoidFrontCone, out Vector3 spawnPos)
        {
            for (int attempt = 0; attempt < 18; attempt++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                if (avoidFrontCone && playerFwd.sqrMagnitude > 0.001f && Vector3.Dot(playerFwd, dir) > 0.45f)
                    continue;

                float dist = Random.Range(minDist, maxDist);
                Vector3 candidate = new Vector3(playerPos.x + dir.x * dist, playerPos.y + 0.5f, playerPos.z + dir.z * dist);

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                    continue;

                if (Mathf.Abs(hit.position.y - playerPos.y) > 4.5f)
                    continue;

                if (!Physics.Raycast(hit.position + Vector3.up * 0.5f, Vector3.down, 1.5f))
                    continue;

                if (Vector3.Distance(hit.position, playerPos) < minDist)
                    continue;

                spawnPos = hit.position;
                return true;
            }

            spawnPos = Vector3.zero;
            return false;
        }

        private void SpawnExtractionPoints(int s)
        {
            _extractionCount = 0;
            if (extractionPointPrefab == null || maxExtractionPoints <= 0 || _roadSpawnLanes.Count == 0)
                return;

            int targetCount = Mathf.Clamp(maxExtractionPoints, 1, 3);

            System.Random rng = new System.Random(s);
            List<(Vector3 pos, bool horizontal)> shuffled = new List<(Vector3, bool)>(_roadSpawnLanes);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            Transform root = new GameObject("ExtractionPoints").transform;
            root.SetParent(_cityRoot, false);

            List<Vector3> placedPositions = new List<Vector3>();

            TryPlaceExtractions(shuffled, root, placedPositions, targetCount, minExtractionDistanceFromPlayer, minDistanceBetweenExtractions, rng);

            if (placedPositions.Count < targetCount)
            {
                TryPlaceExtractions(shuffled, root, placedPositions, targetCount, minExtractionDistanceFromPlayer * 0.5f, minDistanceBetweenExtractions * 0.5f, rng);
            }
        }

        private void TryPlaceExtractions(
            List<(Vector3 pos, bool horizontal)> candidates,
            Transform root,
            List<Vector3> placedPositions,
            int targetCount,
            float minPlayerDist,
            float minBetweenDist,
            System.Random rng)
        {
            for (int i = 0; i < candidates.Count && placedPositions.Count < targetCount; i++)
            {
                Vector3 candidatePos = candidates[i].pos;
                candidatePos.y = 0.02f;

                if (Vector3.Distance(candidatePos, PlayerSpawnPosition) < minPlayerDist)
                    continue;

                bool tooCloseToOther = false;
                for (int k = 0; k < placedPositions.Count; k++)
                {
                    if (Vector3.Distance(candidatePos, placedPositions[k]) < minBetweenDist)
                    {
                        tooCloseToOther = true;
                        break;
                    }
                }
                if (tooCloseToOther) continue;

                Vector3 worldCheckPos = root.TransformPoint(candidatePos) + Vector3.up * 1.8f;
                if (Physics.CheckSphere(worldCheckPos, 1.5f, ~0, QueryTriggerInteraction.Ignore))
                    continue;

                float yaw = (float)rng.NextDouble() * 360f;
                int index = placedPositions.Count + 1;

                GameObject container = new GameObject($"ExtractionPoint_{index}");
                container.transform.SetParent(root, false);
                container.transform.localPosition = candidatePos;

                GameObject spawned = SpawnAutoScaledModel(
                    extractionPointPrefab,
                    container.transform,
                    Vector3.zero,
                    yaw,
                    targetFootprint: extractionSize,
                    minHeight: 0f,
                    maxHeight: 1f,
                    addMeshColliders: false);

                FixManholeMaterials(spawned);

                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "ExtractionRing";
                ring.transform.SetParent(container.transform, false);
                ring.transform.localPosition = new Vector3(0f, -0.005f, 0f);
                ring.transform.localScale = new Vector3(extractionSize * 1.18f, 0.004f, extractionSize * 1.18f);
                ring.GetComponent<MeshRenderer>().sharedMaterial = _matExtractionGlow;
                SafeDestroy(ring.GetComponent<Collider>());

                GameObject lightObj = new GameObject("ExtractionLight");
                lightObj.transform.SetParent(container.transform, false);
                lightObj.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                Light pointLight = lightObj.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = new Color(0.2f, 1f, 0.45f);
                pointLight.range = 6f;
                pointLight.intensity = 2f;

                SphereCollider trigger = container.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.center = new Vector3(0f, 1f, 0f);
                trigger.radius = extractionSize * 0.85f;

                ExtractionPoint extraction = container.AddComponent<ExtractionPoint>();
                extraction.Initialize($"Extraction #{index}", pointLight);

                placedPositions.Add(candidatePos);
                _extractionCount++;
            }
        }

        private void FixManholeMaterials(GameObject manholeRoot)
        {
            if (manholeRoot == null) return;
            MeshRenderer[] renderers = manholeRoot.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterial = (i % 2 == 0) ? _matManholeSteel : _matManholeIron;
            }
        }

        private void ApplyGrappleLayer(GameObject obj)
        {
            if (obj != null && _grappleLayer >= 0)
                LowPolyModels.ApplyLayerRecursive(obj, _grappleLayer);
        }

        private void EnsureBaseMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_matAsphalt == null) _matAsphalt = MakeMat(shader, new Color(0.16f, 0.18f, 0.22f), 0.08f);
            if (_matSidewalk == null) _matSidewalk = MakeMat(shader, new Color(0.84f, 0.85f, 0.86f), 0.06f);
            if (_matRoadLine == null) _matRoadLine = MakeMat(shader, new Color(0.95f, 0.95f, 0.94f), 0.05f);
            if (_matParkGrass == null) _matParkGrass = MakeMat(shader, new Color(0.66f, 0.62f, 0.24f), 0.05f);
            if (_matParkPath == null) _matParkPath = MakeMat(shader, new Color(0.88f, 0.84f, 0.72f), 0.06f);
            if (_matFountainWater == null) _matFountainWater = MakeMat(shader, new Color(0.18f, 0.72f, 0.92f), 0.75f);
            if (_matPergolaWood == null) _matPergolaWood = MakeMat(shader, new Color(0.64f, 0.36f, 0.18f), 0.08f);
            if (_matPoleDark == null) _matPoleDark = MakeMat(shader, new Color(0.32f, 0.35f, 0.38f), 0.20f);
            if (_matLampGlow == null)
            {
                _matLampGlow = MakeMat(shader, new Color(1.0f, 0.92f, 0.65f), 0.25f);
                _matLampGlow.EnableKeyword("_EMISSION");
                if (_matLampGlow.HasProperty("_EmissionColor"))
                {
                    _matLampGlow.SetColor("_EmissionColor", new Color(1.0f, 0.85f, 0.45f) * 3.5f);
                }
            }
            if (_matAutumnOrange == null) _matAutumnOrange = MakeMat(shader, new Color(0.86f, 0.44f, 0.14f), 0.06f);
            if (_matAutumnRed == null) _matAutumnRed = MakeMat(shader, new Color(0.76f, 0.24f, 0.14f), 0.06f);
            if (_matAutumnGold == null) _matAutumnGold = MakeMat(shader, new Color(0.92f, 0.66f, 0.18f), 0.06f);
            if (_matLeafGreen == null) _matLeafGreen = MakeMat(shader, new Color(0.24f, 0.56f, 0.26f), 0.06f);
            if (_matTrunk == null) _matTrunk = MakeMat(shader, new Color(0.34f, 0.20f, 0.12f), 0.06f);
            if (_matBarrier == null) _matBarrier = MakeMat(shader, new Color(0.38f, 0.40f, 0.44f), 0.10f);
            if (_matManholeIron == null)
            {
                _matManholeIron = MakeMat(shader, new Color(0.24f, 0.26f, 0.28f), 0.30f);
                if (_matManholeIron.HasProperty("_Metallic")) _matManholeIron.SetFloat("_Metallic", 0.55f);
            }
            if (_matManholeSteel == null)
            {
                _matManholeSteel = MakeMat(shader, new Color(0.42f, 0.45f, 0.48f), 0.50f);
                if (_matManholeSteel.HasProperty("_Metallic")) _matManholeSteel.SetFloat("_Metallic", 0.70f);
            }
            if (_matExtractionGlow == null)
            {
                Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? shader;
                _matExtractionGlow = MakeMat(unlitShader, new Color(0.18f, 0.95f, 0.42f), 0f);
            }
        }

        private static Material MakeMat(Shader shader, Color color, float smoothness)
        {
            Material m = new Material(shader) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = name;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = localPos;
            c.transform.localScale = scale;
            c.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return c;
        }

        private static void CreateVisualStrip(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = name;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = localPos;
            c.transform.localScale = scale;
            c.GetComponent<MeshRenderer>().sharedMaterial = mat;
            SafeDestroy(c.GetComponent<Collider>());
        }

        private void ClearPreviousCity()
        {
            Transform existing;
            while ((existing = transform.Find("GeneratedCity")) != null)
            {
                existing.SetParent(null, false);
                existing.gameObject.SetActive(false);
                SafeDestroy(existing.gameObject);
            }
            _cityRoot = new GameObject("GeneratedCity").transform;
            _cityRoot.SetParent(transform, false);
        }

        private static GameObject PickRandom(GameObject[] pool, System.Random rng)
        {
            if (pool == null || pool.Length == 0) return null;
            GameObject picked = pool[rng.Next(pool.Length)];
            if (picked != null) return picked;
            for (int i = 0; i < pool.Length; i++)
                if (pool[i] != null) return pool[i];
            return null;
        }

        private void OnGUI()
        {
            if (!showHUD) return;
            GUILayout.BeginArea(new Rect(14, 14, 320, 215), GUI.skin.box);
            GUILayout.Label($"<b>Organic City ({gridWidth}x{gridDepth})</b>  (F1: Gizle)");
            GUILayout.Label($"<b>Seed:</b> {seed}");
            GUILayout.Label($"Buildings: {_enterableCount} | Parks: {_parkCount} | Chests: {_chestCount} | Zombies: {_zombieSpawnedCount}");
            GUILayout.Space(5);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Seed:", GUILayout.Width(40));
            _seedInputBuffer = GUILayout.TextField(_seedInputBuffer, 14);
            if (GUILayout.Button("Load", GUILayout.Width(58)))
            {
                if (int.TryParse(_seedInputBuffer, out int parsed))
                {
                    useFixedSeed = true;
                    GenerateCity(parsed);
                }
            }
            if (GUILayout.Button("Copy", GUILayout.Width(48)))
            {
                GUIUtility.systemCopyBuffer = seed.ToString();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            if (GUILayout.Button("Generate Random City (F5)", GUILayout.Height(30)))
            {
                useFixedSeed = false;
                GenerateRandomCity();
            }

            GUILayout.EndArea();
        }

        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
