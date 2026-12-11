using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Builds a fresh maze for each run and adds more monster types as run time increases.</summary>
[DisallowMultipleComponent]
public sealed class ProceduralMazeController : MonoBehaviour
{
    [Header("Maze Size")]
    [SerializeField, Range(8, 30)] private int mazeWidth = 20;
    [SerializeField, Range(8, 30)] private int mazeHeight = 20;
    [SerializeField, Min(1.5f)] private float tileSize = 2.05f;
    [SerializeField, Min(2f)] private float wallHeight = 3.2f;

    [Header("Random Rooms")]
    [SerializeField, Range(2, 12)] private int roomCount = 7;
    [SerializeField, Range(2, 6)] private int minimumRoomCells = 2;
    [SerializeField, Range(2, 8)] private int maximumRoomCells = 5;

    [Header("Facility Route Variety")]
    [SerializeField, Range(0, 40)] private int extraRouteLoops = 12;
    [SerializeField, Range(0, 16)] private int widenedPassageCount = 5;

    [Header("Retro Visual Treatment")]
    [SerializeField, Range(-100f, 0f)] private float retroSaturation = -38f;
    [SerializeField, Range(-20f, 40f)] private float retroContrast = 16f;
    [SerializeField, Range(0f, 0.5f)] private float retroFilmGrain = 0.015f;
    [SerializeField, Range(0f, 0.7f)] private float retroVignette = 0.08f;

    [Header("Camera-Dependent Maze Darkness")]
    [SerializeField, Range(0.1f, 1f)] private float ambientMultiplierWithBothLightsOff = 0.28f;
    [SerializeField, Min(0.1f)] private float ambientTransitionSpeed = 3f;

    [Header("Orb Objective")]
    [SerializeField, Range(3, 12)] private int orbCount = 6;
    [SerializeField, Range(0f, 0.5f)] private float flashlightChargePerOrb = 0.18f;

    [Header("Emergency Flash Cells")]
    [SerializeField, Range(0, 4)] private int emergencyFlashCellCount = 1;
    [SerializeField, Range(1, 10)] private int chargesPerEmergencyFlashCell = 3;

    [Header("Legacy Dungeon Overrides (unused in the industrial scene)")]
    [SerializeField] private Material dungeonWallMaterial;
    [SerializeField] private Material[] wallVariationMaterials;
    [SerializeField] private Material dungeonFloorMaterial;
    [SerializeField] private Material metalFloorMaterial;
    [SerializeField] private Material woodFloorMaterial;
    [SerializeField] private Material dungeonRoofMaterial;
    [SerializeField] private GameObject dungeonCeilingPrefab;
    [SerializeField] private GameObject[] roomDecorationPrefabs;
    [SerializeField] private GameObject storageBoxPrefab;
    [SerializeField] private GameObject openedStorageBoxPrefab;
    [SerializeField, Range(0f, 1f)] private float supplyCrateFlashlightRecharge = 0.22f;

    [Header("Industrial Environment")]
    [SerializeField] private GameObject industrialModelLibraryPrefab;
    [SerializeField] private Texture2D industrialWallTexture;
    [SerializeField] private Texture2D industrialWallNormal;
    [SerializeField] private Texture2D industrialFloorTexture;
    [SerializeField] private Texture2D industrialFloorNormal;
    [SerializeField] private Texture2D industrialConcreteTexture;
    [SerializeField] private Texture2D industrialConcreteNormal;
    [SerializeField] private string[] industrialDecorationModelNames =
    {
        "Bags_1", "Bags_2", "Barrel_1", "Barrel_2", "Barrel_3", "Box_wide_wood", "Box_wood",
        "Cargo_1", "Cargo_2", "Cargo_4", "Generator", "Metal_cabinet_1", "Metal_cabinet_2",
        "Ventilation_1", "Ventilation_2", "Ventilation_3", "Pipes", "Pipes_support", "Roadblock",
        "Palet", "Palet_single", "Palet_stack"
    };
    [SerializeField, Range(0f, 1f)] private float industrialDecorationChance = 0.6f;
    [SerializeField, Min(0.05f)] private float industrialWallPanelThickness = 0.28f;

    [Header("Imported Monster Models")]
    [SerializeField] private GameObject medusaVisualPrefab;
    [SerializeField] private GameObject shyGhostVisualPrefab;
    [SerializeField] private GameObject attentionSeekerVisualPrefab;
    [SerializeField] private GameObject weepingAngelVisualPrefab;
    [SerializeField] private Material zombieMutantUrpMaterial;
    [SerializeField, Min(0.5f)] private float importedMonsterHeight = 2.2f;

    [Header("Monster Spawn Safety")]
    [SerializeField, Min(1f)] private float monsterSpawnMinimumPlayerDistance = 24f;
    [SerializeField, Min(1f)] private float monsterSpawnMaximumPlayerDistance = 42f;
    [SerializeField, Min(1f)] private float monsterSpawnMinimumRespawnDistance = 16f;

    [Header("Caught Respawn")]
    [SerializeField, Min(0f)] private float caughtRespawnMinimumDistance = 8f;
    [SerializeField, Min(0f)] private float caughtRespawnMonsterSafetyDistance = 12f;

    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.right,
        Vector2Int.left,
        Vector2Int.up,
        Vector2Int.down
    };

    private readonly List<Vector2Int> openTiles = new List<Vector2Int>();
    private readonly List<Vector2Int> solutionPath = new List<Vector2Int>();
    private readonly List<Monster> spawnedMonsters = new List<Monster>();
    private readonly List<OrbCollectible> spawnedOrbs = new List<OrbCollectible>();
    private readonly List<RectInt> generatedRooms = new List<RectInt>();
    private readonly HashSet<Vector2Int> occupiedDecorationTiles = new HashSet<Vector2Int>();
    private readonly List<Material> runtimeVisualMaterials = new List<Material>();
    private readonly Dictionary<Material, Material> convertedMaterialCache = new Dictionary<Material, Material>();

    private GameObject runtimeMazeRoot;
    private readonly List<Mesh> runtimeGeneratedMeshes = new List<Mesh>();
    private readonly List<PrefabMeshSource> industrialWallMeshSources = new List<PrefabMeshSource>();
    private readonly List<PrefabMeshSource> industrialFloorMeshSources = new List<PrefabMeshSource>();
    private readonly List<GameObject> industrialDecorationModels = new List<GameObject>();
    private Mesh runtimeCeilingMesh;
    private Material roofMaterial;
    private Transform playerTransform;
    private PlayerController playerController;
    private PlayerVisibility playerVisibility;
    private GameManager gameManager;
    private NavMeshSurface navMeshSurface;
    private Material wallMaterial;
    private Material[] runtimeWallMaterials;
    private Material floorMaterial;
    private Material metalFloorRuntimeMaterial;
    private Material concreteFloorRuntimeMaterial;
    private Material markerMaterial;
    private Material monsterMaterial;
    private Material orbMaterial;
    private MaterialPropertyBlock monsterPropertyBlock;
    private System.Random random;
    private bool[,] walkableTiles;
    private float elapsedSeconds;
    private int nextMonsterWave;
    private int difficultyTier;
    private int collectedOrbCount;
    private int ignoreRaycastLayer;
    private readonly List<Light> environmentalLights = new List<Light>();
    private Light flickeringLight;
    private float flickeringLightBaseIntensity;
    private float flickeringLightEndTime;
    private float nextEnvironmentalLightEvent;

    private sealed class PrefabMeshSource
    {
        public Mesh Mesh;
        public Matrix4x4 MeshToRoot;
        public Bounds Bounds;
        public Quaternion RootRotation;
        public Vector3 RootScale;
        public Material Material;
    }

    public float ElapsedSeconds => elapsedSeconds;
    public int ThreatLevel => 1 + nextMonsterWave;
    public int GridWidth => walkableTiles != null ? walkableTiles.GetLength(0) : 0;
    public int GridHeight => walkableTiles != null ? walkableTiles.GetLength(1) : 0;
    public float TileWorldSize => tileSize;
    public int TotalOrbCount => spawnedOrbs.Count;
    public int CollectedOrbCount => collectedOrbCount;
    public bool AllOrbsCollected => collectedOrbCount >= spawnedOrbs.Count;
    public Vector2Int ExitTile => solutionPath.Count > 0 ? solutionPath[solutionPath.Count - 1] : Vector2Int.zero;
    public IReadOnlyList<OrbCollectible> Orbs => spawnedOrbs;

    /// <summary>Selects a random open map tile away from the caught position and active monsters.</summary>
    public bool TryGetRandomCaughtRespawnPoint(Vector3 caughtPosition, out Vector3 position,
        out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;
        if (openTiles.Count == 0 || runtimeMazeRoot == null || random == null)
        {
            return false;
        }

        Vector2Int selectedTile = Vector2Int.zero;
        int safeCandidateCount = 0;
        float bestFallbackScore = float.NegativeInfinity;
        Vector2Int fallbackTile = Vector2Int.zero;

        for (int i = 0; i < openTiles.Count; i++)
        {
            Vector2Int candidate = openTiles[i];
            if (occupiedDecorationTiles.Contains(candidate)) continue;

            Vector3 candidatePosition = TileToWorld(candidate, 0.1f);
            float distanceFromCaught = Vector3.Distance(candidatePosition, caughtPosition);
            float nearestMonsterDistance = GetNearestActiveMonsterDistance(candidatePosition);
            float fallbackScore = Mathf.Min(distanceFromCaught, nearestMonsterDistance);
            if (fallbackScore > bestFallbackScore)
            {
                bestFallbackScore = fallbackScore;
                fallbackTile = candidate;
            }

            if (distanceFromCaught < caughtRespawnMinimumDistance ||
                nearestMonsterDistance < caughtRespawnMonsterSafetyDistance)
            {
                continue;
            }

            safeCandidateCount++;
            if (random.Next(safeCandidateCount) == 0)
            {
                selectedTile = candidate;
            }
        }

        if (safeCandidateCount == 0)
        {
            if (bestFallbackScore == float.NegativeInfinity) return false;
            selectedTile = fallbackTile;
        }

        position = TileToWorld(selectedTile, 0.1f);
        rotation = Quaternion.Euler(0f, random.Next(4) * 90f, 0f);
        return true;
    }

    private float GetNearestActiveMonsterDistance(Vector3 position)
    {
        float nearestDistance = float.PositiveInfinity;
        for (int i = 0; i < spawnedMonsters.Count; i++)
        {
            Monster monster = spawnedMonsters[i];
            if (monster == null || !monster.isActiveAndEnabled) continue;
            float distance = Vector3.Distance(position, monster.transform.position);
            if (distance < nearestDistance) nearestDistance = distance;
        }

        return nearestDistance;
    }
    public event Action<string> MonsterIntroduced;
    public event Action<int, int> OrbCountChanged;
    public event Action<OrbCollectible> OrbCollected;

    private void Awake()
    {
        gameManager = GameManager.Instance;
        playerController = FindFirstObjectByType<PlayerController>();
        playerVisibility = playerController != null
            ? playerController.GetComponent<PlayerVisibility>()
            : null;
        playerTransform = playerController != null ? playerController.transform : null;
        ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
        monsterPropertyBlock = new MaterialPropertyBlock();
        EnsureMaterials();
    }

    private void Update()
    {
        if (gameManager == null)
        {
            gameManager = GameManager.Instance;
        }

        if (gameManager == null || gameManager.CurrentState != GameManager.GameState.Playing)
        {
            return;
        }

        UpdateAmbientLightingForCameraEquipment();
        elapsedSeconds += Time.deltaTime;
        SpawnDueMonsterWave();
        UpdateEnvironmentalLightFlicker();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < runtimeGeneratedMeshes.Count; i++)
        {
            if (runtimeGeneratedMeshes[i] != null) Destroy(runtimeGeneratedMeshes[i]);
        }

        if (runtimeCeilingMesh != null)
        {
            Destroy(runtimeCeilingMesh);
        }

        DestroyRuntimeMaterial(wallMaterial);
        DestroyRuntimeMaterial(floorMaterial);
        DestroyRuntimeMaterial(markerMaterial);
        DestroyRuntimeMaterial(monsterMaterial);
        DestroyRuntimeMaterial(orbMaterial);
        DestroyRuntimeMaterial(roofMaterial);
        for (int i = 0; i < runtimeVisualMaterials.Count; i++)
        {
            DestroyRuntimeMaterial(runtimeVisualMaterials[i]);
        }
    }

    /// <summary>Replaces the old blockout with a randomized maze and starts a new timed attempt.</summary>
    public void BeginNewRun()
    {
        gameManager = GameManager.Instance;
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
            playerTransform = playerController != null ? playerController.transform : null;
        }

        if (playerController == null || playerTransform == null)
        {
            Debug.LogError("ProceduralMazeController needs an active Player with PlayerController.", this);
            return;
        }

        playerController.GetComponent<PlayerVisibility>()?.ResetFlashlightBattery();

        if (runtimeMazeRoot != null)
        {
            runtimeMazeRoot.SetActive(false);
            Destroy(runtimeMazeRoot);
        }

        for (int i = 0; i < runtimeGeneratedMeshes.Count; i++)
        {
            if (runtimeGeneratedMeshes[i] != null) Destroy(runtimeGeneratedMeshes[i]);
        }
        runtimeGeneratedMeshes.Clear();
        industrialWallMeshSources.Clear();
        industrialFloorMeshSources.Clear();
        industrialDecorationModels.Clear();

        if (runtimeCeilingMesh != null)
        {
            Destroy(runtimeCeilingMesh);
            runtimeCeilingMesh = null;
        }

        HideOldBlockout();
        elapsedSeconds = 0f;
        nextMonsterWave = 0;
        difficultyTier = 0;
        spawnedMonsters.Clear();
        spawnedOrbs.Clear();
        occupiedDecorationTiles.Clear();
        collectedOrbCount = 0;
        environmentalLights.Clear();
        flickeringLight = null;

        random = new System.Random(unchecked(Environment.TickCount * 397 ^ GetInstanceID() ^ Guid.NewGuid().GetHashCode()));
        BuildMazeData();

        runtimeMazeRoot = new GameObject("Random Maze Run");
        industrialWallMeshSources.Clear();
        industrialFloorMeshSources.Clear();
        try
        {
            CacheIndustrialDecorationModels();
        }
        catch (Exception exception)
        {
            // Imported prop meshes are optional. A malformed model reference must not abort maze generation.
            Debug.LogWarning("Industrial model library could not be loaded; building the maze with its " +
                             "assigned Industrial textures instead. " + exception.Message, this);
            industrialWallMeshSources.Clear();
            industrialFloorMeshSources.Clear();
            industrialDecorationModels.Clear();
        }

        BuildFloorAndWalls();
        BuildRoof();
        BuildRoomDecorations();
        BuildRoomFloorVariations();
        PlacePlayerAtStart();
        CreateCheckpoint();
        CreateExit();
        SpawnOrbs();
        SpawnEmergencyFlashCells();
        BuildRuntimeNavMesh();
        SpawnInitialMedusa();
        ConfigureDarkMazeLighting();

        if (gameManager != null)
        {
            gameManager.ResetProgressForNewRun();
        }
    }

    private void HideOldBlockout()
    {
        GameObject blockout = GameObject.Find("Level01_Blockout");
        if (blockout != null)
        {
            blockout.SetActive(false);
        }

        GameObject oldFloor = GameObject.Find("Floor");
        if (oldFloor != null)
        {
            oldFloor.SetActive(false);
        }

        // This is the temporary single-wall blockout object from the earlier scene setup.
        GameObject oldTestWall = GameObject.Find("TestWall");
        if (oldTestWall != null)
        {
            oldTestWall.SetActive(false);
        }

        Monster[] existingMonsters = FindObjectsByType<Monster>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        for (int i = 0; i < existingMonsters.Length; i++)
        {
            if (existingMonsters[i] != null)
            {
                if (ignoreRaycastLayer >= 0)
                {
                    SetLayerRecursively(existingMonsters[i].transform, ignoreRaycastLayer);
                }

                existingMonsters[i].gameObject.SetActive(false);
            }
        }
    }

    private void BuildMazeData()
    {
        int gridWidth = mazeWidth * 2 + 1;
        int gridHeight = mazeHeight * 2 + 1;
        walkableTiles = new bool[gridWidth, gridHeight];
        openTiles.Clear();
        solutionPath.Clear();
        generatedRooms.Clear();

        bool[,] visitedCells = new bool[mazeWidth, mazeHeight];
        List<Vector2Int> stack = new List<Vector2Int>(mazeWidth * mazeHeight);
        Vector2Int startCell = Vector2Int.zero;
        visitedCells[startCell.x, startCell.y] = true;
        OpenCellAndTile(startCell);
        stack.Add(startCell);

        while (stack.Count > 0)
        {
            Vector2Int current = stack[stack.Count - 1];
            List<Vector2Int> unvisitedNeighbors = new List<Vector2Int>(4);
            for (int i = 0; i < Directions.Length; i++)
            {
                Vector2Int neighbor = current + Directions[i];
                if (IsInsideCellGrid(neighbor) && !visitedCells[neighbor.x, neighbor.y])
                {
                    unvisitedNeighbors.Add(neighbor);
                }
            }

            if (unvisitedNeighbors.Count == 0)
            {
                stack.RemoveAt(stack.Count - 1);
                continue;
            }

            Vector2Int next = unvisitedNeighbors[random.Next(unvisitedNeighbors.Count)];
            visitedCells[next.x, next.y] = true;
            Vector2Int currentTile = CellToTile(current);
            Vector2Int nextTile = CellToTile(next);
            Vector2Int connectingTile = (currentTile + nextTile) / 2;
            walkableTiles[connectingTile.x, connectingTile.y] = true;
            OpenCellAndTile(next);
            stack.Add(next);
        }

        CarveRandomRooms();
        CarveExtraRouteLoops();
        BuildSolutionPath(CellToTile(Vector2Int.zero), CellToTile(new Vector2Int(mazeWidth - 1, mazeHeight - 1)));
        WidenFacilityPassages();

        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridHeight; z++)
            {
                if (walkableTiles[x, z])
                {
                    openTiles.Add(new Vector2Int(x, z));
                }
            }
        }

    }

    /// <summary>Adds a few alternate connections so routes are less like a single branching tree.</summary>
    private void CarveExtraRouteLoops()
    {
        int width = walkableTiles.GetLength(0);
        int height = walkableTiles.GetLength(1);
        List<Vector2Int> candidates = new List<Vector2Int>();

        for (int x = 1; x < width - 1; x++)
        {
            for (int z = 1; z < height - 1; z++)
            {
                if (walkableTiles[x, z]) continue;
                bool joinsHorizontalRoute = walkableTiles[x - 1, z] && walkableTiles[x + 1, z];
                bool joinsVerticalRoute = walkableTiles[x, z - 1] && walkableTiles[x, z + 1];
                if (joinsHorizontalRoute || joinsVerticalRoute)
                    candidates.Add(new Vector2Int(x, z));
            }
        }

        int linksToOpen = Mathf.Min(extraRouteLoops, candidates.Count);
        for (int i = 0; i < linksToOpen; i++)
        {
            int selected = random.Next(i, candidates.Count);
            Vector2Int swap = candidates[i];
            candidates[i] = candidates[selected];
            candidates[selected] = swap;
            Vector2Int connector = candidates[i];
            walkableTiles[connector.x, connector.y] = true;
        }
    }

    /// <summary>Widens selected straight route stretches into uneven service-hall sections.</summary>
    private void WidenFacilityPassages()
    {
        if (widenedPassageCount <= 0 || solutionPath.Count < 8) return;

        List<int> straightPathIndices = new List<int>();
        for (int i = 2; i < solutionPath.Count - 2; i++)
        {
            Vector2Int incoming = solutionPath[i] - solutionPath[i - 1];
            Vector2Int outgoing = solutionPath[i + 1] - solutionPath[i];
            if (incoming == outgoing) straightPathIndices.Add(i);
        }

        int sectionsToWiden = Mathf.Min(widenedPassageCount, straightPathIndices.Count);
        int width = walkableTiles.GetLength(0);
        int height = walkableTiles.GetLength(1);
        for (int i = 0; i < sectionsToWiden; i++)
        {
            int selected = random.Next(i, straightPathIndices.Count);
            int swap = straightPathIndices[i];
            straightPathIndices[i] = straightPathIndices[selected];
            straightPathIndices[selected] = swap;

            int pathIndex = straightPathIndices[i];
            Vector2Int direction = solutionPath[pathIndex + 1] - solutionPath[pathIndex];
            Vector2Int side = new Vector2Int(-direction.y, direction.x) * (random.Next(0, 2) == 0 ? 1 : -1);
            int halfLength = random.Next(1, 3);
            for (int offset = -halfLength; offset <= halfLength; offset++)
            {
                Vector2Int routeTile = solutionPath[pathIndex] + direction * offset;
                Vector2Int widenedTile = routeTile + side;
                if (widenedTile.x > 0 && widenedTile.x < width - 1 &&
                    widenedTile.y > 0 && widenedTile.y < height - 1)
                {
                    walkableTiles[widenedTile.x, widenedTile.y] = true;
                }
            }
        }
    }

    /// <summary>Widens random rectangular areas into rooms while keeping the carved maze connected.</summary>
    private void CarveRandomRooms()
    {
        int smallest = Mathf.Clamp(minimumRoomCells, 2, Mathf.Min(mazeWidth, mazeHeight) - 2);
        int largestWidth = Mathf.Clamp(maximumRoomCells, smallest, mazeWidth - 2);
        int largestHeight = Mathf.Clamp(maximumRoomCells, smallest, mazeHeight - 2);

        for (int roomIndex = 0; roomIndex < roomCount; roomIndex++)
        {
            int roomWidth = random.Next(smallest, largestWidth + 1);
            int roomHeight = random.Next(smallest, largestHeight + 1);
            int startX = random.Next(1, mazeWidth - roomWidth);
            int startY = random.Next(1, mazeHeight - roomHeight);
            int endX = startX + roomWidth - 1;
            int endY = startY + roomHeight - 1;

            int firstTileX = startX * 2 + 1;
            int lastTileX = endX * 2 + 1;
            int firstTileY = startY * 2 + 1;
            int lastTileY = endY * 2 + 1;
            for (int x = firstTileX; x <= lastTileX; x++)
            {
                for (int y = firstTileY; y <= lastTileY; y++)
                {
                    walkableTiles[x, y] = true;
                }
            }

            generatedRooms.Add(new RectInt(startX, startY, roomWidth, roomHeight));
        }
    }

    private void OpenCellAndTile(Vector2Int cell)
    {
        Vector2Int tile = CellToTile(cell);
        walkableTiles[tile.x, tile.y] = true;
    }

    private bool IsInsideCellGrid(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < mazeWidth && cell.y >= 0 && cell.y < mazeHeight;
    }

    private static Vector2Int CellToTile(Vector2Int cell)
    {
        return cell * 2 + Vector2Int.one;
    }

    private void BuildSolutionPath(Vector2Int start, Vector2Int end)
    {
        int width = walkableTiles.GetLength(0);
        int height = walkableTiles.GetLength(1);
        bool[,] visited = new bool[width, height];
        Vector2Int[,] previous = new Vector2Int[width, height];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        visited[start.x, start.y] = true;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            if (current == end)
            {
                break;
            }

            for (int i = 0; i < Directions.Length; i++)
            {
                Vector2Int next = current + Directions[i];
                if (next.x < 0 || next.x >= width || next.y < 0 || next.y >= height ||
                    !walkableTiles[next.x, next.y] || visited[next.x, next.y])
                {
                    continue;
                }

                visited[next.x, next.y] = true;
                previous[next.x, next.y] = current;
                queue.Enqueue(next);
            }
        }

        if (!visited[end.x, end.y])
        {
            Debug.LogError("Maze generation could not find a route to the exit.", this);
            return;
        }

        Vector2Int tile = end;
        solutionPath.Add(tile);
        while (tile != start)
        {
            tile = previous[tile.x, tile.y];
            solutionPath.Add(tile);
        }

        solutionPath.Reverse();
    }

    private void BuildFloorAndWalls()
    {
        int gridWidth = walkableTiles.GetLength(0);
        int gridHeight = walkableTiles.GetLength(1);

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Industrial Floor Collision";
        floor.transform.SetParent(runtimeMazeRoot.transform, false);
        floor.transform.localScale = new Vector3(gridWidth * tileSize, 0.4f, gridHeight * tileSize);
        floor.transform.localPosition = new Vector3(0f, -0.2f, 0f);
        ApplyMaterial(floor, floorMaterial);
        // Keep this textured floor visible as a reliable base under imported floor meshes.
        // The imported tiles add detail, but a bad source transform must never leave the maze floating over the skybox.
        BuildImportedIndustrialFloorTiles(gridWidth * tileSize, gridHeight * tileSize);

        if (floorMaterial != null && floorMaterial.HasProperty("_BaseMap"))
        {
            Vector2 floorTiling = new Vector2(mazeWidth * 2f, mazeHeight * 2f);
            floorMaterial.SetTextureScale("_BaseMap", floorTiling);
            if (floorMaterial.HasProperty("_BumpMap"))
            {
                floorMaterial.SetTextureScale("_BumpMap", floorTiling);
            }
        }

        GameObject meshTemplate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Mesh cubeMesh = meshTemplate.GetComponent<MeshFilter>().sharedMesh;
        meshTemplate.SetActive(false);
        Destroy(meshTemplate);

        List<CombineInstance> collisionParts = new List<CombineInstance>();
        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridHeight; z++)
            {
                if (walkableTiles[x, z])
                {
                    continue;
                }

                collisionParts.Add(new CombineInstance
                {
                    mesh = cubeMesh,
                    transform = Matrix4x4.TRS(
                        TileToWorld(new Vector2Int(x, z), wallHeight * 0.5f),
                        Quaternion.identity,
                        new Vector3(tileSize, wallHeight, tileSize))
                });

            }
        }

        if (collisionParts.Count > 0)
        {
            Mesh collisionMesh = CombineEnvironmentParts(collisionParts, "Industrial Maze Wall Collision");
            GameObject collisionObject = new GameObject("Maze Wall Collision");
            collisionObject.transform.SetParent(runtimeMazeRoot.transform, false);
            MeshCollider meshCollider = collisionObject.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = collisionMesh;
            MeshFilter wallFilter = collisionObject.AddComponent<MeshFilter>();
            wallFilter.sharedMesh = collisionMesh;
            MeshRenderer wallRenderer = collisionObject.AddComponent<MeshRenderer>();
            wallRenderer.sharedMaterial = wallMaterial;
            wallRenderer.receiveShadows = true;
        }

    }

    private Mesh CombineEnvironmentParts(List<CombineInstance> parts, string meshName)
    {
        Mesh mesh = new Mesh { name = meshName };
        int vertexCount = 0;
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i].mesh != null) vertexCount += parts[i].mesh.vertexCount;
        }

        if (vertexCount > 65535)
        {
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }

        mesh.CombineMeshes(parts.ToArray(), true, true);
        runtimeGeneratedMeshes.Add(mesh);
        return mesh;
    }

    private void BuildIndustrialWallPanelMeshes(int gridWidth, int gridHeight)
    {
        List<CombineInstance>[] panelParts = new List<CombineInstance>[industrialWallMeshSources.Count];
        for (int i = 0; i < panelParts.Length; i++) panelParts[i] = new List<CombineInstance>();

        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridHeight; z++)
            {
                if (!walkableTiles[x, z]) continue;
                Vector2Int tile = new Vector2Int(x, z);
                for (int directionIndex = 0; directionIndex < Directions.Length; directionIndex++)
                {
                    Vector2Int direction = Directions[directionIndex];
                    int neighborX = x + direction.x;
                    int neighborZ = z + direction.y;
                    bool neighborIsWalkable = neighborX >= 0 && neighborX < gridWidth &&
                                              neighborZ >= 0 && neighborZ < gridHeight &&
                                              walkableTiles[neighborX, neighborZ];
                    if (neighborIsWalkable) continue;

                    int sourceIndex = random.Next(industrialWallMeshSources.Count);
                    PrefabMeshSource source = industrialWallMeshSources[sourceIndex];
                    Vector3 absoluteRootScale = new Vector3(Mathf.Max(Mathf.Abs(source.RootScale.x), 0.01f),
                        Mathf.Max(Mathf.Abs(source.RootScale.y), 0.01f),
                        Mathf.Max(Mathf.Abs(source.RootScale.z), 0.01f));
                    Vector3 effectiveBounds = Vector3.Scale(source.Bounds.size, absoluteRootScale);
                    bool sourceLongAxisX = effectiveBounds.x >= effectiveBounds.z;
                    bool wallRunsAlongX = direction.y != 0;
                    float yaw = sourceLongAxisX == wallRunsAlongX ? 0f : 90f;
                    Quaternion rotation = source.RootRotation * Quaternion.Euler(0f, yaw, 0f);
                    Vector3 fitScale = sourceLongAxisX
                        ? new Vector3(tileSize / effectiveBounds.x,
                            wallHeight / Mathf.Max(effectiveBounds.y, 0.01f),
                            industrialWallPanelThickness / Mathf.Max(effectiveBounds.z, 0.01f))
                        : new Vector3(industrialWallPanelThickness / Mathf.Max(effectiveBounds.x, 0.01f),
                            wallHeight / Mathf.Max(effectiveBounds.y, 0.01f),
                            tileSize / effectiveBounds.z);
                    Vector3 scale = Vector3.Scale(fitScale, source.RootScale);

                    Vector3 faceDirection = new Vector3(direction.x, 0f, direction.y);
                    Vector3 center = TileToWorld(tile, wallHeight * 0.5f) +
                                     faceDirection * (tileSize * 0.5f + industrialWallPanelThickness * 0.5f);
                    Vector3 scaledBoundsCenter = Vector3.Scale(source.Bounds.center, scale);
                    Vector3 translation = center - rotation * scaledBoundsCenter;
                    Matrix4x4 panelTransform = Matrix4x4.TRS(translation, rotation, scale) * source.MeshToRoot;
                    panelParts[sourceIndex].Add(new CombineInstance
                    {
                        mesh = source.Mesh,
                        transform = panelTransform
                    });
                }
            }
        }

        for (int sourceIndex = 0; sourceIndex < panelParts.Length; sourceIndex++)
        {
            if (panelParts[sourceIndex].Count == 0) continue;
            PrefabMeshSource source = industrialWallMeshSources[sourceIndex];
            Mesh wallMesh = CombineEnvironmentParts(panelParts[sourceIndex], "Industrial Wall Finish " + sourceIndex);
            GameObject wall = new GameObject("Industrial Wall Panel Finish " + sourceIndex);
            wall.transform.SetParent(runtimeMazeRoot.transform, false);
            wall.AddComponent<MeshFilter>().sharedMesh = wallMesh;
            wall.AddComponent<MeshRenderer>().sharedMaterial = GetUrpCompatibleMaterial(
                source.Material != null ? source.Material : wallMaterial);
        }
    }

    private void BuildRoof()
    {
        int gridWidth = walkableTiles.GetLength(0);
        int gridHeight = walkableTiles.GetLength(1);
        GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.name = "Industrial Service Ceiling";
        roof.transform.SetParent(runtimeMazeRoot.transform, false);
        roof.transform.localScale = new Vector3(gridWidth * tileSize, 0.4f, gridHeight * tileSize);
        roof.transform.localPosition = new Vector3(0f, wallHeight + 0.2f, 0f);

        Collider roofCollider = roof.GetComponent<Collider>();
        if (roofCollider != null)
        {
            roofCollider.enabled = false;
            Destroy(roofCollider);
        }

        ApplyMaterial(roof, roofMaterial);
        Renderer roofRenderer = roof.GetComponent<Renderer>();
        if (roofRenderer != null)
        {
            roofRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            roofRenderer.receiveShadows = true;
        }

        // The flat industrial roof uses the concrete texture. Keep the legacy ceiling helper
        // available for older scenes, but do not add its fantasy dungeon modules here.
    }

    private void BuildImportedCeilingTiles(float worldWidth, float worldDepth)
    {
        if (dungeonCeilingPrefab == null)
        {
            return;
        }

        Quaternion sourceRotation = dungeonCeilingPrefab.transform.localRotation;
        GameObject sample = Instantiate(dungeonCeilingPrefab, Vector3.zero, sourceRotation);
        Collider[] sampleColliders = sample.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < sampleColliders.Length; i++)
        {
            sampleColliders[i].enabled = false;
        }

        MeshFilter meshFilter = sample.GetComponentInChildren<MeshFilter>();
        MeshRenderer sourceRenderer = meshFilter != null ? meshFilter.GetComponent<MeshRenderer>() : null;
        if (meshFilter == null || meshFilter.sharedMesh == null || sourceRenderer == null)
        {
            Destroy(sample);
            return;
        }

        Mesh sourceMesh = meshFilter.sharedMesh;
        Matrix4x4 meshToRoot = sample.transform.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
        Bounds moduleBounds = TransformBounds(sourceMesh.bounds, meshToRoot);
        if (moduleBounds.size.x <= 0.1f || moduleBounds.size.z <= 0.1f)
        {
            Destroy(sample);
            return;
        }

        int columns = Mathf.CeilToInt(worldWidth / moduleBounds.size.x);
        int rows = Mathf.CeilToInt(worldDepth / moduleBounds.size.z);
        if (columns * rows > 700)
        {
            Debug.LogWarning("The imported ceiling module is too small to tile efficiently. The dark roof is still in place.", this);
            Destroy(sample);
            return;
        }

        Vector3 localBoundsCenter = moduleBounds.center;
        float stepX = worldWidth / columns;
        float stepZ = worldDepth / rows;
        float startX = -worldWidth * 0.5f + stepX * 0.5f;
        float startZ = -worldDepth * 0.5f + stepZ * 0.5f;
        float tileCenterY = wallHeight - 0.02f - moduleBounds.extents.y;
        List<CombineInstance> tiles = new List<CombineInstance>(columns * rows);
        for (int x = 0; x < columns; x++)
        {
            for (int z = 0; z < rows; z++)
            {
                Vector3 desiredCenter = new Vector3(startX + x * stepX, tileCenterY, startZ + z * stepZ);
                Vector3 translation = desiredCenter - sourceRotation * localBoundsCenter;
                Matrix4x4 tileTransform = Matrix4x4.TRS(translation, sourceRotation, Vector3.one) * meshToRoot;
                tiles.Add(new CombineInstance { mesh = sourceMesh, transform = tileTransform });
            }
        }

        GameObject ceiling = new GameObject("Imported Dungeon Ceiling Modules");
        ceiling.transform.SetParent(runtimeMazeRoot.transform, false);
        runtimeCeilingMesh = new Mesh { name = "Combined Dungeon Ceiling" };
        if (tiles.Count * sourceMesh.vertexCount > 65535)
        {
            runtimeCeilingMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }

        runtimeCeilingMesh.CombineMeshes(tiles.ToArray(), true, true);
        MeshFilter combinedFilter = ceiling.AddComponent<MeshFilter>();
        combinedFilter.sharedMesh = runtimeCeilingMesh;
        MeshRenderer combinedRenderer = ceiling.AddComponent<MeshRenderer>();
        Material sourceMaterial = sourceRenderer.sharedMaterial;
        combinedRenderer.sharedMaterial = GetUrpCompatibleMaterial(sourceMaterial);
        Destroy(sample);
    }

    private static Bounds TransformBounds(Bounds bounds, Matrix4x4 matrix)
    {
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        Vector3 firstCorner = matrix.MultiplyPoint3x4(new Vector3(min.x, min.y, min.z));
        Bounds transformed = new Bounds(firstCorner, Vector3.zero);
        for (int x = 0; x <= 1; x++)
        {
            for (int y = 0; y <= 1; y++)
            {
                for (int z = 0; z <= 1; z++)
                {
                    Vector3 corner = new Vector3(x == 0 ? min.x : max.x,
                        y == 0 ? min.y : max.y, z == 0 ? min.z : max.z);
                    transformed.Encapsulate(matrix.MultiplyPoint3x4(corner));
                }
            }
        }

        return transformed;
    }

    private void LoadPrefabMeshSources(GameObject[] prefabs, List<PrefabMeshSource> sources)
    {
        sources.Clear();
        if (prefabs == null) return;

        for (int i = 0; i < prefabs.Length; i++)
        {
            GameObject prefab = prefabs[i];
            if (prefab == null) continue;

            Quaternion sourceRotation = prefab.transform.localRotation;
            GameObject sample = Instantiate(prefab, Vector3.zero, sourceRotation);
            Collider[] colliders = sample.GetComponentsInChildren<Collider>(true);
            for (int colliderIndex = 0; colliderIndex < colliders.Length; colliderIndex++)
            {
                colliders[colliderIndex].enabled = false;
            }

            MeshFilter meshFilter = sample.GetComponentInChildren<MeshFilter>(true);
            MeshRenderer sourceRenderer = meshFilter != null
                ? meshFilter.GetComponent<MeshRenderer>()
                : null;
            if (meshFilter != null && meshFilter.sharedMesh != null && sourceRenderer != null)
            {
                Matrix4x4 meshToRoot = sample.transform.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
                Bounds bounds = TransformBounds(meshFilter.sharedMesh.bounds, meshToRoot);
                if (bounds.size.x > 0.01f && bounds.size.y > 0.01f && bounds.size.z > 0.01f)
                {
                    sources.Add(new PrefabMeshSource
                    {
                        Mesh = meshFilter.sharedMesh,
                        MeshToRoot = meshToRoot,
                        Bounds = bounds,
                        RootRotation = sourceRotation,
                        RootScale = prefab.transform.localScale,
                        Material = sourceRenderer.sharedMaterial
                    });
                }
            }

            Destroy(sample);
        }
    }

    private bool BuildImportedIndustrialFloorTiles(float worldWidth, float worldDepth)
    {
        if (industrialFloorMeshSources.Count == 0) return false;

        PrefabMeshSource firstSource = industrialFloorMeshSources[0];
        float firstWidth = firstSource.Bounds.size.x * Mathf.Max(Mathf.Abs(firstSource.RootScale.x), 0.01f);
        float firstDepth = firstSource.Bounds.size.z * Mathf.Max(Mathf.Abs(firstSource.RootScale.z), 0.01f);
        int columns = Mathf.CeilToInt(worldWidth / firstWidth);
        int rows = Mathf.CeilToInt(worldDepth / firstDepth);
        if (columns <= 0 || rows <= 0 || columns * rows > 700)
        {
            Debug.LogWarning("Industrial floor assets would create too many floor modules. The fallback floor remains visible.", this);
            return false;
        }

        float stepX = worldWidth / columns;
        float stepZ = worldDepth / rows;
        float startX = -worldWidth * 0.5f + stepX * 0.5f;
        float startZ = -worldDepth * 0.5f + stepZ * 0.5f;
        List<CombineInstance>[] floorParts = new List<CombineInstance>[industrialFloorMeshSources.Count];
        for (int i = 0; i < floorParts.Length; i++) floorParts[i] = new List<CombineInstance>();

        for (int x = 0; x < columns; x++)
        {
            for (int z = 0; z < rows; z++)
            {
                int sourceIndex = random.Next(industrialFloorMeshSources.Count);
                PrefabMeshSource source = industrialFloorMeshSources[sourceIndex];
                Vector3 absoluteRootScale = new Vector3(Mathf.Max(Mathf.Abs(source.RootScale.x), 0.01f),
                    Mathf.Max(Mathf.Abs(source.RootScale.y), 0.01f),
                    Mathf.Max(Mathf.Abs(source.RootScale.z), 0.01f));
                Vector3 effectiveBounds = Vector3.Scale(source.Bounds.size, absoluteRootScale);
                Vector3 fitScale = new Vector3(stepX / effectiveBounds.x, 1f / absoluteRootScale.y,
                    stepZ / effectiveBounds.z);
                Vector3 scale = Vector3.Scale(fitScale, source.RootScale);
                Vector3 desiredCenter = new Vector3(startX + x * stepX,
                    -effectiveBounds.y * 0.5f, startZ + z * stepZ);
                Vector3 scaledBoundsCenter = Vector3.Scale(source.Bounds.center, scale);
                Vector3 translation = desiredCenter - source.RootRotation * scaledBoundsCenter;
                Matrix4x4 tileTransform = Matrix4x4.TRS(translation, source.RootRotation, scale) * source.MeshToRoot;
                floorParts[sourceIndex].Add(new CombineInstance
                {
                    mesh = source.Mesh,
                    transform = tileTransform
                });
            }
        }

        for (int sourceIndex = 0; sourceIndex < floorParts.Length; sourceIndex++)
        {
            if (floorParts[sourceIndex].Count == 0) continue;
            PrefabMeshSource source = industrialFloorMeshSources[sourceIndex];
            Mesh floorMesh = CombineEnvironmentParts(floorParts[sourceIndex], "Industrial Floor Variation " + sourceIndex);
            GameObject floor = new GameObject("Industrial Floor Variation " + sourceIndex);
            floor.transform.SetParent(runtimeMazeRoot.transform, false);
            floor.AddComponent<MeshFilter>().sharedMesh = floorMesh;
            floor.AddComponent<MeshRenderer>().sharedMaterial = GetUrpCompatibleMaterial(
                source.Material != null ? source.Material : floorMaterial);
        }

        return true;
    }

    private void CacheIndustrialDecorationModels()
    {
        industrialDecorationModels.Clear();
        if (industrialModelLibraryPrefab == null || runtimeMazeRoot == null) return;

        UnityEngine.Object libraryAsset;
        try
        {
            libraryAsset = UnityEngine.Object.Instantiate(
                (UnityEngine.Object)industrialModelLibraryPrefab,
                runtimeMazeRoot.transform,
                false);
        }
        catch (InvalidCastException exception)
        {
            Debug.LogWarning("Industrial FBX root is not a cloneable GameObject. " +
                             "Using the Industrial wall and floor textures for the maze. " + exception.Message, this);
            return;
        }

        GameObject library = libraryAsset as GameObject;
        if (library == null)
        {
            if (libraryAsset != null) Destroy(libraryAsset);
            Debug.LogWarning("Industrial FBX root did not instantiate as a GameObject. " +
                             "Using the Industrial wall and floor textures for the maze.", this);
            return;
        }

        library.name = "Industrial Asset Library (hidden)";
        library.transform.localPosition = Vector3.down * 1000f;

        HashSet<string> requestedNames = new HashSet<string>(
            industrialDecorationModelNames ?? System.Array.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);
        HashSet<string> foundNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Transform[] modelParts = library.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < modelParts.Length; i++)
        {
            Transform part = modelParts[i];
            if (part == library.transform)
            {
                continue;
            }

            if (part.name == "Wall" || part.name == "Concrete_miniwall_long" || part.name == "Concrete_miniwall_short")
            {
                PrefabMeshSource wallSource = CreateIndustrialMeshSource(part);
                if (wallSource != null) industrialWallMeshSources.Add(wallSource);
            }

            if (part.name == "Alphalt_Floor")
            {
                PrefabMeshSource floorSource = CreateIndustrialMeshSource(part);
                if (floorSource != null) industrialFloorMeshSources.Add(floorSource);
            }

            if (requestedNames.Contains(part.name) && foundNames.Add(part.name))
            {
                industrialDecorationModels.Add(part.gameObject);
            }
        }

        library.SetActive(false);
        if (industrialDecorationModels.Count == 0)
        {
            Debug.LogWarning("No requested industrial models were found under IndustrialHorror_PS_like. Check the FBX hierarchy names.", this);
        }
    }

    private PrefabMeshSource CreateIndustrialMeshSource(Transform modelRoot)
    {
        MeshFilter meshFilter = modelRoot.GetComponentInChildren<MeshFilter>(true);
        MeshRenderer sourceRenderer = meshFilter != null ? meshFilter.GetComponent<MeshRenderer>() : null;
        if (meshFilter == null || meshFilter.sharedMesh == null || sourceRenderer == null)
        {
            return null;
        }

        Matrix4x4 meshToRoot = modelRoot.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
        Bounds bounds = TransformBounds(meshFilter.sharedMesh.bounds, meshToRoot);
        if (bounds.size.x <= 0.01f || bounds.size.y <= 0.01f || bounds.size.z <= 0.01f)
        {
            return null;
        }

        return new PrefabMeshSource
        {
            Mesh = meshFilter.sharedMesh,
            MeshToRoot = meshToRoot,
            Bounds = bounds,
            RootRotation = modelRoot.localRotation,
            RootScale = modelRoot.localScale,
            Material = sourceRenderer.sharedMaterial
        };
    }

    private void BuildRoomDecorations()
    {
        bool hasDungeonDecorations = roomDecorationPrefabs != null && roomDecorationPrefabs.Length > 0;
        bool hasIndustrialDecorations = industrialDecorationModels.Count > 0;
        if ((!hasDungeonDecorations && !hasIndustrialDecorations) || generatedRooms.Count == 0)
        {
            return;
        }

        HashSet<Vector2Int> solutionTiles = new HashSet<Vector2Int>(solutionPath);
        bool supplyCachePlaced = false;
        int firstSupplyCacheRoom = generatedRooms.Count / 2;
        for (int roomIndex = 0; roomIndex < generatedRooms.Count; roomIndex++)
        {
            RectInt room = generatedRooms[roomIndex];
            int decorationCount = random.Next(100) < 18 ? 0 : random.Next(1, 4);
            for (int i = 0; i < decorationCount; i++)
            {
                bool preferSupplyCache = !supplyCachePlaced && roomIndex >= firstSupplyCacheRoom && i == 0;
                bool useIndustrialModel = !preferSupplyCache && hasIndustrialDecorations &&
                                          (!hasDungeonDecorations || random.NextDouble() < industrialDecorationChance);
                GameObject prefab = preferSupplyCache && storageBoxPrefab != null
                    ? storageBoxPrefab
                    : useIndustrialModel
                        ? industrialDecorationModels[random.Next(industrialDecorationModels.Count)]
                        : hasDungeonDecorations
                            ? roomDecorationPrefabs[random.Next(roomDecorationPrefabs.Length)]
                            : industrialDecorationModels[random.Next(industrialDecorationModels.Count)];
                if (prefab == null)
                {
                    continue;
                }

                bool isSupplyCache = prefab == storageBoxPrefab && openedStorageBoxPrefab != null;
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    Vector2Int cell = SampleRoomEdgeCell(room);
                    Vector2Int tile = CellToTile(cell);
                    if (solutionTiles.Contains(tile) || occupiedDecorationTiles.Contains(tile))
                    {
                        continue;
                    }

                    Vector3 position = TileToWorld(tile, 0f);
                    Quaternion rotation = Quaternion.Euler(0f, random.Next(0, 4) * 90f, 0f);
                    GameObject decoration;
                    GameObject closedVisual = null;
                    GameObject openedVisual = null;
                    if (isSupplyCache)
                    {
                        decoration = new GameObject(prefab.name + " (Supply Cache)");
                        decoration.transform.SetParent(runtimeMazeRoot.transform, false);
                        decoration.transform.SetPositionAndRotation(position, rotation);

                        closedVisual = Instantiate(prefab, decoration.transform, false);
                        closedVisual.name = "Closed Supply Box";
                        openedVisual = Instantiate(openedStorageBoxPrefab, decoration.transform, false);
                        openedVisual.name = "Opened Supply Box";
                    }
                    else
                    {
                        decoration = Instantiate(prefab, position, rotation, runtimeMazeRoot.transform);
                        decoration.name = prefab.name + " (Room Decoration)";
                    }

                    Collider[] colliders = decoration.GetComponentsInChildren<Collider>(true);
                    for (int colliderIndex = 0; colliderIndex < colliders.Length; colliderIndex++)
                    {
                        colliders[colliderIndex].enabled = false;
                    }

                    PrepareImportedRenderersForUrp(decoration);
                    SetLayerRecursively(decoration.transform, ignoreRaycastLayer >= 0 ? ignoreRaycastLayer : 0);

                    if (isSupplyCache)
                    {
                        BoxCollider interactionTrigger = decoration.AddComponent<BoxCollider>();
                        interactionTrigger.isTrigger = true;
                        interactionTrigger.center = new Vector3(0f, 0.48f, 0f);
                        interactionTrigger.size = new Vector3(1.25f, 0.96f, 1.25f);

                        SupplyCrateInteractable supplyCrate = decoration.AddComponent<SupplyCrateInteractable>();
                        supplyCrate.Configure(closedVisual, openedVisual, interactionTrigger,
                            supplyCrateFlashlightRecharge);
                    }

                    if (!FitDecorationToRoomTile(decoration, position))
                    {
                        Destroy(decoration);
                        continue;
                    }

                    if (openedVisual != null)
                    {
                        openedVisual.SetActive(false);
                    }

                    occupiedDecorationTiles.Add(tile);
                    supplyCachePlaced |= isSupplyCache;
                    break;
                }
            }
        }
    }

    private Vector2Int SampleRoomEdgeCell(RectInt room)
    {
        bool chooseNorthSouthEdge = random.Next(2) == 0;
        int x = random.Next(room.xMin, room.xMax);
        int z = random.Next(room.yMin, room.yMax);

        if (chooseNorthSouthEdge)
        {
            z = random.Next(2) == 0 ? room.yMin : room.yMax - 1;
        }
        else
        {
            x = random.Next(2) == 0 ? room.xMin : room.xMax - 1;
        }

        return new Vector2Int(x, z);
    }

    private bool FitDecorationToRoomTile(GameObject decoration, Vector3 floorPosition)
    {
        if (!TryGetCombinedRendererBounds(decoration, out Bounds bounds) || bounds.size.y <= 0.001f)
        {
            return false;
        }

        float maximumFootprint = tileSize * 0.72f;
        float maximumHeight = wallHeight * 0.75f;
        float scaleFactor = Mathf.Min(1f,
            maximumFootprint / Mathf.Max(bounds.size.x, 0.001f));
        scaleFactor = Mathf.Min(scaleFactor,
            maximumFootprint / Mathf.Max(bounds.size.z, 0.001f));
        scaleFactor = Mathf.Min(scaleFactor,
            maximumHeight / Mathf.Max(bounds.size.y, 0.001f));

        if (scaleFactor < 0.999f)
        {
            decoration.transform.localScale *= scaleFactor;
            if (!TryGetCombinedRendererBounds(decoration, out bounds))
            {
                return false;
            }
        }

        Vector3 correction = new Vector3(
            floorPosition.x - bounds.center.x,
            floorPosition.y - bounds.min.y,
            floorPosition.z - bounds.center.z);
        decoration.transform.position += correction;
        return true;
    }

    private static bool TryGetCombinedRendererBounds(GameObject target, out Bounds bounds)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = default;
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return true;
    }

    private void BuildRoomFloorVariations()
    {
        if (generatedRooms.Count == 0 || (metalFloorRuntimeMaterial == null && concreteFloorRuntimeMaterial == null))
            return;

        for (int roomIndex = 0; roomIndex < generatedRooms.Count; roomIndex++)
        {
            if (random.Next(100) >= 65) continue;
            Material patchMaterial = random.Next(2) == 0
                ? (metalFloorRuntimeMaterial != null ? metalFloorRuntimeMaterial : concreteFloorRuntimeMaterial)
                : (concreteFloorRuntimeMaterial != null ? concreteFloorRuntimeMaterial : metalFloorRuntimeMaterial);
            RectInt room = generatedRooms[roomIndex];
            Vector2Int roomCenterCell = new Vector2Int(room.xMin + room.width / 2, room.yMin + room.height / 2);
            Vector3 center = TileToWorld(CellToTile(roomCenterCell), 0.018f);
            float width = Mathf.Max(tileSize, (room.width * 2f - 1f) * tileSize);
            float depth = Mathf.Max(tileSize, (room.height * 2f - 1f) * tileSize);

            GameObject patch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            patch.name = patchMaterial == metalFloorRuntimeMaterial ? "Worn Metal Floor Section" : "Worn Concrete Floor Section";
            patch.transform.SetParent(runtimeMazeRoot.transform, false);
            patch.transform.position = center;
            patch.transform.localScale = new Vector3(width, 0.036f, depth);
            ApplyMaterial(patch, patchMaterial);
            Collider patchCollider = patch.GetComponent<Collider>();
            if (patchCollider != null)
            {
                patchCollider.enabled = false;
                Destroy(patchCollider);
            }
            int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
            if (ignoreLayer >= 0) patch.layer = ignoreLayer;
        }
    }

    private void ConfigureDarkMazeLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        // Keep dark corners atmospheric while making the Industrial wall and floor textures readable.
        // A little cool fill keeps unlit maze surfaces visible after PSX color
        // quantization, while leaving the flashlight clearly brighter.
        RenderSettings.ambientLight = new Color(0.12f, 0.13f, 0.15f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.012f, 0.016f, 0.022f);
        RenderSettings.fogDensity = 0.006f;

        ConfigureRetroVolume();

        Light[] sceneLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < sceneLights.Length; i++)
        {
            if (sceneLights[i] != null && sceneLights[i].type == LightType.Directional)
            {
                sceneLights[i].enabled = false;
            }
        }

        CreateEnvironmentalLights();
    }

    /// <summary>Applies restrained retro grading to the existing URP global volume at runtime.</summary>
    private void ConfigureRetroVolume()
    {
        Volume volume = FindFirstObjectByType<Volume>();
        if (volume == null) return;

        VolumeProfile profile = volume.profile;
        if (profile == null) return;

        if (!profile.TryGet(out ColorAdjustments colorAdjustments))
            colorAdjustments = profile.Add<ColorAdjustments>(true);
        colorAdjustments.active = true;
        colorAdjustments.saturation.overrideState = true;
        colorAdjustments.saturation.value = retroSaturation;
        colorAdjustments.contrast.overrideState = true;
        colorAdjustments.contrast.value = retroContrast;

        if (!profile.TryGet(out FilmGrain filmGrain))
            filmGrain = profile.Add<FilmGrain>(true);
        filmGrain.active = retroFilmGrain > 0f;
        filmGrain.intensity.overrideState = true;
        filmGrain.intensity.value = retroFilmGrain;

        if (!profile.TryGet(out Vignette vignette))
            vignette = profile.Add<Vignette>(true);
        vignette.active = retroVignette > 0f;
        vignette.intensity.overrideState = true;
        vignette.intensity.value = retroVignette;
        vignette.smoothness.overrideState = true;
        vignette.smoothness.value = 0.62f;
        vignette.color.overrideState = true;
        vignette.color.value = new Color(0.025f, 0.018f, 0.018f, 1f);
    }

    private void CreateEnvironmentalLights()
    {
        if (solutionPath.Count < 4 || runtimeMazeRoot == null) return;
        int lightCount = Mathf.Min(5, Mathf.Max(2, solutionPath.Count / 12));
        for (int i = 0; i < lightCount; i++)
        {
            int pathIndex = i == 0
                ? Mathf.Clamp(solutionPath.Count / 28, 2, Mathf.Max(2, solutionPath.Count - 2))
                : Mathf.Clamp((i + 1) * solutionPath.Count / (lightCount + 1), 1, solutionPath.Count - 2);
            Vector3 position = TileToWorld(solutionPath[pathIndex], wallHeight - 0.45f);
            GameObject lightObject = new GameObject(i == lightCount - 1 ? "Emergency Red Light" : "Flickering Hall Light");
            lightObject.transform.SetParent(runtimeMazeRoot.transform, false);
            lightObject.transform.position = position;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = i == lightCount - 1
                ? new Color(0.72f, 0.12f, 0.09f)
                : new Color(0.72f, 0.62f, 0.43f);
            light.range = 9.5f;
            light.intensity = i == lightCount - 1 ? 1.05f : 0.9f;
            light.shadows = LightShadows.None;
            environmentalLights.Add(light);
        }

        nextEnvironmentalLightEvent = Time.time + UnityEngine.Random.Range(7f, 15f);
    }

    private void UpdateEnvironmentalLightFlicker()
    {
        if (flickeringLight != null)
        {
            if (Time.time >= flickeringLightEndTime)
            {
                flickeringLight.intensity = flickeringLightBaseIntensity;
                flickeringLight = null;
            }
            else if (Time.frameCount % 3 == 0)
            {
                flickeringLight.intensity = UnityEngine.Random.value < 0.22f
                    ? 0.03f
                    : flickeringLightBaseIntensity * UnityEngine.Random.Range(0.45f, 1.2f);
            }

            return;
        }

        if (environmentalLights.Count == 0 || Time.time < nextEnvironmentalLightEvent) return;
        flickeringLight = environmentalLights[UnityEngine.Random.Range(0, environmentalLights.Count)];
        if (flickeringLight == null) return;
        flickeringLightBaseIntensity = flickeringLight.intensity;
        flickeringLightEndTime = Time.time + UnityEngine.Random.Range(0.25f, 0.85f);
        nextEnvironmentalLightEvent = Time.time + UnityEngine.Random.Range(14f, 28f);
    }

    private void PlacePlayerAtStart()
    {
        Vector2Int startTile = CellToTile(Vector2Int.zero);
        Quaternion startRotation = Quaternion.identity;
        if (solutionPath.Count > 1)
        {
            Vector2Int direction = solutionPath[1] - solutionPath[0];
            startRotation = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y), Vector3.up);
        }

        Vector3 startPosition = TileToWorld(startTile, 0.1f);
        if (ignoreRaycastLayer >= 0)
        {
            SetLayerRecursively(playerTransform, ignoreRaycastLayer);
        }
        playerController.BeginNewRun(startPosition, startRotation);
    }

    private void CreateCheckpoint()
    {
        if (solutionPath.Count < 8)
        {
            return;
        }

        int index = Mathf.Clamp(Mathf.RoundToInt(solutionPath.Count * 0.55f), 3, solutionPath.Count - 2);
        Vector2Int tile = solutionPath[index];
        Vector3 position = TileToWorld(tile, 0.1f);

        GameObject checkpointObject = new GameObject("Random Maze Checkpoint");
        checkpointObject.transform.SetParent(runtimeMazeRoot.transform, false);
        checkpointObject.transform.position = position;
        BoxCollider trigger = checkpointObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1f, 0f);
        trigger.size = new Vector3(1.5f, 2f, 1.5f);
        Checkpoint checkpoint = checkpointObject.AddComponent<Checkpoint>();

        GameObject respawnPoint = new GameObject("Respawn Point");
        respawnPoint.transform.SetParent(checkpointObject.transform, false);
        respawnPoint.transform.position = position;
        if (index + 1 < solutionPath.Count)
        {
            Vector2Int direction = solutionPath[index + 1] - tile;
            respawnPoint.transform.rotation = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y));
        }

        checkpoint.Configure("Checkpoint", respawnPoint.transform, (float)index / solutionPath.Count);
        CreateMarker(checkpointObject.transform, "Checkpoint Marker", new Vector3(0f, 0.45f, 0f),
            new Vector3(0.45f, 0.45f, 0.45f));
    }

    private void CreateExit()
    {
        if (solutionPath.Count == 0)
        {
            return;
        }

        Vector3 position = TileToWorld(solutionPath[solutionPath.Count - 1], 0f);
        GameObject exitObject = new GameObject("Random Maze Exit");
        exitObject.transform.SetParent(runtimeMazeRoot.transform, false);
        exitObject.transform.position = position;
        BoxCollider trigger = exitObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1f, 0f);
        trigger.size = new Vector3(1.5f, 2f, 1.5f);
        exitObject.AddComponent<LevelExit>();
        CreateMarker(exitObject.transform, "Exit Marker", new Vector3(0f, 0.8f, 0f),
            new Vector3(0.7f, 0.8f, 0.7f));
    }

    private void SpawnOrbs()
    {
        if (openTiles.Count == 0 || runtimeMazeRoot == null)
        {
            return;
        }

        int targetCount = Mathf.Clamp(orbCount, 1, 12);
        HashSet<Vector2Int> selectedTiles = new HashSet<Vector2Int>();
        Vector3 startPosition = TileToWorld(CellToTile(Vector2Int.zero), 0f);
        Vector3 exitPosition = TileToWorld(ExitTile, 0f);
        for (int orbIndex = 0; orbIndex < targetCount; orbIndex++)
        {
            Vector2Int selectedTile = Vector2Int.zero;
            bool foundTile = false;
            for (int attempt = 0; attempt < 120; attempt++)
            {
                Vector2Int candidate = openTiles[random.Next(openTiles.Count)];
                if (selectedTiles.Contains(candidate) || occupiedDecorationTiles.Contains(candidate))
                {
                    continue;
                }

                Vector3 candidatePosition = TileToWorld(candidate, 0f);
                if (Vector3.Distance(candidatePosition, startPosition) < 12f ||
                    Vector3.Distance(candidatePosition, exitPosition) < 7f)
                {
                    continue;
                }

                bool tooCloseToAnotherOrb = false;
                foreach (Vector2Int otherTile in selectedTiles)
                {
                    if (Vector2Int.Distance(candidate, otherTile) < 5f)
                    {
                        tooCloseToAnotherOrb = true;
                        break;
                    }
                }

                if (!tooCloseToAnotherOrb)
                {
                    selectedTile = candidate;
                    foundTile = true;
                    break;
                }
            }

            if (!foundTile)
            {
                for (int attempt = 0; attempt < openTiles.Count; attempt++)
                {
                    Vector2Int candidate = openTiles[(orbIndex + attempt) % openTiles.Count];
                    if (!selectedTiles.Contains(candidate) && !occupiedDecorationTiles.Contains(candidate))
                    {
                        selectedTile = candidate;
                        foundTile = true;
                        break;
                    }
                }
            }

            if (!foundTile)
            {
                break;
            }

            selectedTiles.Add(selectedTile);
            GameObject orbObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orbObject.name = "Signal Orb " + (orbIndex + 1);
            orbObject.transform.SetParent(runtimeMazeRoot.transform, false);
            orbObject.transform.position = TileToWorld(selectedTile, 0.78f);
            orbObject.transform.localScale = Vector3.one * 0.55f;
            Renderer orbRenderer = orbObject.GetComponent<Renderer>();
            if (orbRenderer != null)
            {
                orbRenderer.sharedMaterial = orbMaterial;
            }

            Light orbGlow = orbObject.AddComponent<Light>();
            orbGlow.type = LightType.Point;
            orbGlow.color = new Color(0.04f, 0.62f, 1f);
            orbGlow.intensity = 3.2f;
            orbGlow.range = 4.5f;
            orbGlow.shadows = LightShadows.None;

            SphereCollider orbCollider = orbObject.GetComponent<SphereCollider>();
            orbCollider.isTrigger = true;
            OrbCollectible orb = orbObject.AddComponent<OrbCollectible>();
            orb.Configure(this);
            spawnedOrbs.Add(orb);
        }

        OrbCountChanged?.Invoke(collectedOrbCount, spawnedOrbs.Count);
    }

    /// <summary>Places rechargeable flash cells along the solution route, away from the start and exit.</summary>
    private void SpawnEmergencyFlashCells()
    {
        if (runtimeMazeRoot == null || solutionPath.Count < 5 || orbMaterial == null) return;

        int count = Mathf.Clamp(emergencyFlashCellCount, 0, 4);
        HashSet<Vector2Int> reservedTiles = new HashSet<Vector2Int>();
        Vector3 startPosition = TileToWorld(CellToTile(Vector2Int.zero), 0f);
        Vector3 exitPosition = TileToWorld(ExitTile, 0f);

        for (int cellIndex = 0; cellIndex < count; cellIndex++)
        {
            Vector2Int selectedTile = Vector2Int.zero;
            bool foundTile = false;
            int firstRouteIndex = 2;
            int lastRouteIndex = solutionPath.Count - 3;

            for (int attempt = 0; attempt < 120; attempt++)
            {
                int routeIndex = random.Next(firstRouteIndex, lastRouteIndex + 1);
                Vector2Int candidate = solutionPath[routeIndex];
                Vector3 candidatePosition = TileToWorld(candidate, 0f);
                if (reservedTiles.Contains(candidate) || occupiedDecorationTiles.Contains(candidate) ||
                    Vector3.Distance(candidatePosition, startPosition) < 8f ||
                    Vector3.Distance(candidatePosition, exitPosition) < 6f ||
                    IsTooCloseToOrb(candidatePosition))
                {
                    continue;
                }

                selectedTile = candidate;
                foundTile = true;
                break;
            }

            if (!foundTile)
            {
                for (int attempt = 0; attempt < openTiles.Count; attempt++)
                {
                    Vector2Int candidate = openTiles[random.Next(openTiles.Count)];
                    Vector3 candidatePosition = TileToWorld(candidate, 0f);
                    if (reservedTiles.Contains(candidate) || occupiedDecorationTiles.Contains(candidate) ||
                        Vector3.Distance(candidatePosition, startPosition) < 8f ||
                        Vector3.Distance(candidatePosition, exitPosition) < 6f ||
                        IsTooCloseToOrb(candidatePosition))
                    {
                        continue;
                    }

                    selectedTile = candidate;
                    foundTile = true;
                    break;
                }
            }

            if (!foundTile) break;
            reservedTiles.Add(selectedTile);

            GameObject cellObject = new GameObject("Emergency Flash Cell");
            cellObject.transform.SetParent(runtimeMazeRoot.transform, false);
            cellObject.transform.position = TileToWorld(selectedTile, 0.48f);
            cellObject.transform.rotation = Quaternion.Euler(0f, random.Next(0, 360), 0f);
            SphereCollider pickupCollider = cellObject.AddComponent<SphereCollider>();
            pickupCollider.isTrigger = true;
            pickupCollider.radius = 0.8f;
            cellObject.AddComponent<EmergencyFlashCell>().Configure(chargesPerEmergencyFlashCell);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Glowing Cell Body";
            body.transform.SetParent(cellObject.transform, false);
            body.transform.localScale = new Vector3(0.34f, 0.48f, 0.34f);
            Collider bodyCollider = body.GetComponent<Collider>();
            if (bodyCollider != null) bodyCollider.enabled = false;

            Renderer cellRenderer = body.GetComponent<Renderer>();
            if (cellRenderer != null)
            {
                cellRenderer.sharedMaterial = orbMaterial;
                MaterialPropertyBlock cellProperties = new MaterialPropertyBlock();
                Color cellColor = new Color(1f, 0.43f, 0.12f);
                cellProperties.SetColor("_BaseColor", cellColor);
                cellProperties.SetColor("_Color", cellColor);
                cellProperties.SetColor("_EmissionColor", cellColor * 2.8f);
                cellRenderer.SetPropertyBlock(cellProperties);
            }

            Light glow = cellObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.38f, 0.1f);
            glow.intensity = 1.8f;
            glow.range = 3.2f;
            glow.shadows = LightShadows.None;
        }
    }

    /// <summary>Dims ambient maze fill only when both camera light sources are off.</summary>
    private void UpdateAmbientLightingForCameraEquipment()
    {
        if (playerVisibility == null && playerController != null)
            playerVisibility = playerController.GetComponent<PlayerVisibility>();

        bool cameraLightActive = playerVisibility != null &&
            (playerVisibility.FlashlightIsOn || playerVisibility.NightVisionIsOn);
        float targetAmbient = cameraLightActive
            ? 1f
            : Mathf.Clamp01(ambientMultiplierWithBothLightsOff);
        RenderSettings.ambientIntensity = Mathf.MoveTowards(RenderSettings.ambientIntensity,
            targetAmbient, Time.deltaTime * ambientTransitionSpeed);
    }

    private bool IsTooCloseToOrb(Vector3 position)
    {
        float minimumDistanceSquared = tileSize * tileSize * 4f;
        for (int i = 0; i < spawnedOrbs.Count; i++)
        {
            OrbCollectible orb = spawnedOrbs[i];
            if (orb != null && (orb.transform.position - position).sqrMagnitude < minimumDistanceSquared)
                return true;
        }

        return false;
    }

    /// <summary>Called by an orb when the player touches it.</summary>
    public void CollectOrb(OrbCollectible orb)
    {
        if (orb == null || !orb.TryMarkCollected())
        {
            return;
        }

        collectedOrbCount = Mathf.Min(collectedOrbCount + 1, spawnedOrbs.Count);
        playerController?.GetComponent<PlayerVisibility>()?.RechargeFlashlight(flashlightChargePerOrb);
        OrbCountChanged?.Invoke(collectedOrbCount, spawnedOrbs.Count);
        OrbCollected?.Invoke(orb);
        Destroy(orb.gameObject);
    }

    public bool IsWalkableTile(int x, int z)
    {
        return walkableTiles != null && x >= 0 && x < GridWidth && z >= 0 && z < GridHeight &&
               walkableTiles[x, z];
    }

    public Vector2Int WorldToMazeTile(Vector3 worldPosition)
    {
        if (walkableTiles == null)
        {
            return Vector2Int.zero;
        }

        float centerX = GridWidth * 0.5f;
        float centerZ = GridHeight * 0.5f;
        int x = Mathf.RoundToInt(worldPosition.x / tileSize + centerX - 0.5f);
        int z = Mathf.RoundToInt(worldPosition.z / tileSize + centerZ - 0.5f);
        return new Vector2Int(Mathf.Clamp(x, 0, GridWidth - 1), Mathf.Clamp(z, 0, GridHeight - 1));
    }

    private void BuildRuntimeNavMesh()
    {
        Physics.SyncTransforms();
        navMeshSurface = FindFirstObjectByType<NavMeshSurface>();
        if (navMeshSurface == null)
        {
            GameObject navigationObject = new GameObject("Runtime Monster Navigation");
            navMeshSurface = navigationObject.AddComponent<NavMeshSurface>();
        }

        navMeshSurface.collectObjects = CollectObjects.All;
        navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        navMeshSurface.layerMask = ignoreRaycastLayer >= 0
            ? ~(1 << ignoreRaycastLayer)
            : Physics.DefaultRaycastLayers;
        navMeshSurface.BuildNavMesh();
    }

    private void SpawnInitialMedusa()
    {
        int pathIndex = Mathf.Clamp(Mathf.RoundToInt(solutionPath.Count * 0.25f), 5,
            Mathf.Max(5, solutionPath.Count - 2));
        Vector3 respawnPosition = playerController != null
            ? playerController.RespawnPosition
            : playerTransform.position;
        for (int i = pathIndex; i < solutionPath.Count - 1; i++)
        {
            Vector3 candidatePosition = TileToWorld(solutionPath[i], 1f);
            if (Vector3.Distance(respawnPosition, candidatePosition) >= monsterSpawnMinimumRespawnDistance)
            {
                pathIndex = i;
                break;
            }
        }

        Vector3 position = TileToWorld(solutionPath[pathIndex], 1f);
        SpawnMonster<Medusa>("Medusa", position, new Color(0.64f, 0.7f, 0.76f));
    }

    private void SpawnDueMonsterWave()
    {
        if (gameManager == null || nextMonsterWave >= 3) return;

        float arrivalTime = gameManager.MonsterSpawnIntervalSeconds * (nextMonsterWave + 1);
        if (elapsedSeconds < arrivalTime) return;

        if (nextMonsterWave == 0)
        {
            SpawnMonsterNearPlayer<ShyGhost>("Shy Ghost", new Color(0.55f, 0.85f, 0.9f));
        }
        else if (nextMonsterWave == 1)
        {
            SpawnMonsterNearPlayer<AttentionSeeker>("Attention Seeker", new Color(0.86f, 0.66f, 0.35f));
        }
        else
        {
            SpawnMonsterNearPlayer<WeepingAngel>("Weeping Angel", new Color(0.72f, 0.76f, 0.84f));
        }

        StartNextDifficultyTier();
    }

    private void StartNextDifficultyTier()
    {
        nextMonsterWave++;
        difficultyTier++;
        for (int i = 0; i < spawnedMonsters.Count; i++)
        {
            if (spawnedMonsters[i] != null)
            {
                spawnedMonsters[i].SetDifficultyTier(difficultyTier,
                    gameManager != null ? gameManager.CurrentDifficulty : GameManager.DifficultyLevel.Medium);
            }
        }
    }

    private void SpawnMonsterNearPlayer<T>(string monsterName, Color color) where T : Monster
    {
        Vector3 playerPosition = playerTransform.position;
        Vector2Int selectedTile = solutionPath.Count > 0 ? solutionPath[solutionPath.Count / 2] : CellToTile(Vector2Int.zero);
        Vector3 respawnPosition = playerController != null
            ? playerController.RespawnPosition
            : playerPosition;
        float closestPreferredDistance = float.PositiveInfinity;
        float safestFallbackScore = -1f;
        Vector2Int safestFallbackTile = selectedTile;

        for (int i = 0; i < openTiles.Count; i++)
        {
            Vector2Int candidate = openTiles[i];
            if (occupiedDecorationTiles.Contains(candidate))
            {
                continue;
            }

            Vector3 candidatePosition = TileToWorld(candidate, 1f);
            float playerDistance = Vector3.Distance(playerPosition, candidatePosition);
            float respawnDistance = Vector3.Distance(respawnPosition, candidatePosition);
            if (respawnDistance < monsterSpawnMinimumRespawnDistance)
            {
                continue;
            }

            float fallbackScore = Mathf.Min(playerDistance, respawnDistance);
            if (fallbackScore > safestFallbackScore)
            {
                safestFallbackScore = fallbackScore;
                safestFallbackTile = candidate;
            }

            if (playerDistance >= monsterSpawnMinimumPlayerDistance &&
                playerDistance <= monsterSpawnMaximumPlayerDistance)
            {
                float preferredDistance = Mathf.Abs(playerDistance -
                    (monsterSpawnMinimumPlayerDistance + monsterSpawnMaximumPlayerDistance) * 0.5f);
                if (preferredDistance < closestPreferredDistance)
                {
                    selectedTile = candidate;
                    closestPreferredDistance = preferredDistance;
                }
            }
        }

        if (closestPreferredDistance == float.PositiveInfinity && safestFallbackScore >= 0f)
        {
            selectedTile = safestFallbackTile;
        }

        SpawnMonster<T>(monsterName, TileToWorld(selectedTile, 1f), color);
    }

    private T SpawnMonster<T>(string monsterName, Vector3 position, Color color) where T : Monster
    {
        GameObject visualPrefab = GetMonsterVisualPrefab<T>();
        GameObject monsterObject;
        if (visualPrefab == null)
        {
            monsterObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            ApplyMonsterColor(monsterObject.GetComponent<Renderer>(), color);
        }
        else
        {
            monsterObject = new GameObject(monsterName);
            CapsuleCollider bodyCollider = monsterObject.AddComponent<CapsuleCollider>();
            bodyCollider.radius = 0.42f;
            bodyCollider.height = 2.2f;
            bodyCollider.center = new Vector3(0f, 0.1f, 0f);
        }

        monsterObject.name = monsterName;
        monsterObject.layer = ignoreRaycastLayer >= 0 ? ignoreRaycastLayer : 0;
        monsterObject.transform.SetParent(runtimeMazeRoot.transform, true);
        monsterObject.transform.position = position;

        T monster = monsterObject.AddComponent<T>();
        monster.SetDifficultyTier(difficultyTier,
            gameManager != null ? gameManager.CurrentDifficulty : GameManager.DifficultyLevel.Medium);
        if (visualPrefab != null)
        {
            GameObject visual = Instantiate(visualPrefab, monsterObject.transform, false);
            visual.name = visualPrefab.name + " Visual";
            ConfigureImportedMonsterVisual(visual, monsterObject.transform);
        }
        else
        {
            BuildMonsterVisualDetails(monster);
        }

        spawnedMonsters.Add(monster);
        MonsterIntroduced?.Invoke(monsterName);
        return monster;
    }

    private GameObject GetMonsterVisualPrefab<T>() where T : Monster
    {
        if (typeof(T) == typeof(Medusa)) return medusaVisualPrefab;
        if (typeof(T) == typeof(ShyGhost)) return shyGhostVisualPrefab;
        if (typeof(T) == typeof(AttentionSeeker)) return attentionSeekerVisualPrefab;
        if (typeof(T) == typeof(WeepingAngel)) return weepingAngelVisualPrefab;
        return null;
    }

    private void ConfigureImportedMonsterVisual(GameObject visual, Transform monsterRoot)
    {
        Collider[] colliders = visual.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = false;
        }

        Animator[] animators = visual.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            animators[i].applyRootMotion = false;
            if (animators[i].runtimeAnimatorController != null)
            {
                animators[i].Rebind();
                animators[i].Update(0f);
                if (monsterRoot.GetComponent<Medusa>() != null)
                {
                    int idleState = Animator.StringToHash("Base Layer.Demon|Idle1");
                    if (animators[i].HasState(0, idleState))
                    {
                        animators[i].Play(idleState, 0, 0f);
                        animators[i].Update(0f);
                    }
                }
            }
        }

        HideWeaponMeshes(visual.transform);
        Physics.SyncTransforms();
        PrepareImportedRenderersForUrp(visual);

        if (TryGetCombinedRendererBounds(visual, out Bounds bounds) && bounds.size.y > 0.01f)
        {
            float fitScale = importedMonsterHeight / bounds.size.y;
            visual.transform.localScale *= fitScale;
            if (TryGetCombinedRendererBounds(visual, out bounds))
            {
                Collider bodyCollider = monsterRoot.GetComponent<Collider>();
                Vector3 bodyCenter = bodyCollider != null ? bodyCollider.bounds.center : monsterRoot.position;
                float floorY = bodyCollider != null ? bodyCollider.bounds.min.y : monsterRoot.position.y - 1f;
                Vector3 alignmentOffset = new Vector3(
                    bodyCenter.x - bounds.center.x,
                    floorY - bounds.min.y,
                    bodyCenter.z - bounds.center.z);
                visual.transform.position += alignmentOffset;
            }
        }

        if (ignoreRaycastLayer >= 0)
        {
            SetLayerRecursively(visual.transform, ignoreRaycastLayer);
        }
    }

    private static void HideWeaponMeshes(Transform parent)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            string lowerName = child.name.ToLowerInvariant();
            if (lowerName.Contains("weapon") || lowerName.Contains("sword") || lowerName.Contains("axe") ||
                lowerName.Contains("blade") || lowerName.Contains("knife"))
            {
                child.gameObject.SetActive(false);
                continue;
            }

            HideWeaponMeshes(child);
        }
    }

    private void BuildMonsterVisualDetails(Monster monster)
    {
        if (monster is Medusa)
        {
            Color serpentColor = new Color(0.18f, 0.32f, 0.25f);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72f;
                float radians = angle * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(radians) * 0.3f, 0.72f,
                    Mathf.Sin(radians) * 0.3f);
                AddMonsterDetail(monster.transform, "Medusa Serpent " + (i + 1), PrimitiveType.Capsule,
                    offset, new Vector3(0.16f, 0.48f, 0.16f),
                    Quaternion.Euler(Mathf.Sin(radians) * 24f, angle, Mathf.Cos(radians) * 24f), serpentColor);
            }

            AddMonsterFace(monster.transform, new Color(1f, 0.18f, 0.12f), new Color(0.12f, 0.025f, 0.02f));
        }
        else if (monster is ShyGhost)
        {
            AddMonsterDetail(monster.transform, "Ghost Left Arm", PrimitiveType.Capsule,
                new Vector3(-0.42f, 0.05f, 0.05f), new Vector3(0.2f, 0.42f, 0.2f),
                Quaternion.Euler(0f, 0f, -38f), new Color(0.58f, 0.88f, 0.92f));
            AddMonsterDetail(monster.transform, "Ghost Right Arm", PrimitiveType.Capsule,
                new Vector3(0.42f, 0.05f, 0.05f), new Vector3(0.2f, 0.42f, 0.2f),
                Quaternion.Euler(0f, 0f, 38f), new Color(0.58f, 0.88f, 0.92f));
            AddMonsterFace(monster.transform, new Color(0.93f, 0.99f, 1f), new Color(0.035f, 0.11f, 0.16f));
        }
        else if (monster is AttentionSeeker)
        {
            AddMonsterDetail(monster.transform, "Attention Seeker Eye", PrimitiveType.Sphere,
                new Vector3(0f, 0.12f, 0.47f), new Vector3(0.48f, 0.38f, 0.24f),
                Quaternion.identity, new Color(1f, 0.82f, 0.34f));
            AddMonsterDetail(monster.transform, "Attention Seeker Pupil", PrimitiveType.Sphere,
                new Vector3(0f, 0.12f, 0.69f), new Vector3(0.14f, 0.25f, 0.08f),
                Quaternion.identity, new Color(0.12f, 0.055f, 0.02f));
        }
        else if (monster is WeepingAngel)
        {
            Color wingColor = new Color(0.48f, 0.54f, 0.65f);
            AddMonsterDetail(monster.transform, "Angel Left Wing", PrimitiveType.Capsule,
                new Vector3(-0.48f, 0.42f, -0.04f), new Vector3(0.3f, 0.9f, 0.16f),
                Quaternion.Euler(0f, 0f, -34f), wingColor);
            AddMonsterDetail(monster.transform, "Angel Right Wing", PrimitiveType.Capsule,
                new Vector3(0.48f, 0.42f, -0.04f), new Vector3(0.3f, 0.9f, 0.16f),
                Quaternion.Euler(0f, 0f, 34f), wingColor);
            AddMonsterFace(monster.transform, new Color(0.8f, 0.87f, 0.96f), new Color(0.08f, 0.1f, 0.16f));
        }
    }

    private void AddMonsterFace(Transform parent, Color eyeColor, Color pupilColor)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 eyePosition = new Vector3(side * 0.17f, 0.32f, 0.46f);
            AddMonsterDetail(parent, "Monster Eye", PrimitiveType.Sphere, eyePosition,
                new Vector3(0.16f, 0.2f, 0.1f), Quaternion.identity, eyeColor);
            AddMonsterDetail(parent, "Monster Pupil", PrimitiveType.Sphere,
                eyePosition + new Vector3(0f, 0f, 0.06f), new Vector3(0.055f, 0.12f, 0.05f),
                Quaternion.identity, pupilColor);
        }
    }

    private void AddMonsterDetail(
        Transform parent,
        string detailName,
        PrimitiveType primitive,
        Vector3 localPosition,
        Vector3 localScale,
        Quaternion localRotation,
        Color color)
    {
        GameObject detail = GameObject.CreatePrimitive(primitive);
        detail.name = detailName;
        detail.transform.SetParent(parent, false);
        detail.transform.localPosition = localPosition;
        detail.transform.localScale = localScale;
        detail.transform.localRotation = localRotation;

        Collider detailCollider = detail.GetComponent<Collider>();
        if (detailCollider != null)
        {
            Destroy(detailCollider);
        }

        ApplyMonsterColor(detail.GetComponent<Renderer>(), color);
        if (ignoreRaycastLayer >= 0)
        {
            detail.layer = ignoreRaycastLayer;
        }
    }

    private Vector3 TileToWorld(Vector2Int tile, float y)
    {
        float centerX = walkableTiles.GetLength(0) * 0.5f;
        float centerZ = walkableTiles.GetLength(1) * 0.5f;
        return new Vector3((tile.x - centerX) * tileSize + tileSize * 0.5f, y,
            (tile.y - centerZ) * tileSize + tileSize * 0.5f);
    }

    private void CreateMarker(Transform parent, string markerName, Vector3 localPosition, Vector3 scale)
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = markerName;
        marker.transform.SetParent(parent, false);
        marker.transform.localPosition = localPosition;
        marker.transform.localScale = scale;
        Collider markerCollider = marker.GetComponent<Collider>();
        if (markerCollider != null)
        {
            markerCollider.enabled = false;
            Destroy(markerCollider);
        }

        ApplyMaterial(marker, markerMaterial);
    }

    private void EnsureMaterials()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            return;
        }

        wallMaterial = CreateIndustrialRuntimeMaterial(shader, industrialWallTexture, industrialWallNormal,
            new Color(0.32f, 0.3f, 0.27f), "Industrial Wall Material");
        int variationCount = wallVariationMaterials != null ? wallVariationMaterials.Length : 0;
        runtimeWallMaterials = new Material[variationCount + 1];
        runtimeWallMaterials[0] = wallMaterial;
        for (int i = 0; i < variationCount; i++)
        {
            if (wallVariationMaterials[i] == null) continue;
            runtimeWallMaterials[i + 1] = CreateImportedRuntimeMaterial(shader, wallVariationMaterials[i],
                new Color(0.12f, 0.095f, 0.09f));
            runtimeVisualMaterials.Add(runtimeWallMaterials[i + 1]);
        }
        floorMaterial = CreateIndustrialRuntimeMaterial(shader, industrialFloorTexture, industrialFloorNormal,
            new Color(0.38f, 0.38f, 0.34f), "Industrial Asphalt Material");
        metalFloorRuntimeMaterial = CreateIndustrialRuntimeMaterial(shader, industrialWallTexture,
            industrialWallNormal, new Color(0.44f, 0.41f, 0.34f), "Worn Industrial Metal Material");
        concreteFloorRuntimeMaterial = CreateIndustrialRuntimeMaterial(shader, industrialConcreteTexture,
            industrialConcreteNormal, new Color(0.3f, 0.29f, 0.26f), "Industrial Concrete Material");
        runtimeVisualMaterials.Add(metalFloorRuntimeMaterial);
        runtimeVisualMaterials.Add(concreteFloorRuntimeMaterial);
        roofMaterial = CreateIndustrialRuntimeMaterial(shader,
            industrialConcreteTexture != null ? industrialConcreteTexture : industrialWallTexture,
            industrialConcreteNormal != null ? industrialConcreteNormal : industrialWallNormal,
            new Color(0.075f, 0.08f, 0.075f), "Industrial Ceiling Material");
        markerMaterial = CreateMaterial(shader, new Color(0.3f, 0.72f, 0.63f));
        monsterMaterial = CreateMaterial(shader, Color.white);
        orbMaterial = CreateMaterial(shader, new Color(0.12f, 0.76f, 1f));
        orbMaterial.EnableKeyword("_EMISSION");
        if (orbMaterial.HasProperty("_EmissionColor"))
        {
            orbMaterial.SetColor("_EmissionColor", new Color(0.02f, 0.45f, 1f) * 3.2f);
        }
    }

    private Material CreateIndustrialRuntimeMaterial(Shader shader, Texture2D baseTexture,
        Texture2D normalTexture, Color tint, string materialName)
    {
        Material material = CreateMaterial(shader, tint);
        material.name = materialName;
        if (baseTexture != null && material.HasProperty("_BaseMap"))
        {
            material.SetTexture("_BaseMap", baseTexture);
            material.SetTextureScale("_BaseMap", Vector2.one);
        }

        if (normalTexture != null && material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normalTexture);
            material.EnableKeyword("_NORMALMAP");
        }

        material.SetFloat("_Smoothness", 0.12f);
        return material;
    }

    private Material CreateImportedRuntimeMaterial(Shader shader, Material source, Color fallbackColor)
    {
        Material material = CreateMaterial(shader, fallbackColor);
        if (source == null)
        {
            return material;
        }

        Color sourceColor = source.HasProperty("_BaseColor")
            ? source.GetColor("_BaseColor")
            : source.HasProperty("_Color")
                ? source.GetColor("_Color")
                : Color.white;
        material.SetColor("_BaseColor", sourceColor);

        string sourceBaseMap = source.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
        if (source.HasProperty(sourceBaseMap))
        {
            material.SetTexture("_BaseMap", source.GetTexture(sourceBaseMap));
            material.SetTextureScale("_BaseMap", source.GetTextureScale(sourceBaseMap));
            material.SetTextureOffset("_BaseMap", source.GetTextureOffset(sourceBaseMap));
        }

        CopyImportedTexture(source, material, "_BumpMap");
        Texture metallicMap = CopyImportedTexture(source, material, "_MetallicGlossMap");
        CopyImportedTexture(source, material, "_OcclusionMap");
        Texture emissionMap = CopyImportedTexture(source, material, "_EmissionMap");

        if (metallicMap != null)
        {
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }

        if (source.HasProperty("_EmissionColor") && material.HasProperty("_EmissionColor"))
        {
            Color emissionColor = source.GetColor("_EmissionColor");
            material.SetColor("_EmissionColor", emissionColor);
            if (emissionMap != null || emissionColor.maxColorComponent > 0.001f)
            {
                material.EnableKeyword("_EMISSION");
            }
        }

        if (source.HasProperty("_Glossiness"))
        {
            material.SetFloat("_Smoothness", source.GetFloat("_Glossiness"));
        }

        if (source.HasProperty("_Metallic"))
        {
            material.SetFloat("_Metallic", source.GetFloat("_Metallic"));
        }

        return material;
    }

    private static Texture CopyImportedTexture(Material source, Material destination, string propertyName)
    {
        if (!source.HasProperty(propertyName) || !destination.HasProperty(propertyName))
        {
            return null;
        }

        Texture texture = source.GetTexture(propertyName);
        destination.SetTexture(propertyName, texture);
        destination.SetTextureScale(propertyName, source.GetTextureScale(propertyName));
        destination.SetTextureOffset(propertyName, source.GetTextureOffset(propertyName));
        if (propertyName == "_BumpMap" && texture != null)
        {
            destination.EnableKeyword("_NORMALMAP");
        }

        return texture;
    }

    private void PrepareImportedRenderersForUrp(GameObject importedObject)
    {
        if (importedObject == null)
        {
            return;
        }

        Shader urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLitShader == null)
        {
            return;
        }

        Renderer[] renderers = importedObject.GetComponentsInChildren<Renderer>(true);
        for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
        {
            Material[] sourceMaterials = renderers[rendererIndex].sharedMaterials;
            Material[] runtimeMaterials = null;
            for (int materialIndex = 0; materialIndex < sourceMaterials.Length; materialIndex++)
            {
                Material source = sourceMaterials[materialIndex];
                if (source == null || IsUrpCompatibleMaterial(source))
                {
                    continue;
                }

                if (runtimeMaterials == null)
                {
                    runtimeMaterials = (Material[])sourceMaterials.Clone();
                }

                runtimeMaterials[materialIndex] = GetUrpCompatibleMaterial(source);
            }

            if (runtimeMaterials != null)
            {
                renderers[rendererIndex].sharedMaterials = runtimeMaterials;
            }
        }
    }

    private Material GetUrpCompatibleMaterial(Material source)
    {
        if (source == null || IsUrpCompatibleMaterial(source))
        {
            return source;
        }

        // This pack's zombie body uses a Built-In Shader Graph. Its authored URP fallback
        // uses the same model's baked albedo and normal maps instead of a blank conversion.
        if (string.Equals(source.name, "M_Zombie_Mutant", StringComparison.Ordinal) &&
            zombieMutantUrpMaterial != null)
        {
            return zombieMutantUrpMaterial;
        }

        if (convertedMaterialCache.TryGetValue(source, out Material cachedMaterial))
        {
            return cachedMaterial;
        }

        Shader urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLitShader == null)
        {
            return source;
        }

        Material converted = CreateImportedRuntimeMaterial(urpLitShader, source, Color.white);
        converted.name = source.name + " (Runtime URP)";
        convertedMaterialCache.Add(source, converted);
        runtimeVisualMaterials.Add(converted);
        return converted;
    }

    private static bool IsUrpCompatibleMaterial(Material material)
    {
        if (material == null || material.shader == null)
        {
            return false;
        }

        // Shader Graph names alone do not identify their target pipeline. Built-In graphs
        // have to be converted just like Standard shaders when rendering through URP.
        return material.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal) ||
               string.Equals(material.GetTag("RenderPipeline", false, string.Empty),
                   "UniversalPipeline", StringComparison.Ordinal);
    }

    private static Material CreateMaterial(Shader shader, Color color)
    {
        Material material = new Material(shader)
        {
            name = "Runtime Maze Material",
            color = color
        };
        return material;
    }

    private void ApplyMonsterColor(Renderer renderer, Color color)
    {
        if (renderer == null || monsterMaterial == null)
        {
            return;
        }

        renderer.sharedMaterial = monsterMaterial;
        monsterPropertyBlock.Clear();
        monsterPropertyBlock.SetColor("_BaseColor", color);
        monsterPropertyBlock.SetColor("_Color", color);
        renderer.SetPropertyBlock(monsterPropertyBlock);
    }

    private static void ApplyMaterial(GameObject target, Material material)
    {
        if (material == null)
        {
            return;
        }

        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }
    }

    private static void SetLayerRecursively(Transform target, int layer)
    {
        target.gameObject.layer = layer;
        for (int i = 0; i < target.childCount; i++)
        {
            SetLayerRecursively(target.GetChild(i), layer);
        }
    }

    private static void DestroyRuntimeMaterial(Material material)
    {
        if (material != null)
        {
            Destroy(material);
        }
    }
}
