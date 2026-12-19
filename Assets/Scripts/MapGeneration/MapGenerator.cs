using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LowPolyMapGen
{
    public enum MapArchetype { Random, Mountainous, Plains, Forest, Mixed }
    public enum BiomeType : byte { Water, Beach, Plains, Forest, Mountain, Snow }
    public enum CellType : byte { Natural, Structure, Trail }

    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class MapGenerator : MonoBehaviour
    {
        [Header("Seed & Map Archetype")]
        [Tooltip("When enabled (and Use Fixed Seed is off), generates a fresh random map every time Play starts.")]
        public bool randomizeOnStart = true;
        [Tooltip("Enable this and enter a Seed you liked to always reproduce that exact map.")]
        public bool useFixedSeed = false;
        public int seed = 12345;
        public MapArchetype mapArchetype = MapArchetype.Random;

        [Header("Map Size & Verticality")]
        [Range(80, 200)] public int mapSize = 140;
        public float cellSize = 2.5f;
        public float baseHeight = 36f;
        [Range(0.1f, 0.4f)] public float waterLevel = 0.21f;

        [Header("Grapple-Friendly Settlements & Landmarks")]
        [Tooltip("Number of clustered villages/outposts with structures spaced within grapple range (13-22m).")]
        [Range(1, 6)] public int clusterCount = 3;
        [Range(2, 6)] public int structuresPerCluster = 4;
        public float clusterRadiusCells = 7.5f;
        public float minInClusterSpacingCells = 5.2f;
        public float minBetweenClustersCells = 24f;
        public int extraScatteredHouses = 3;
        public int watchtowerCount = 3;
        public int stoneArchCount = 4;
        public int rockPillarCount = 5;
        public bool generateDirtTrails = true;
        [Tooltip("Places tall grapple posts along trails between clusters so you can chain-swing across the map.")]
        public bool placeTrailGrapplePoles = true;
        [Range(6f, 14f)] public float grapplePoleIntervalCells = 8.5f;

        [Header("Grapple Layer Settings")]
        public string grappleableLayerName = "Grappleable";
        public bool makeTerrainGrappleable = true;
        public bool makeStructuresGrappleable = true;
        public bool makeTreesAndRocksGrappleable = true;

        [Header("NavMesh & Gameplay Spawning")]
        [Tooltip("Automatically bakes NavMeshSurface on the generated map so ZombieAI agents can navigate.")]
        public bool buildNavMeshOnGenerate = true;
        [Tooltip("Teleports the Player (tag 'Player') to a safe dry clearing near the first settlement on generate.")]
        public bool teleportPlayerOnGenerate = true;
        public Transform playerTransform;

        [Header("Loot Chest & Zombie Prefabs (Optional)")]
        [Tooltip("Optional LootChest prefab spawned on Watchtower decks, Outpost roofs, Rock Pillars, and Camps.")]
        public GameObject lootChestPrefab;
        [Range(0, 20)] public int maxLootChests = 10;
        [Tooltip("Optional Zombie prefabs spawned on valid NavMesh spots around settlements & trails in Play Mode.")]
        public GameObject[] zombiePrefabs;
        [Range(0, 50)] public int zombieCount = 15;
        public float minZombieDistanceFromPlayer = 26f;

        [Header("Structure Prefabs (Leave empty for auto Low Poly)")]
        public GameObject[] cabinPrefabs;
        public GameObject[] housePrefabs;
        public GameObject[] barnPrefabs;
        public GameObject[] campPrefabs;
        public GameObject[] watchtowerPrefabs;
        public GameObject[] outpostPrefabs;
        public GameObject[] stoneArchPrefabs;
        public GameObject[] rockPillarPrefabs;
        public GameObject[] grapplePolePrefabs;

        [Header("Nature Prefabs (Leave empty for auto Low Poly)")]
        public GameObject[] pineTreePrefabs;
        public GameObject[] oakTreePrefabs;
        public GameObject[] rockPrefabs;
        public GameObject[] bushPrefabs;

        [Header("Debug & Seed Controls")]
        [Tooltip("Toggle Seed & Archetype HUD with F1, or regenerate random map with F5 (does not conflict with R).")]
        public bool enableDebugHotkeys = true;
        public bool showHUD = false;

        public int LastGeneratedSeed => seed;
        public Vector3 PlayerSpawnPosition { get; private set; }
        public float WaterWorldY => waterLevel * _heightMultiplier;

        private MapArchetype _activeArchetype;
        private string _activeArchetypeLabel = "";
        private float _heightMultiplier;
        private float _noiseScale;
        private float _ridgeWeight;
        private float _forestThreshold;
        private float _treeDensityMultiplier;
        private float _rockDensityMultiplier;

        private float[,] _heightMap;
        private float[,] _moistureMap;
        private BiomeType[,] _biomeMap;
        private CellType[,] _cellTypes;

        private readonly List<(Vector2Int grid, Vector3 world, StructureType type, float yaw)> _structures =
            new List<(Vector2Int, Vector3, StructureType, float)>();
        private readonly List<Vector2Int> _clusterCenters = new List<Vector2Int>();
        private readonly List<(Vector2Int cell, Vector2 dir)> _trailSamples = new List<(Vector2Int, Vector2)>();
        private readonly List<Transform> _lootAnchors = new List<Transform>();

        private int _natureCount;
        private int _chestCount;
        private int _zombieSpawnedCount;
        private int _grappleLayer = -1;
        private string _seedInputBuffer = "";

        private Transform _objectsRoot;
        private Transform _waterPlane;
        private Transform _spawnPointMarker;
        private NavMeshSurface _navMeshSurface;
        private Mesh _runtimeMesh;
        private Texture2D _runtimePalette;

        private void Start()
        {
            if (useFixedSeed || !randomizeOnStart)
                GenerateMap(seed);
            else
                GenerateRandomMap();
        }

        private void Update()
        {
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
                GenerateRandomMap();
            }
        }

        [ContextMenu("Generate Random Map")]
        public void GenerateRandomMap()
        {
            GenerateMap(System.Guid.NewGuid().GetHashCode());
        }

        [ContextMenu("Regenerate Current Seed")]
        public void RegenerateCurrentSeed()
        {
            GenerateMap(seed);
        }

        public void GenerateMap(int newSeed)
        {
            seed = newSeed;
            _seedInputBuffer = seed.ToString();
            _grappleLayer = LayerMask.NameToLayer(grappleableLayerName);

            ClearPreviousObjects();

            // 1. Resolve natural map archetype
            ResolveArchetype(new System.Random(seed + 11));

            // 2. Generate height, moisture, and biome maps
            GenerateNoiseAndBiomes(seed);

            // 3. Place grapple-friendly clusters, watchtowers, arches, rock pillars
            PlaceStructuresAndLandmarks(seed + 22);

            // 4. Connect settlements with dirt trails & trail grapple poles
            if (generateDirtTrails) GenerateTrails(seed + 29);

            // 5. Build flat-shaded Low Poly terrain mesh, water plane, and underwater NavMesh blocker
            BuildTerrainMesh();
            SetupWaterPlane();
            SetupUnderwaterNavMeshBlocker();

            // 6. Spawn structure and nature objects with colliders + Grappleable layer
            SpawnStructureObjects(seed + 33);
            SpawnNatureObjects(seed + 44);

            // 7. Compute safe Player Spawn point
            ComputePlayerSpawnPoint(seed + 55);

            // 8. Sync physics & bake NavMesh for ZombieAI
            Physics.SyncTransforms();
            if (buildNavMeshOnGenerate)
                RebuildNavMesh();

            // 9. Spawn LootChests on high/interesting anchors & Zombies on NavMesh
            SpawnLootChests(seed + 66);
            if (Application.isPlaying)
            {
                if (teleportPlayerOnGenerate) TeleportPlayerToSpawn();
                SpawnZombies(seed + 77);
            }

            Debug.Log($"[LowPolyMapGen] Generated '{_activeArchetypeLabel}' | Seed: {seed} | Structures: {_structures.Count} | Nature: {_natureCount} | Chests: {_chestCount} | Zombies: {_zombieSpawnedCount}");
        }

        private void ResolveArchetype(System.Random rng)
        {
            _activeArchetype = mapArchetype == MapArchetype.Random
                ? (MapArchetype)rng.Next(1, 5)
                : mapArchetype;

            float heightJitter = Mathf.Lerp(0.92f, 1.12f, (float)rng.NextDouble());

            switch (_activeArchetype)
            {
                case MapArchetype.Mountainous:
                    _activeArchetypeLabel = "Mountainous";
                    _heightMultiplier = baseHeight * 1.48f * heightJitter;
                    _noiseScale = 38f;
                    _ridgeWeight = 0.62f;
                    _forestThreshold = 0.54f;
                    _treeDensityMultiplier = 0.65f;
                    _rockDensityMultiplier = 1.65f;
                    break;

                case MapArchetype.Plains:
                    _activeArchetypeLabel = "Open Plains";
                    _heightMultiplier = baseHeight * 0.62f * heightJitter;
                    _noiseScale = 58f;
                    _ridgeWeight = 0.14f;
                    _forestThreshold = 0.64f;
                    _treeDensityMultiplier = 0.45f;
                    _rockDensityMultiplier = 0.75f;
                    break;

                case MapArchetype.Forest:
                    _activeArchetypeLabel = "Dense Forest";
                    _heightMultiplier = baseHeight * 0.96f * heightJitter;
                    _noiseScale = 46f;
                    _ridgeWeight = 0.25f;
                    _forestThreshold = 0.28f;
                    _treeDensityMultiplier = 1.35f;
                    _rockDensityMultiplier = 0.90f;
                    break;

                default:
                    _activeArchetypeLabel = "Mixed Wilderness";
                    _heightMultiplier = baseHeight * 1.12f * heightJitter;
                    _noiseScale = 44f;
                    _ridgeWeight = 0.36f;
                    _forestThreshold = 0.46f;
                    _treeDensityMultiplier = 0.95f;
                    _rockDensityMultiplier = 1.05f;
                    break;
            }
        }

        private void GenerateNoiseAndBiomes(int s)
        {
            int n = mapSize + 1;
            _heightMap = new float[n, n];
            _moistureMap = new float[n, n];
            _biomeMap = new BiomeType[mapSize, mapSize];
            _cellTypes = new CellType[mapSize, mapSize];

            System.Random rng = new System.Random(s);
            Vector2[] offsets = new Vector2[4];
            for (int i = 0; i < 4; i++)
                offsets[i] = new Vector2(rng.Next(-50000, 50000), rng.Next(-50000, 50000));

            float moistOx = rng.Next(-50000, 50000);
            float moistOz = rng.Next(-50000, 50000);

            float minH = float.MaxValue, maxH = float.MinValue;
            float minM = float.MaxValue, maxM = float.MinValue;

            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    float amp = 1f, freq = 1f, fbm = 0f, ridge = 0f;
                    for (int o = 0; o < 4; o++)
                    {
                        float sx = (x - n * 0.5f) / _noiseScale * freq + offsets[o].x;
                        float sz = (z - n * 0.5f) / _noiseScale * freq + offsets[o].y;
                        float p = Mathf.PerlinNoise(sx, sz) * 2f - 1f;
                        fbm += p * amp;
                        float r = 1f - Mathf.Abs(p);
                        ridge += (r * r * 2f - 1f) * amp;
                        amp *= 0.46f;
                        freq *= 2.1f;
                    }

                    float val = Mathf.Lerp(fbm, ridge, _ridgeWeight);
                    _heightMap[x, z] = val;
                    if (val < minH) minH = val;
                    if (val > maxH) maxH = val;

                    float moist = Mathf.PerlinNoise(x / 56f + moistOx, z / 56f + moistOz);
                    _moistureMap[x, z] = moist;
                    if (moist < minM) minM = moist;
                    if (moist > maxM) maxM = moist;
                }
            }

            // Normalize to 0..1 and apply island falloff mask
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    float h = Mathf.InverseLerp(minH, maxH, _heightMap[x, z]);
                    float nx = (x / (float)(n - 1)) * 2f - 1f;
                    float nz = (z / (float)(n - 1)) * 2f - 1f;
                    float edge = Mathf.Clamp01(Mathf.Lerp(Mathf.Max(Mathf.Abs(nx), Mathf.Abs(nz)), Mathf.Sqrt(nx * nx + nz * nz), 0.65f));
                    float pow = Mathf.Pow(edge, 3.1f);
                    float falloff = pow / (pow + Mathf.Pow(2.25f - 2.25f * edge, 3.1f));
                    _heightMap[x, z] = Mathf.Clamp01(h - falloff);
                    _moistureMap[x, z] = Mathf.InverseLerp(minM, maxM, _moistureMap[x, z]);
                }
            }

            // Classify biomes per cell
            for (int z = 0; z < mapSize; z++)
            {
                for (int x = 0; x < mapSize; x++)
                {
                    float h = (_heightMap[x, z] + _heightMap[x + 1, z] + _heightMap[x, z + 1] + _heightMap[x + 1, z + 1]) * 0.25f;
                    float m = (_moistureMap[x, z] + _moistureMap[x + 1, z] + _moistureMap[x, z + 1] + _moistureMap[x + 1, z + 1]) * 0.25f;

                    if (h <= waterLevel) _biomeMap[x, z] = BiomeType.Water;
                    else if (h <= waterLevel + 0.055f) _biomeMap[x, z] = BiomeType.Beach;
                    else if (h >= 0.84f && _activeArchetype != MapArchetype.Plains) _biomeMap[x, z] = BiomeType.Snow;
                    else if (h >= 0.62f && _activeArchetype != MapArchetype.Plains) _biomeMap[x, z] = BiomeType.Mountain;
                    else if (m >= _forestThreshold) _biomeMap[x, z] = BiomeType.Forest;
                    else _biomeMap[x, z] = BiomeType.Plains;
                }
            }
        }

        private void PlaceStructuresAndLandmarks(int s)
        {
            _structures.Clear();
            _clusterCenters.Clear();
            System.Random rng = new System.Random(s);

            // 1. Place grapple-friendly settlement clusters (structures spaced 13-21m apart for chain grappling)
            for (int c = 0; c < clusterCount; c++)
            {
                Vector2Int center = Vector2Int.zero;
                bool foundCenter = false;

                for (int attempt = 0; attempt < 250; attempt++)
                {
                    int gx = rng.Next(18, mapSize - 18);
                    int gz = rng.Next(18, mapSize - 18);
                    float h = _heightMap[gx, gz];
                    BiomeType b = _biomeMap[gx, gz];

                    if (b == BiomeType.Water || b == BiomeType.Snow || h < waterLevel + 0.07f || h > 0.72f) continue;
                    if (EstimateSlope(gx, gz) > 22f) continue;
                    if (!HasClusterSpacing(gx, gz, minBetweenClustersCells)) continue;

                    center = new Vector2Int(gx, gz);
                    foundCenter = true;
                    break;
                }

                if (!foundCenter) continue;
                _clusterCenters.Add(center);

                // Cluster centerpiece: Outpost or Watchtower
                StructureType centerpiece = (c % 2 == 0) ? StructureType.Outpost : StructureType.Watchtower;
                AddStructure(center.x, center.y, centerpiece, 3.2f, (float)rng.NextDouble() * 360f);

                // Surrounding buildings within grapple chain distance (minInClusterSpacingCells..clusterRadiusCells)
                int placedInCluster = 1;
                for (int attempt = 0; attempt < 160 && placedInCluster < structuresPerCluster; attempt++)
                {
                    float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float dist = Mathf.Lerp(minInClusterSpacingCells, clusterRadiusCells, (float)rng.NextDouble());
                    int gx = Mathf.RoundToInt(center.x + Mathf.Cos(angle) * dist);
                    int gz = Mathf.RoundToInt(center.y + Mathf.Sin(angle) * dist);

                    if (gx < 10 || gx >= mapSize - 10 || gz < 10 || gz >= mapSize - 10) continue;
                    float h = _heightMap[gx, gz];
                    BiomeType b = _biomeMap[gx, gz];
                    if (b == BiomeType.Water || b == BiomeType.Snow || h < waterLevel + 0.05f || h > 0.78f) continue;
                    if (EstimateSlope(gx, gz) > 26f) continue;
                    if (!HasStructureSpacing(gx, gz, minInClusterSpacingCells)) continue;

                    StructureType subType = PickClusterStructure(b, placedInCluster, rng);
                    // Face generally toward cluster center for cohesive village feel
                    float yaw = Mathf.Atan2(center.x - gx, center.y - gz) * Mathf.Rad2Deg + Mathf.Lerp(-35f, 35f, (float)rng.NextDouble());
                    AddStructure(gx, gz, subType, 2.7f, yaw);
                    placedInCluster++;
                }
            }

            // 2. Place elevated Watchtowers overlooking hills & valleys
            int towers = 0;
            for (int attempt = 0; attempt < 300 && towers < watchtowerCount; attempt++)
            {
                int gx = rng.Next(14, mapSize - 14);
                int gz = rng.Next(14, mapSize - 14);
                float h = _heightMap[gx, gz];
                if (h < waterLevel + 0.16f || h > 0.80f) continue;
                if (EstimateSlope(gx, gz) > 26f) continue;
                if (!HasStructureSpacing(gx, gz, 12f)) continue;

                AddStructure(gx, gz, StructureType.Watchtower, 2.6f, (float)rng.NextDouble() * 360f);
                towers++;
            }

            // 3. Place extra scattered cabins/camps
            int scattered = 0;
            for (int attempt = 0; attempt < 300 && scattered < extraScatteredHouses; attempt++)
            {
                int gx = rng.Next(12, mapSize - 12);
                int gz = rng.Next(12, mapSize - 12);
                float h = _heightMap[gx, gz];
                BiomeType b = _biomeMap[gx, gz];
                if (b == BiomeType.Water || b == BiomeType.Snow || h < waterLevel + 0.06f || h > 0.76f) continue;
                if (EstimateSlope(gx, gz) > 22f) continue;
                if (!HasStructureSpacing(gx, gz, 11f)) continue;

                StructureType type = PickStructureForBiome(b, rng);
                AddStructure(gx, gz, type, 2.8f, (float)rng.NextDouble() * 360f);
                scattered++;
            }

            // 4. Place natural Stone Arches for dramatic pendulum swings
            int arches = 0;
            for (int attempt = 0; attempt < 300 && arches < stoneArchCount; attempt++)
            {
                int gx = rng.Next(14, mapSize - 14);
                int gz = rng.Next(14, mapSize - 14);
                float h = _heightMap[gx, gz];
                if (h < waterLevel + 0.08f || h > 0.78f) continue;
                if (EstimateSlope(gx, gz) > 28f) continue;
                if (!HasStructureSpacing(gx, gz, 10f)) continue;

                AddStructure(gx, gz, StructureType.StoneArch, 2.2f, (float)rng.NextDouble() * 360f);
                arches++;
            }

            // 5. Place climbable Rock Pillars (high-ground grapple perches + loot spots)
            int pillars = 0;
            for (int attempt = 0; attempt < 300 && pillars < rockPillarCount; attempt++)
            {
                int gx = rng.Next(14, mapSize - 14);
                int gz = rng.Next(14, mapSize - 14);
                float h = _heightMap[gx, gz];
                if (h < waterLevel + 0.07f || h > 0.80f) continue;
                if (EstimateSlope(gx, gz) > 30f) continue;
                if (!HasStructureSpacing(gx, gz, 9f)) continue;

                AddStructure(gx, gz, StructureType.RockPillar, 2.0f, (float)rng.NextDouble() * 360f);
                pillars++;
            }
        }

        private void AddStructure(int gx, int gz, StructureType type, float flatRadius, float yaw)
        {
            float targetH = _heightMap[gx, gz];
            float blendRadius = flatRadius + 2.4f;
            int r = Mathf.CeilToInt(blendRadius);

            for (int z = -r; z <= r; z++)
            {
                for (int x = -r; x <= r; x++)
                {
                    float d = Mathf.Sqrt(x * x + z * z);
                    if (d > blendRadius) continue;
                    int px = gx + x, pz = gz + z;
                    if (px < 0 || px > mapSize || pz < 0 || pz > mapSize) continue;

                    if (d <= flatRadius) _heightMap[px, pz] = targetH;
                    else
                    {
                        float t = (d - flatRadius) / 2.4f;
                        _heightMap[px, pz] = Mathf.Lerp(targetH, _heightMap[px, pz], t * t * (3f - 2f * t));
                    }

                    if (d <= flatRadius + 0.7f && px < mapSize && pz < mapSize)
                        _cellTypes[px, pz] = CellType.Structure;
                }
            }

            _structures.Add((new Vector2Int(gx, gz), GridToWorld(gx, gz, targetH), type, yaw));
        }

        private StructureType PickClusterStructure(BiomeType biome, int indexInCluster, System.Random rng)
        {
            if (indexInCluster == 1) return StructureType.House;
            if (indexInCluster == 2) return rng.NextDouble() < 0.5 ? StructureType.Barn : StructureType.Outpost;
            return PickStructureForBiome(biome, rng);
        }

        private StructureType PickStructureForBiome(BiomeType biome, System.Random rng)
        {
            double r = rng.NextDouble();
            if (biome == BiomeType.Forest) return r < 0.55 ? StructureType.Cabin : (r < 0.80 ? StructureType.Camp : StructureType.House);
            if (biome == BiomeType.Plains) return r < 0.45 ? StructureType.House : (r < 0.75 ? StructureType.Barn : StructureType.Outpost);
            return r < 0.60 ? StructureType.Cabin : StructureType.Camp;
        }

        private void GenerateTrails(int s)
        {
            _trailSamples.Clear();
            if (_structures.Count < 2) return;

            // Connect primary hubs (clusters + watchtowers/houses) via Minimum Spanning Tree
            List<int> hubs = new List<int>();
            for (int i = 0; i < _structures.Count; i++)
            {
                StructureType t = _structures[i].type;
                if (t == StructureType.Outpost || t == StructureType.Watchtower || t == StructureType.House || t == StructureType.Cabin)
                    hubs.Add(i);
            }

            if (hubs.Count < 2) return;

            bool[] connected = new bool[hubs.Count];
            connected[0] = true;

            int connections = Mathf.Max(1, Mathf.RoundToInt((hubs.Count - 1) * 0.75f));

            for (int step = 0; step < connections; step++)
            {
                float bestDist = float.MaxValue;
                int a = -1, b = -1;

                for (int i = 0; i < hubs.Count; i++)
                {
                    if (!connected[i]) continue;
                    for (int j = 0; j < hubs.Count; j++)
                    {
                        if (connected[j]) continue;
                        float d = Vector2Int.Distance(_structures[hubs[i]].grid, _structures[hubs[j]].grid);
                        if (d < bestDist) { bestDist = d; a = i; b = j; }
                    }
                }

                if (a == -1 || b == -1) break;
                connected[b] = true;
                CarveTrail(_structures[hubs[a]].grid, _structures[hubs[b]].grid);
            }

            // Place GrapplePoles along trails at ~21m intervals so long trails become swing highways
            if (placeTrailGrapplePoles && _trailSamples.Count > 0)
            {
                foreach (var sample in _trailSamples)
                {
                    int gx = sample.cell.x;
                    int gz = sample.cell.y;
                    if (_heightMap[gx, gz] < waterLevel + 0.04f) continue;
                    if (EstimateSlope(gx, gz) > 28f) continue;
                    if (!HasStructureSpacing(gx, gz, grapplePoleIntervalCells * 0.85f)) continue;

                    // Offset pole slightly to side of trail so zombies & players have a clear center lane
                    Vector2 perp = new Vector2(-sample.dir.y, sample.dir.x).normalized;
                    int px = Mathf.Clamp(Mathf.RoundToInt(gx + perp.x * 1.4f), 6, mapSize - 6);
                    int pz = Mathf.Clamp(Mathf.RoundToInt(gz + perp.y * 1.4f), 6, mapSize - 6);
                    if (_heightMap[px, pz] < waterLevel + 0.04f) continue;

                    float yaw = Mathf.Atan2(sample.dir.x, sample.dir.y) * Mathf.Rad2Deg;
                    AddStructure(px, pz, StructureType.GrapplePole, 1.0f, yaw);
                }
            }
        }

        private void CarveTrail(Vector2Int start, Vector2Int goal)
        {
            Vector2Int current = start;
            int maxSteps = mapSize * 3;
            float distSinceLastSample = 0f;

            for (int step = 0; step < maxSteps && current != goal; step++)
            {
                Vector2Int best = current;
                float bestScore = float.MaxValue;

                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = current.x + dx, nz = current.y + dz;
                        if (nx < 1 || nx >= mapSize - 1 || nz < 1 || nz >= mapSize - 1) continue;
                        if (_heightMap[nx, nz] < waterLevel + 0.015f) continue;

                        float distToGoal = Vector2Int.Distance(new Vector2Int(nx, nz), goal);
                        float slopePenalty = Mathf.Abs(_heightMap[nx, nz] - _heightMap[current.x, current.y]) * 12f;
                        float score = distToGoal + slopePenalty;

                        if (score < bestScore) { bestScore = score; best = new Vector2Int(nx, nz); }
                    }
                }

                if (best == current) break;
                Vector2 stepDir = new Vector2(best.x - current.x, best.y - current.y);
                distSinceLastSample += stepDir.magnitude;
                current = best;

                if (_cellTypes[current.x, current.y] == CellType.Natural)
                    _cellTypes[current.x, current.y] = CellType.Trail;

                if (distSinceLastSample >= grapplePoleIntervalCells)
                {
                    _trailSamples.Add((current, stepDir.normalized));
                    distSinceLastSample = 0f;
                }
            }
        }

        private void BuildTerrainMesh()
        {
            Color[] palette =
            {
                new Color(0.72f, 0.66f, 0.47f), // 0: Seabed
                new Color(0.87f, 0.80f, 0.56f), // 1: Beach
                new Color(0.43f, 0.66f, 0.29f), // 2: Plains grass
                new Color(0.24f, 0.46f, 0.21f), // 3: Forest floor
                new Color(0.50f, 0.49f, 0.46f), // 4: Mountain stone
                new Color(0.42f, 0.42f, 0.44f), // 5: Steep cliff
                new Color(0.93f, 0.95f, 0.97f), // 6: Snow
                new Color(0.56f, 0.44f, 0.30f)  // 7: Dirt trail
            };

            int vertCount = mapSize * mapSize * 6;
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[vertCount];
            int v = 0;

            for (int z = 0; z < mapSize; z++)
            {
                for (int x = 0; x < mapSize; x++)
                {
                    float h00 = _heightMap[x, z], h10 = _heightMap[x + 1, z];
                    float h01 = _heightMap[x, z + 1], h11 = _heightMap[x + 1, z + 1];

                    Vector3 p00 = GridToWorld(x, z, h00), p10 = GridToWorld(x + 1, z, h10);
                    Vector3 p01 = GridToWorld(x, z + 1, h01), p11 = GridToWorld(x + 1, z + 1, h11);

                    BiomeType biome = _biomeMap[x, z];
                    bool isTrail = _cellTypes[x, z] == CellType.Trail;

                    WriteFlatTriangle(p00, p01, p11, (h00 + h01 + h11) / 3f, biome, isTrail, palette.Length, verts, uvs, tris, ref v);
                    WriteFlatTriangle(p00, p11, p10, (h00 + h11 + h10) / 3f, biome, isTrail, palette.Length, verts, uvs, tris, ref v);
                }
            }

            if (_runtimeMesh != null) SafeDestroy(_runtimeMesh);
            _runtimeMesh = new Mesh { name = "LowPolyTerrain", indexFormat = IndexFormat.UInt32 };
            _runtimeMesh.vertices = verts;
            _runtimeMesh.uv = uvs;
            _runtimeMesh.triangles = tris;
            _runtimeMesh.RecalculateNormals();
            _runtimeMesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = _runtimeMesh;
            MeshCollider mc = GetComponent<MeshCollider>();
            mc.sharedMesh = null;
            mc.sharedMesh = _runtimeMesh;

            if (makeTerrainGrappleable && _grappleLayer >= 0)
                gameObject.layer = _grappleLayer;

            if (_runtimePalette != null) SafeDestroy(_runtimePalette);
            _runtimePalette = new Texture2D(palette.Length, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _runtimePalette.SetPixels(palette);
            _runtimePalette.Apply();

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", _runtimePalette);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", _runtimePalette);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.06f);
            GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private void WriteFlatTriangle(
            Vector3 a, Vector3 b, Vector3 c,
            float avgH, BiomeType biome, bool isTrail,
            int paletteSize, Vector3[] verts, Vector2[] uvs, int[] tris, ref int v)
        {
            float slope = Vector3.Angle(Vector3.Cross(b - a, c - a).normalized, Vector3.up);
            int idx = isTrail ? 7 : (avgH < waterLevel - 0.01f ? 0 : (avgH > waterLevel + 0.02f && slope >= 34f ? 5 : biome switch
            {
                BiomeType.Water => 0,
                BiomeType.Beach => 1,
                BiomeType.Forest => 3,
                BiomeType.Mountain => 4,
                BiomeType.Snow => 6,
                _ => 2
            }));

            Vector2 uv = new Vector2((idx + 0.5f) / paletteSize, 0.5f);
            verts[v] = a; verts[v + 1] = b; verts[v + 2] = c;
            uvs[v] = uv; uvs[v + 1] = uv; uvs[v + 2] = uv;
            tris[v] = v; tris[v + 1] = v + 1; tris[v + 2] = v + 2;
            v += 3;
        }

        private void SetupWaterPlane()
        {
            if (_waterPlane == null)
            {
                Transform existing = transform.Find("Water");
                if (existing != null) _waterPlane = existing;
                else
                {
                    GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
                    water.name = "Water";
                    water.transform.SetParent(transform, false);
                    SafeDestroy(water.GetComponent<Collider>());

                    int waterLayer = LayerMask.NameToLayer("Water");
                    if (waterLayer >= 0) water.layer = waterLayer;

                    Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    Color waterColor = new Color(0.13f, 0.50f, 0.70f);
                    Material mat = new Material(shader) { color = waterColor };
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", waterColor);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.78f);
                    water.GetComponent<MeshRenderer>().sharedMaterial = mat;
                    _waterPlane = water.transform;
                }
            }

            float span = mapSize * cellSize * 1.45f;
            _waterPlane.position = new Vector3(0f, WaterWorldY, 0f);
            _waterPlane.localScale = new Vector3(span / 10f, 1f, span / 10f);
        }

        private void SetupUnderwaterNavMeshBlocker()
        {
            GameObject blocker = new GameObject("UnderwaterNavMeshBlocker");
            blocker.transform.SetParent(_objectsRoot, false);
            blocker.transform.localPosition = Vector3.zero;

            float span = mapSize * cellSize * 1.3f;
            float depth = 60f;
            NavMeshModifierVolume volume = blocker.AddComponent<NavMeshModifierVolume>();
            volume.size = new Vector3(span, depth, span);
            volume.center = new Vector3(0f, WaterWorldY + 0.25f - depth * 0.5f, 0f);
            volume.area = 1; // Not Walkable
        }

        private void SpawnStructureObjects(int s)
        {
            System.Random rng = new System.Random(s);
            Transform root = new GameObject("Structures").transform;
            root.SetParent(_objectsRoot, false);
            _lootAnchors.Clear();

            foreach (var item in _structures)
            {
                Quaternion rot = Quaternion.Euler(0f, item.yaw, 0f);
                GameObject[] pool = item.type switch
                {
                    StructureType.Cabin => cabinPrefabs,
                    StructureType.House => housePrefabs,
                    StructureType.Barn => barnPrefabs,
                    StructureType.Camp => campPrefabs,
                    StructureType.Watchtower => watchtowerPrefabs,
                    StructureType.Outpost => outpostPrefabs,
                    StructureType.StoneArch => stoneArchPrefabs,
                    StructureType.RockPillar => rockPillarPrefabs,
                    StructureType.GrapplePole => grapplePolePrefabs,
                    _ => null
                };

                GameObject prefab = PickRandomPrefab(pool, rng);
                GameObject spawned = prefab != null
                    ? Instantiate(prefab, item.world, rot, root)
                    : LowPolyModels.CreateStructure(item.type, item.world, rot, root);

                if (makeStructuresGrappleable && _grappleLayer >= 0)
                    LowPolyModels.ApplyLayerRecursive(spawned, _grappleLayer);

                CollectLootAnchors(spawned.transform);
            }
        }

        private void CollectLootAnchors(Transform root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == LowPolyModels.LootAnchorName)
                    _lootAnchors.Add(t);
            }
        }

        private void SpawnNatureObjects(int s)
        {
            System.Random rng = new System.Random(s);
            Transform root = new GameObject("Nature").transform;
            root.SetParent(_objectsRoot, false);
            _natureCount = 0;

            for (int z = 1; z < mapSize - 1; z++)
            {
                for (int x = 1; x < mapSize - 1; x++)
                {
                    if (_cellTypes[x, z] != CellType.Natural) continue;
                    BiomeType biome = _biomeMap[x, z];
                    if (biome == BiomeType.Water || biome == BiomeType.Snow) continue;
                    if (EstimateSlope(x, z) > 34f) continue;

                    float h = (_heightMap[x, z] + _heightMap[x + 1, z] + _heightMap[x, z + 1] + _heightMap[x + 1, z + 1]) * 0.25f;
                    if (h <= waterLevel + 0.015f) continue;

                    float tx = 0.15f + (float)rng.NextDouble() * 0.7f;
                    float tz = 0.15f + (float)rng.NextDouble() * 0.7f;
                    Vector3 pos = GridToWorld(x + tx, z + tz, h);
                    Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

                    // Tuned for taller 9-15m trees: lush canopy with clean swinging corridors between trunks
                    float treeChance = biome == BiomeType.Forest ? 0.11f * _treeDensityMultiplier :
                                      (biome == BiomeType.Plains ? 0.022f * _treeDensityMultiplier :
                                      (biome == BiomeType.Mountain ? 0.028f * _treeDensityMultiplier : 0f));

                    if (treeChance > 0f && rng.NextDouble() < treeChance)
                    {
                        float scale = Mathf.Lerp(0.85f, 1.42f, (float)rng.NextDouble());
                        bool pine = biome == BiomeType.Mountain || _activeArchetype == MapArchetype.Mountainous || rng.NextDouble() < 0.62;
                        GameObject prefab = PickRandomPrefab(pine ? pineTreePrefabs : oakTreePrefabs, rng);

                        GameObject tree;
                        if (prefab != null)
                        {
                            tree = Instantiate(prefab, pos, rot, root);
                            tree.transform.localScale *= scale;
                        }
                        else if (pine)
                            tree = LowPolyModels.CreatePineTree(pos, rot, scale, root);
                        else
                            tree = LowPolyModels.CreateOakTree(pos, rot, scale, root);

                        if (makeTreesAndRocksGrappleable && _grappleLayer >= 0)
                            LowPolyModels.ApplyLayerRecursive(tree, _grappleLayer);

                        _natureCount++;
                        continue;
                    }

                    float rockChance = (biome == BiomeType.Mountain ? 0.065f : 0.022f) * _rockDensityMultiplier;
                    if (rng.NextDouble() < rockChance)
                    {
                        Vector3 scale = new Vector3(
                            Mathf.Lerp(0.75f, 1.85f, (float)rng.NextDouble()),
                            Mathf.Lerp(0.65f, 1.55f, (float)rng.NextDouble()),
                            Mathf.Lerp(0.75f, 1.85f, (float)rng.NextDouble()));
                        GameObject rockPrefab = PickRandomPrefab(rockPrefabs, rng);

                        GameObject rock;
                        if (rockPrefab != null)
                        {
                            rock = Instantiate(rockPrefab, pos, rot, root);
                            rock.transform.localScale = Vector3.Scale(rockPrefab.transform.localScale, scale);
                        }
                        else
                            rock = LowPolyModels.CreateRock(pos, rot, scale, root);

                        if (makeTreesAndRocksGrappleable && _grappleLayer >= 0)
                            LowPolyModels.ApplyLayerRecursive(rock, _grappleLayer);

                        _natureCount++;
                        continue;
                    }

                    if ((biome == BiomeType.Forest || biome == BiomeType.Plains) && rng.NextDouble() < (biome == BiomeType.Forest ? 0.045f : 0.02f))
                    {
                        float scale = Mathf.Lerp(0.75f, 1.3f, (float)rng.NextDouble());
                        GameObject bushPrefab = PickRandomPrefab(bushPrefabs, rng);

                        if (bushPrefab != null)
                            Instantiate(bushPrefab, pos, rot, root).transform.localScale *= scale;
                        else
                            LowPolyModels.CreateBush(pos, rot, scale, root);

                        _natureCount++;
                    }
                }
            }
        }

        private void ComputePlayerSpawnPoint(int s)
        {
            System.Random rng = new System.Random(s);
            Vector2Int bestGrid = new Vector2Int(mapSize / 2, mapSize / 2);
            bool found = false;

            // Prefer a safe flat clearing just outside the first settlement cluster (so grapple targets are right ahead!)
            if (_clusterCenters.Count > 0)
            {
                Vector2Int hub = _clusterCenters[0];
                for (int attempt = 0; attempt < 120; attempt++)
                {
                    float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float dist = Mathf.Lerp(5.5f, 10.5f, (float)rng.NextDouble());
                    int gx = Mathf.Clamp(Mathf.RoundToInt(hub.x + Mathf.Cos(angle) * dist), 8, mapSize - 8);
                    int gz = Mathf.Clamp(Mathf.RoundToInt(hub.y + Mathf.Sin(angle) * dist), 8, mapSize - 8);

                    if (_cellTypes[gx, gz] == CellType.Structure) continue;
                    float h = _heightMap[gx, gz];
                    if (h < waterLevel + 0.06f) continue;
                    if (EstimateSlope(gx, gz) > 20f) continue;

                    bestGrid = new Vector2Int(gx, gz);
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                float bestScore = float.MaxValue;
                for (int z = 12; z < mapSize - 12; z += 2)
                {
                    for (int x = 12; x < mapSize - 12; x += 2)
                    {
                        if (_cellTypes[x, z] == CellType.Structure) continue;
                        float h = _heightMap[x, z];
                        if (h < waterLevel + 0.07f) continue;
                        float slope = EstimateSlope(x, z);
                        if (slope > 22f) continue;
                        float centerDist = Vector2.Distance(new Vector2(x, z), new Vector2(mapSize * 0.5f, mapSize * 0.5f));
                        float score = centerDist + slope * 1.5f;
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestGrid = new Vector2Int(x, z);
                        }
                    }
                }
            }

            PlayerSpawnPosition = GridToWorld(bestGrid.x, bestGrid.y, _heightMap[bestGrid.x, bestGrid.y]) + Vector3.up * 1.4f;

            GameObject marker = new GameObject("PlayerSpawnPoint");
            marker.transform.SetParent(_objectsRoot, false);
            marker.transform.position = PlayerSpawnPosition;
            if (_clusterCenters.Count > 0)
            {
                Vector2Int hub = _clusterCenters[0];
                Vector3 hubWorld = GridToWorld(hub.x, hub.y, _heightMap[hub.x, hub.y]);
                Vector3 lookDir = hubWorld - PlayerSpawnPosition;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.1f)
                    marker.transform.rotation = Quaternion.LookRotation(lookDir);
            }
            _spawnPointMarker = marker.transform;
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

            _navMeshSurface.collectObjects = CollectObjects.Children;
            _navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            _navMeshSurface.layerMask = mask;
            _navMeshSurface.BuildNavMesh();
        }

        private void SpawnLootChests(int s)
        {
            _chestCount = 0;
            if (lootChestPrefab == null || maxLootChests <= 0 || _lootAnchors.Count == 0) return;

            System.Random rng = new System.Random(s);
            List<Transform> shuffled = new List<Transform>(_lootAnchors);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            Transform root = new GameObject("LootChests").transform;
            root.SetParent(_objectsRoot, false);

            int toSpawn = Mathf.Min(maxLootChests, shuffled.Count);
            for (int i = 0; i < toSpawn; i++)
            {
                Transform anchor = shuffled[i];
                Instantiate(lootChestPrefab, anchor.position, anchor.rotation, root);
                _chestCount++;
            }

            if (Application.isPlaying)
            {
                PlayerChestInteraction chestInteraction = FindAnyObjectByType<PlayerChestInteraction>();
                if (chestInteraction != null)
                    chestInteraction.RefreshChests();
            }
        }

        private void SpawnZombies(int s)
        {
            _zombieSpawnedCount = 0;
            if (zombiePrefabs == null || zombiePrefabs.Length == 0 || zombieCount <= 0) return;

            System.Random rng = new System.Random(s);
            Transform root = new GameObject("Zombies").transform;
            root.SetParent(_objectsRoot, false);

            int attempts = 0;
            int maxAttempts = zombieCount * 20;

            while (_zombieSpawnedCount < zombieCount && attempts < maxAttempts)
            {
                attempts++;
                Vector3 candidate;

                // 65% near settlements/landmarks, 35% scattered across dry land
                if (_structures.Count > 0 && rng.NextDouble() < 0.65)
                {
                    var st = _structures[rng.Next(_structures.Count)];
                    float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float radius = Mathf.Lerp(6f, 20f, (float)rng.NextDouble());
                    candidate = st.world + new Vector3(Mathf.Cos(angle) * radius, 2f, Mathf.Sin(angle) * radius);
                }
                else
                {
                    int gx = rng.Next(12, mapSize - 12);
                    int gz = rng.Next(12, mapSize - 12);
                    float h = _heightMap[gx, gz];
                    if (h < waterLevel + 0.05f) continue;
                    candidate = GridToWorld(gx, gz, h) + Vector3.up * 2f;
                }

                if (Vector3.Distance(candidate, PlayerSpawnPosition) < minZombieDistanceFromPlayer)
                    continue;

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                {
                    if (hit.position.y <= WaterWorldY + 0.5f) continue;
                    if (Vector3.Distance(hit.position, PlayerSpawnPosition) < minZombieDistanceFromPlayer) continue;

                    GameObject prefab = PickRandomPrefab(zombiePrefabs, rng);
                    if (prefab == null) break;

                    Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    Instantiate(prefab, hit.position, rot, root);
                    _zombieSpawnedCount++;
                }
            }
        }

        private bool HasClusterSpacing(int gx, int gz, float minDist)
        {
            foreach (var c in _clusterCenters)
                if (Vector2Int.Distance(c, new Vector2Int(gx, gz)) < minDist) return false;
            return true;
        }

        private bool HasStructureSpacing(int gx, int gz, float minDist)
        {
            foreach (var s in _structures)
                if (Vector2Int.Distance(s.grid, new Vector2Int(gx, gz)) < minDist) return false;
            return true;
        }

        private float EstimateSlope(int x, int z)
        {
            float dx = (_heightMap[Mathf.Min(mapSize, x + 1), z] - _heightMap[Mathf.Max(0, x - 1), z]) * 0.5f * _heightMultiplier;
            float dz = (_heightMap[x, Mathf.Min(mapSize, z + 1)] - _heightMap[x, Mathf.Max(0, z - 1)]) * 0.5f * _heightMultiplier;
            return Vector3.Angle(new Vector3(-dx, cellSize, -dz).normalized, Vector3.up);
        }

        private Vector3 GridToWorld(float gx, float gz, float normH)
        {
            float offset = -mapSize * cellSize * 0.5f;
            return new Vector3(offset + gx * cellSize, normH * _heightMultiplier, offset + gz * cellSize);
        }

        private void ClearPreviousObjects()
        {
            Transform existing = transform.Find("GeneratedObjects");
            if (existing != null) SafeDestroy(existing.gameObject);
            _objectsRoot = new GameObject("GeneratedObjects").transform;
            _objectsRoot.SetParent(transform, false);
        }

        private static GameObject PickRandomPrefab(GameObject[] pool, System.Random rng)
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
            GUILayout.BeginArea(new Rect(14, 14, 305, 255), GUI.skin.box);
            GUILayout.Label($"<b>Map Type:</b> {_activeArchetypeLabel}  (F1: Gizle)");
            GUILayout.Label($"<b>Seed:</b> {seed}  |  Structures: {_structures.Count}  |  Nature: {_natureCount}");
            GUILayout.Label($"Chests: {_chestCount}  |  Zombies: {_zombieSpawnedCount}");
            GUILayout.Space(4);

            // Seed input row so user can enter a favorite seed directly in Play Mode
            GUILayout.BeginHorizontal();
            GUILayout.Label("Seed:", GUILayout.Width(40));
            _seedInputBuffer = GUILayout.TextField(_seedInputBuffer, 14);
            if (GUILayout.Button("Load", GUILayout.Width(58)))
            {
                if (int.TryParse(_seedInputBuffer, out int parsedSeed))
                {
                    useFixedSeed = true;
                    GenerateMap(parsedSeed);
                }
            }
            if (GUILayout.Button("Copy", GUILayout.Width(48)))
            {
                GUIUtility.systemCopyBuffer = seed.ToString();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            if (GUILayout.Button("Generate Random Map (F5)", GUILayout.Height(28)))
            {
                useFixedSeed = false;
                mapArchetype = MapArchetype.Random;
                GenerateRandomMap();
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mountainous")) { useFixedSeed = false; mapArchetype = MapArchetype.Mountainous; GenerateRandomMap(); }
            if (GUILayout.Button("Plains")) { useFixedSeed = false; mapArchetype = MapArchetype.Plains; GenerateRandomMap(); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Forest")) { useFixedSeed = false; mapArchetype = MapArchetype.Forest; GenerateRandomMap(); }
            if (GUILayout.Button("Mixed")) { useFixedSeed = false; mapArchetype = MapArchetype.Mixed; GenerateRandomMap(); }
            GUILayout.EndHorizontal();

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
