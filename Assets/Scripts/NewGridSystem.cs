using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class NewGridSystem : MonoBehaviour
{
    public GameObject objectToPlace;
    public float gridSize = 1f;
    public int gridWidth = 20;
    public int gridHeight = 20;
    public Vector2Int spawnCell = new Vector2Int(0, 0);
    public Vector2Int goalCell = new Vector2Int(19, 19);
    public LayerMask groundMask = ~0;   // set to your ground layer in the Inspector

    [Header("Visualization")]
    public bool showGizmos = true;
    public bool showCostHeatmap = true;
    public bool showDistanceLabels = true;
    public int maxVisualCost = 10;      // Cost value that maps to the strongest heat color

    private GameObject ghostObject;
    private GameObject previewModel;
    private LineRenderer facingArrow;
    private Material arrowMaterial;
    private Renderer[] previewRenderers;
    private Color[] previewColors;
    private MaterialPropertyBlock previewProperties;
    private TowerType? previewType;
    private bool previewIsTank;
    private GridData grid;
    private byte[,] terrain;
    private GameObject terrainRoot;
    private Material hillMaterial, mountainMaterial;
    private Material hillTopMaterial;
    private readonly List<Mesh> terrainMeshes = new List<Mesh>();
    public FlowField flowField;
    private Vector2Int hoveredCell;
    private bool hasValidHover;
    private int placementRotation;
    private readonly HashSet<Vector2Int> wireCells = new HashSet<Vector2Int>();
    private readonly Dictionary<Vector2Int, BarbedWire> wires = new Dictionary<Vector2Int, BarbedWire>();
    private readonly Dictionary<Vector2Int, StructureHealth> structures = new Dictionary<Vector2Int, StructureHealth>();
    public int StructureRevision { get; private set; }
    private readonly Dictionary<Vector2Int, Airfield> airshipReservations = new Dictionary<Vector2Int, Airfield>();
    private readonly Dictionary<Vector2Int, TankUnit> tankReservations = new Dictionary<Vector2Int, TankUnit>();
    public string PlacementStatus { get; private set; } = "Move over the battlefield to place a tower.";

    private void Start()
    {
        grid = new GridData(gridWidth, gridHeight);
        terrain = new byte[gridWidth, gridHeight];
        flowField = new FlowField(grid);
        GenerateTerrain();
        flowField.Rebuild(goalCell);
        CreateGhostObject();
    }

    private void Update()
    {
        if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.WavePaused))
        {
            if (ghostObject != null) ghostObject.SetActive(false);
            if (facingArrow != null) facingArrow.gameObject.SetActive(false);
            return;
        }
        if ((GameManager.Instance == null || !GameManager.Instance.IsEditingBuildingName) && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            placementRotation = (placementRotation + 1) % 4;
        UpdateGhostPosition();

        Vector2 mouse = Mouse.current.position.ReadValue();
        bool overHud = GameManager.Instance != null && GameManager.Instance.IsPointerOverBuildPanel(mouse);
        if (hasValidHover && !overHud && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (GameManager.Instance != null && GameManager.Instance.SelectingArtilleryTarget) GameManager.Instance.SetArtilleryTarget(hoveredCell);
            else if (GameManager.Instance != null && GameManager.Instance.SelectingAirshipDestination) GameManager.Instance.SetAirshipDestination(hoveredCell);
            else if (GameManager.Instance != null && GameManager.Instance.SelectingTankDestination) GameManager.Instance.SetTankDestination(hoveredCell);
            else if (GameManager.Instance != null && GameManager.Instance.RemovalMode) RemoveAtHoveredCell();
            else PlaceObject();
        }
    }

    Vector2Int WorldToCell(Vector3 p) =>
        new Vector2Int(Mathf.RoundToInt(p.x / gridSize), Mathf.RoundToInt(p.z / gridSize));

    public Vector3 CellToWorld(Vector2Int c) =>
        new Vector3(c.x * gridSize, 0f, c.y * gridSize);

    public bool IsInBounds(Vector2Int cell) => grid != null && grid.InBounds(cell);

    private Vector2Int FootprintSize(TowerType type) => type == TowerType.Airfield ? new Vector2Int(3, 3) : type == TowerType.Armory ? new Vector2Int(4, 4) :
        type == TowerType.Medic || type == TowerType.RecruitmentCenter || type == TowerType.EngineeringStation || type == TowerType.SupplyCenter || type == TowerType.ResearchLab ? new Vector2Int(2, 2) : Vector2Int.one;

    private Vector2Int RotatedFootprint(TowerType type) {
        Vector2Int size = FootprintSize(type);
        return placementRotation % 2 == 0 ? size : new Vector2Int(size.y, size.x);
    }

    private int FootprintMin(int size) => -(size - 1) / 2;

    private Vector3 FootprintCenter(Vector2Int anchor, Vector2Int size) =>
        CellToWorld(anchor) + new Vector3((size.x % 2 == 0 ? 0.5f : 0f) * gridSize, TerrainHeight(anchor), (size.y % 2 == 0 ? 0.5f : 0f) * gridSize);

    private float TerrainHeight(Vector2Int cell) => terrain != null && grid.InBounds(cell) && terrain[cell.x, cell.y] == 1 ? 1.2f : 0f;
    public Vector3 TankCellToWorld(Vector2Int cell) => CellToWorld(cell) + Vector3.up * TerrainHeight(cell);
    public Vector3 TargetCellToWorld(Vector2Int cell) => CellToWorld(cell) + Vector3.up * (terrain[cell.x, cell.y] == 2 ? 3f : TerrainHeight(cell));
    private bool HillEdge(Vector2Int cell)
    {
        if (!grid.InBounds(cell) || terrain[cell.x, cell.y] != 1) return false;
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        foreach (Vector2Int dir in dirs)
        {
            Vector2Int neighbor = cell + dir;
            if (grid.InBounds(neighbor) && terrain[neighbor.x, neighbor.y] == 0) return true;
        }
        return false;
    }
    private bool RequiresHillEdge(TowerType type) => type == TowerType.Rifle || type == TowerType.Sniper || type == TowerType.MachineGun || type == TowerType.Flamethrower || type == TowerType.Tank;

    private void GenerateTerrain()
    {
        GameObject root = terrainRoot = new GameObject("Generated terrain");
        Shader terrainShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material hill = hillMaterial = new Material(terrainShader);
        Material mountain = mountainMaterial = new Material(terrainShader);
        hillTopMaterial = new Material(terrainShader);
        hill.color = new Color(0.34f, 0.22f, 0.20f);
        hillTopMaterial.color = new Color(0.57f, 0.40f, 0.30f);
        mountain.color = new Color(0.25f, 0.27f, 0.36f);
        if (hill.HasProperty("_Smoothness")) { hill.SetFloat("_Smoothness", 0.06f); hillTopMaterial.SetFloat("_Smoothness", 0.04f); mountain.SetFloat("_Smoothness", 0.12f); }
        int patches = Mathf.Max(3, gridWidth * gridHeight / 65);
        for (int i = 0; i < patches * 5; i++)
        {
            if (root.transform.childCount >= patches) break;
            int width = Random.Range(2, 5), height = Random.Range(2, 5);
            int x0 = Random.Range(0, Mathf.Max(1, gridWidth - width + 1));
            int y0 = Random.Range(0, Mathf.Max(1, gridHeight - height + 1));
            byte kind = (byte)(Random.value < 0.6f ? 1 : 2);
            bool valid = true;
            for (int x = x0; x < x0 + width && valid; x++)
                for (int y = y0; y < y0 + height; y++)
                {
                    Vector2Int c = new Vector2Int(x, y);
                    if (!grid.InBounds(c) || terrain[x, y] != 0 || (c - spawnCell).sqrMagnitude <= 4 || (c - goalCell).sqrMagnitude <= 4) { valid = false; break; }
                }
            if (!valid) continue;
            for (int x = x0; x < x0 + width; x++) for (int y = y0; y < y0 + height; y++) grid.SetCell(new Vector2Int(x, y), CellType.Blocked);
            flowField.Rebuild(goalCell);
            for (int x = 0; x < gridWidth && valid; x++) for (int y = 0; y < gridHeight; y++)
                if (!grid.IsBlocked(new Vector2Int(x, y)) && !flowField.IsReachable(new Vector2Int(x, y))) { valid = false; break; }
            if (!valid)
            {
                for (int x = x0; x < x0 + width; x++) for (int y = y0; y < y0 + height; y++) grid.SetCell(new Vector2Int(x, y), CellType.Empty);
                continue;
            }
            for (int x = x0; x < x0 + width; x++) for (int y = y0; y < y0 + height; y++) terrain[x, y] = kind;
            float elevation = kind == 1 ? 1.2f : 3f;
            GameObject feature = GameObject.CreatePrimitive(PrimitiveType.Cube);
            feature.name = kind == 1 ? "Hill" : "Mountain";
            feature.transform.SetParent(root.transform, false);
            feature.transform.position = new Vector3((x0 + (width - 1) * .5f) * gridSize, elevation * .5f, (y0 + (height - 1) * .5f) * gridSize);
            feature.transform.localScale = new Vector3(width * gridSize, elevation, height * gridSize);
            Mesh mesh = MakeTerrainFeatureMesh(kind == 1);
            terrainMeshes.Add(mesh);
            feature.GetComponent<MeshFilter>().sharedMesh = mesh;
            feature.GetComponent<Renderer>().sharedMaterials = kind == 1 ? new[] { hill, hillTopMaterial } : new[] { mountain, mountain };
        }
    }

    // Separate vertices per triangle give the cliffs and peaks a low-poly, faceted finish.
    private static Mesh MakeTerrainFeatureMesh(bool isHill)
    {
        var vertices = new List<Vector3>();
        var sides = new List<int>();
        var top = new List<int>();
        void Triangle(Vector3 a, Vector3 b, Vector3 c, List<int> indices)
        {
            int first = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
        }
        Vector3[,] surface = new Vector3[3, 3];
        for (int x = 0; x < 3; x++) for (int z = 0; z < 3; z++)
        {
            bool center = x == 1 && z == 1;
            bool corner = x != 1 && z != 1;
            float y = isHill ? .5f : center ? .5f : corner ? -.22f : Random.Range(-.12f, .22f);
            surface[x, z] = new Vector3((x - 1) * .5f, y, (z - 1) * .5f);
        }
        for (int x = 0; x < 2; x++) for (int z = 0; z < 2; z++)
        {
            Triangle(surface[x, z], surface[x, z + 1], surface[x + 1, z], top);
            Triangle(surface[x + 1, z], surface[x, z + 1], surface[x + 1, z + 1], top);
        }
        Vector3[] edge = { surface[0, 0], surface[1, 0], surface[2, 0], surface[2, 1], surface[2, 2], surface[1, 2], surface[0, 2], surface[0, 1] };
        for (int i = 0; i < edge.Length; i++)
        {
            Vector3 a = edge[i], b = edge[(i + 1) % edge.Length];
            Vector3 bottomA = new Vector3(a.x, -.5f, a.z), bottomB = new Vector3(b.x, -.5f, b.z);
            Triangle(a, b, bottomA, sides);
            Triangle(b, bottomB, bottomA, sides);
        }
        Mesh mesh = new Mesh { name = isHill ? "Flat-topped alien mesa" : "Faceted alien mountain" };
        mesh.SetVertices(vertices);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(sides, 0);
        mesh.SetTriangles(top, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private bool CanPlaceFootprint(Vector2Int center, Vector2Int size, TowerType type)
    {
        if (!grid.InBounds(center) || (terrain[center.x, center.y] == 1 && RequiresHillEdge(type) && !HillEdge(center))) return false;
        int minX = FootprintMin(size.x), maxX = minX + size.x - 1;
        int minY = FootprintMin(size.y), maxY = minY + size.y - 1;
        for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                Vector2Int cell = center + new Vector2Int(x, y);
                if (!grid.InBounds(cell) || terrain[cell.x, cell.y] == 2 || terrain[cell.x, cell.y] != terrain[center.x, center.y] || structures.ContainsKey(cell) || (grid.IsBlocked(cell) && terrain[cell.x, cell.y] == 0) || wireCells.Contains(cell) || tankReservations.ContainsKey(cell) || cell == spawnCell || cell == goalCell)
                    return false;
            }
        foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            if (enemy.CurrentHealth <= 0f) continue;
            Vector2Int occupied = WorldToCell(enemy.transform.position) - center;
            if (occupied.x >= minX && occupied.x <= maxX && occupied.y >= minY && occupied.y <= maxY) return false;
        }
        return true;
    }

    // Check the proposed footprint and pending tank destinations without changing the live flow field.
    private bool RouteRemains(Vector2Int center, Vector2Int size, TowerType type, TankUnit owner = null)
    {
        var proposed = new HashSet<Vector2Int>();
        if (type != TowerType.BarbedWire)
        {
            int minX = FootprintMin(size.x), minY = FootprintMin(size.y);
            for (int x = minX; x < minX + size.x; x++)
                for (int y = minY; y < minY + size.y; y++)
                    proposed.Add(center + new Vector2Int(x, y));
        }
        bool Blocked(Vector2Int c) => grid.IsBlocked(c) || proposed.Contains(c) || (tankReservations.TryGetValue(c, out TankUnit reservedOwner) && reservedOwner != owner);
        if (Blocked(goalCell) || Blocked(spawnCell)) return false;
        var visited = new HashSet<Vector2Int> { goalCell };
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(goalCell);
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            if (current == spawnCell) return true;
            foreach (Vector2Int dir in dirs)
            {
                Vector2Int next = current + dir;
                if (!grid.InBounds(next) || Blocked(next) || !visited.Add(next)) continue;
                queue.Enqueue(next);
            }
        }
        return false;
    }

    void UpdateGhostPosition()
    {
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());

        hasValidHover = false;
        if (!Physics.Raycast(ray, out RaycastHit hit, 1000f, groundMask))
        {
            ghostObject.SetActive(false);
            facingArrow.gameObject.SetActive(false);
            PlacementStatus = "Move over the battlefield to place a tower.";
            return;
        }

        Vector2Int cell = WorldToCell(hit.point);
        if (!grid.InBounds(cell))
        {
            ghostObject.SetActive(false);
            facingArrow.gameObject.SetActive(false);
            PlacementStatus = "Outside the battlefield grid.";
            return;
        }

        hoveredCell = cell;
        hasValidHover = true;
        if (GameManager.Instance != null && GameManager.Instance.SelectingArtilleryTarget)
        {
            ghostObject.SetActive(false);
            facingArrow.gameObject.SetActive(false);
            PlacementStatus = "Select an artillery target cell within the range circle.";
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.SelectingAirshipDestination)
        {
            EnsurePreview(TowerType.Airfield, true);
            ghostObject.SetActive(true);
            ghostObject.transform.position = CellToWorld(cell);
            ghostObject.transform.rotation = Quaternion.identity;
            ghostObject.transform.localScale = Vector3.one;
            facingArrow.gameObject.SetActive(false);
            bool free = IsAirshipCellFree(cell, GameManager.Instance.PendingAirship);
            SetGhostColor(free ? Color.white : Color.red);
            PlacementStatus = free ? "Airship destination: airspace clear." : "Airspace occupied by another airship.";
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.SelectingTankDestination)
        {
            EnsurePreview(TowerType.Tank, true);
            ghostObject.SetActive(true);
            ghostObject.transform.position = TankCellToWorld(cell);
            ghostObject.transform.rotation = Quaternion.identity;
            ghostObject.transform.localScale = Vector3.one;
            facingArrow.gameObject.SetActive(false);
            bool free = IsTankDestinationValid(cell, GameManager.Instance.PendingTank);
            SetGhostColor(free ? new Color(1f, 1f, 1f, 0.5f) : Color.red);
            PlacementStatus = free ? "Tank destination: cell clear; route checked on click." : "Tank destination blocked or would close the route to HQ.";
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.RemovalMode)
        {
            ghostObject.SetActive(false);
            facingArrow.gameObject.SetActive(false);
            PlacementStatus = "Remove mode: click a structure to remove it.";
            return;
        }
        ghostObject.SetActive(true);
        TowerType selected = GameManager.Instance != null ? GameManager.Instance.SelectedTowerType : TowerType.Rifle;
        EnsurePreview(selected, false);
        Vector2Int size = RotatedFootprint(selected);
        Vector2Int localSize = FootprintSize(selected);
        ghostObject.transform.position = FootprintCenter(cell, size);
        ghostObject.transform.rotation = Quaternion.Euler(0f, placementRotation * 90f, 0f);
        bool isAirfield = selected == TowerType.Airfield;
        ghostObject.transform.localScale = localSize != Vector2Int.one ? new Vector3(localSize.x * gridSize, 1f, localSize.y * gridSize) : Vector3.one;
        bool invalidFootprint = !CanPlaceFootprint(cell, size, selected);
        bool closesRoute = !invalidFootprint && !RouteRemains(cell, size, selected);
        bool blocked = invalidFootprint || closesRoute;
        bool isBarricade = GameManager.Instance != null && GameManager.Instance.SelectedTowerType == TowerType.Barricade;
        PlacementStatus = blocked
            ? closesRoute ? "Red: placement would block the last route to HQ." : "Red: blocked or invalid terrain. Some towers require a hill edge."
            : isBarricade
                ? "Orange: valid barricade. Enemies will reroute around it."
                : isAirfield ? "White: valid 3 x 3 launch pad." : size.x == 2 ? "White: valid 2 x 2 station. R rotates." : "White: valid placement. R rotates.";
        SetGhostColor(blocked ? Color.red : isBarricade ? new Color(0.8f, 0.35f, 0.08f, 0.55f) : new Color(1f, 1f, 1f, 0.5f));
        ShowFacingArrow(ghostObject.transform.position, ghostObject.transform.forward, localSize.y * gridSize, blocked);
    }

    void PlaceObject()
    {
        Vector2Int cell = hoveredCell;
        if (GameManager.Instance == null) return;
        TowerType selectedType = GameManager.Instance.SelectedTowerType;
        Vector2Int footprintSize = RotatedFootprint(selectedType);
        Vector2Int localSize = FootprintSize(selectedType);
        Quaternion rotation = Quaternion.Euler(0f, placementRotation * 90f, 0f);
        if (!CanPlaceFootprint(cell, footprintSize, selectedType))
        {
            GameManager.Instance.ShowHint("Footprint is blocked or outside the grid.");
            return;
        }
        if (!RouteRemains(cell, footprintSize, selectedType))
        {
            GameManager.Instance.ShowHint("Cannot block the last route from spawn to HQ.");
            return;
        }
        if (!GameManager.Instance.HasCapacity(selectedType))
        {
            GameManager.Instance.ShowHint("Capacity reached. Build the appropriate capacity center.");
            return;
        }
        int purchaseCost = GameManager.Instance.SelectedTowerCost;
        if (!GameManager.Instance.TrySpend(purchaseCost))
        {
            GameManager.Instance?.ShowHint("Not enough supplies.");
            return;
        }

        if (GameManager.Instance.SelectedTowerType == TowerType.BarbedWire)
        {
            wireCells.Add(cell);
            GameObject wire = new GameObject("Plasma Fence");
            wire.transform.position = CellToWorld(cell) + Vector3.up * TerrainHeight(cell);
            wire.transform.rotation = rotation;
            BarbedWire wireComponent = wire.AddComponent<BarbedWire>();
            wireComponent.Initialize(this, cell, purchaseCost, GameManager.Instance.WaveActive);
            wires[cell] = wireComponent;
            GameManager.Instance.RegisterPlaced(selectedType);
            GameSoundEmitter.PlayOn(wire, "Structure Deploy");
            GameManager.Instance.ShowHint("Wire slows enemies crossing nearby.");
            return;
        }

        bool isBarricade = GameManager.Instance.SelectedTowerType == TowerType.Barricade;

        // Any blocking placement rebuilds the shared flow field. Every enemy reads
        // the new direction map on its next update, so it immediately reroutes.
        if (isBarricade)
        {
            GameObject barricade = CreateBarricadeVisual(cell);
            barricade.transform.rotation = rotation;
            RegisterStructure(barricade, cell, 100f + GameManager.Instance.ResearchDefenseBonus, false, selectedType, footprintSize, purchaseCost);
            GameSoundEmitter.PlayOn(barricade, "Structure Deploy");
            GameManager.Instance.ShowHint("Barricade deployed. Enemy paths updated.");
        }
        else
        {
            GameObject tower = Instantiate(objectToPlace, FootprintCenter(cell, footprintSize), rotation);
            if (localSize != Vector2Int.one)
                tower.transform.localScale = new Vector3(localSize.x * gridSize, 1f, localSize.y * gridSize);
            RegisterStructure(tower, cell, 100f + purchaseCost, true, selectedType, footprintSize, purchaseCost);
            Tower placedTower = tower.AddComponent<Tower>();
            placedTower.Configure(GameManager.Instance.SelectedTowerType);
            GameSoundEmitter.PlayOn(tower, "Structure Deploy");
            if (selectedType == TowerType.Airfield) GameManager.Instance.SelectAirfield(tower.GetComponent<Airfield>());
            if (selectedType == TowerType.Armory) GameManager.Instance.SelectArmory(tower.GetComponent<Armory>());
        }
        flowField.Rebuild(goalCell);
        GameManager.Instance.RegisterPlaced(selectedType);
    }

    public void ReleaseWireCell(Vector2Int cell)
    {
        wires.Remove(cell);
        if (wireCells.Remove(cell) && GameManager.Instance != null)
            GameManager.Instance.RegisterRemoved(TowerType.BarbedWire);
    }

    private void RemoveAtHoveredCell()
    {
        if (structures.TryGetValue(hoveredCell, out StructureHealth structure) && structure != null) structure.RemoveByPlayer();
        else if (wires.TryGetValue(hoveredCell, out BarbedWire wire) && wire != null) wire.RemoveByPlayer();
        else GameManager.Instance.ShowHint("No structure at that location.");
    }

    private void RegisterStructure(GameObject obj, Vector2Int cell, float hp, bool repairable, TowerType type, Vector2Int size, int purchaseCost)
    {
        StructureHealth structure = obj.AddComponent<StructureHealth>();
        structure.Initialize(this, cell, hp, repairable, type, size, purchaseCost, GameManager.Instance.WaveActive);
        int minX = FootprintMin(size.x), minY = FootprintMin(size.y);
        for (int x = minX; x < minX + size.x; x++)
            for (int y = minY; y < minY + size.y; y++)
            {
                Vector2Int occupied = cell + new Vector2Int(x, y);
                structures[occupied] = structure;
                grid.SetCell(occupied, type == TowerType.Barricade ? CellType.Barricade : CellType.Tower);
            }
        StructureRevision++;
    }

    public void RemoveStructure(Vector2Int cell, StructureHealth structure)
    {
        if (!structures.TryGetValue(cell, out StructureHealth current) || current != structure) return;
        Vector2Int size = structure.FootprintSize;
        int minX = FootprintMin(size.x), minY = FootprintMin(size.y);
        for (int x = minX; x < minX + size.x; x++)
            for (int y = minY; y < minY + size.y; y++)
            {
                Vector2Int occupied = cell + new Vector2Int(x, y);
                if (structures.TryGetValue(occupied, out StructureHealth existing) && existing == structure)
                {
                    structures.Remove(occupied);
                    grid.SetCell(occupied, terrain[occupied.x, occupied.y] == 0 ? CellType.Empty : CellType.Blocked);
                }
            }
        if (GameManager.Instance != null) GameManager.Instance.RegisterRemoved(structure.Type);
        StructureRevision++;
        flowField.Rebuild(goalCell);
    }

    public Vector2Int WorldCell(Vector3 position) => WorldToCell(position);

    public bool IsAirshipCellFree(Vector2Int cell, Airfield owner) => grid != null && grid.InBounds(cell) && (!airshipReservations.TryGetValue(cell, out Airfield occupant) || occupant == null || occupant == owner);
    public bool ReserveAirshipCell(Vector2Int cell, Airfield owner) { if (owner == null || !IsAirshipCellFree(cell, owner)) return false; airshipReservations[cell] = owner; return true; }
    public void ReleaseAirshipCell(Vector2Int cell, Airfield owner) { if (airshipReservations.TryGetValue(cell, out Airfield occupant) && occupant == owner) airshipReservations.Remove(cell); }

    public bool IsTankCellFree(Vector2Int cell, TankUnit owner = null) => grid.InBounds(cell) && (!grid.IsBlocked(cell) || (HillEdge(cell) && !structures.ContainsKey(cell))) && !wireCells.Contains(cell) && (!tankReservations.TryGetValue(cell, out TankUnit occupant) || occupant == owner) && cell != spawnCell && cell != goalCell;
    public bool IsTankDestinationValid(Vector2Int cell, TankUnit owner = null) => IsTankCellFree(cell, owner) && RouteRemains(cell, Vector2Int.one, TowerType.Tank, owner);
    public bool ReserveTankCell(Vector2Int cell, TankUnit tank) { if (tank == null || !IsTankDestinationValid(cell, tank)) return false; tankReservations[cell] = tank; return true; }
    public void ReleaseTankCell(Vector2Int cell, TankUnit tank) { if (tankReservations.TryGetValue(cell, out TankUnit owner) && owner == tank) tankReservations.Remove(cell); }

    public List<Vector2Int> TankPath(Vector2Int start, Vector2Int goal, bool allowBlockedStart = false, TankUnit owner = null)
    {
        if (!IsTankCellFree(goal, owner)) return null;
        var queue = new Queue<Vector2Int>();
        var parent = new Dictionary<Vector2Int, Vector2Int>();
        queue.Enqueue(goal); parent[goal] = goal;
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            if (current == start) break;
            foreach (Vector2Int dir in dirs)
            {
                Vector2Int next = current + dir;
                if (parent.ContainsKey(next) || (!IsTankCellFree(next, owner) && !(allowBlockedStart && next == start))) continue;
                parent[next] = current; queue.Enqueue(next);
            }
        }
        if (!parent.ContainsKey(start)) return null;
        var result = new List<Vector2Int>();
        Vector2Int cursor = start;
        while (cursor != goal) { cursor = parent[cursor]; result.Add(cursor); }
        return result;
    }

    public bool DeployTank(Vector2Int cell, StructureHealth health, TankUnit tank)
    {
        if (!tankReservations.TryGetValue(cell, out TankUnit owner) || owner != tank || (grid.IsBlocked(cell) && !HillEdge(cell)) || structures.ContainsKey(cell) || wireCells.Contains(cell)) return false;
        structures[cell] = health;
        grid.SetCell(cell, CellType.Tower);
        StructureRevision++;
        flowField.Rebuild(goalCell);
        return true;
    }

    public void UndeployTank(Vector2Int cell, StructureHealth health)
    {
        if (!structures.TryGetValue(cell, out StructureHealth existing) || existing != health) return;
        structures.Remove(cell);
        grid.SetCell(cell, terrain[cell.x, cell.y] == 0 ? CellType.Empty : CellType.Blocked);
        StructureRevision++;
        flowField.Rebuild(goalCell);
    }

    public StructureHealth FindBlockingStructure(Vector2Int start, out Vector2Int approach, bool excludeHilltops = false)
    {
        approach = start;
        if (!grid.InBounds(start)) return null;
        var queue = new Queue<Vector2Int>();
        var visited = new HashSet<Vector2Int> { start };
        var firstStep = new Dictionary<Vector2Int, Vector2Int>();
        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;
                if (!grid.InBounds(next)) continue;
                if (structures.TryGetValue(next, out StructureHealth structure) && structure != null && (!excludeHilltops || terrain[next.x, next.y] != 1))
                {
                    approach = current == start ? start : firstStep[current];
                    return structure;
                }
                if (grid.IsBlocked(next) || !visited.Add(next)) continue;
                firstStep[next] = current == start ? next : firstStep[current];
                queue.Enqueue(next);
            }
        }
        return null;
    }

    public StructureHealth FindClosestTower(Vector2Int start)
    {
        StructureHealth closest = null;
        int bestDistance = int.MaxValue;
        foreach (KeyValuePair<Vector2Int, StructureHealth> entry in structures)
        {
            StructureHealth structure = entry.Value;
            if (structure == null || structure.CurrentHealth <= 0f || structure.Type == TowerType.Barricade) continue;
            if (terrain[entry.Key.x, entry.Key.y] == 1) continue;
            if (FindStructureApproach(start, structure, false, out _) == null) continue;
            int distance = (entry.Key - start).sqrMagnitude;
            if (distance >= bestDistance) continue;
            closest = structure;
            bestDistance = distance;
        }
        return closest;
    }

    // Search traversable cells for an approach to the requested tower or nearest barricade.
    public StructureHealth FindStructureApproach(Vector2Int start, StructureHealth target, bool barricadeOnly, out Vector2Int approach)
    {
        approach = start;
        if (!grid.InBounds(start)) return null;
        var queue = new Queue<Vector2Int>();
        var visited = new HashSet<Vector2Int> { start };
        var firstStep = new Dictionary<Vector2Int, Vector2Int>();
        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;
                if (!grid.InBounds(next)) continue;
                if (terrain[next.x, next.y] != 1 && structures.TryGetValue(next, out StructureHealth structure) && structure != null && structure.CurrentHealth > 0f &&
                    (barricadeOnly ? structure.Type == TowerType.Barricade : structure == target))
                {
                    approach = current == start ? start : firstStep[current];
                    return structure;
                }
                if (grid.IsBlocked(next) || !visited.Add(next)) continue;
                firstStep[next] = current == start ? next : firstStep[current];
                queue.Enqueue(next);
            }
        }
        return null;
    }

    private GameObject CreateBarricadeVisual(Vector2Int cell)
    {
        GameObject barricade = new GameObject("Barricade");
        barricade.transform.position = CellToWorld(cell) + Vector3.up * TerrainHeight(cell);

        barricade.AddComponent<FieldDefenseVisual>().BuildBarricade();
        return barricade;
    }

    void CreateGhostObject()
    {
        ghostObject = new GameObject("Structure placement preview");
        previewProperties = new MaterialPropertyBlock();
        GameObject arrow = new GameObject("Placement facing arrow");
        facingArrow = arrow.AddComponent<LineRenderer>();
        facingArrow.useWorldSpace = true;
        facingArrow.positionCount = 5;
        facingArrow.startWidth = 0.08f;
        facingArrow.endWidth = 0.08f;
        arrowMaterial = new Material(Shader.Find("Sprites/Default"));
        facingArrow.sharedMaterial = arrowMaterial;
        arrow.SetActive(false);
    }

    void SetGhostColor(Color color)
    {
        if (previewRenderers == null) return;
        bool invalid = color.r > 0.9f && color.g < 0.1f;
        for (int i = 0; i < previewRenderers.Length; i++)
        {
            if (previewRenderers[i] == null) continue;
            Color tint = invalid ? Color.Lerp(previewColors[i], Color.red, 0.8f) : previewColors[i];
            previewRenderers[i].GetPropertyBlock(previewProperties);
            previewProperties.SetColor("_BaseColor", tint);
            previewProperties.SetColor("_Color", tint);
            previewRenderers[i].SetPropertyBlock(previewProperties);
        }
    }

    private void EnsurePreview(TowerType type, bool isTank)
    {
        if (previewModel != null && previewType == type && previewIsTank == isTank) return;
        if (previewModel != null) { previewModel.SetActive(false); Destroy(previewModel); }
        previewType = type;
        previewIsTank = isTank;
        previewModel = new GameObject("Preview model");
        previewModel.transform.SetParent(ghostObject.transform, false);
        if (isTank && type == TowerType.Airfield)
        {
            previewModel.transform.localPosition = Vector3.up * 0.5f;
            previewModel.AddComponent<AirfieldVisual>().BuildAircraft();
        }
        else if (isTank)
        {
            previewModel.transform.localPosition = Vector3.up * 0.5f;
            previewModel.AddComponent<ArmoryTankVisual>().BuildTank();
        }
        else if (type == TowerType.Rifle) previewModel.AddComponent<RifleNestVisual>();
        else if (type == TowerType.Barricade) previewModel.AddComponent<FieldDefenseVisual>().BuildBarricade();
        else if (type == TowerType.BarbedWire) previewModel.AddComponent<FieldDefenseVisual>().BuildWire();
        else if (type == TowerType.Airfield) previewModel.AddComponent<AirfieldVisual>().BuildRunway();
        else if (type == TowerType.Armory) previewModel.AddComponent<ArmoryTankVisual>().BuildArmory();
        else if (type == TowerType.Searchlight || type == TowerType.Medic || type == TowerType.RecruitmentCenter || type == TowerType.EngineeringStation || type == TowerType.SupplyCenter || type == TowerType.ResearchLab)
            previewModel.AddComponent<SupportBuildingVisual>().Build(type);
        else previewModel.AddComponent<SpecialistTowerVisual>().Build(type);

        previewRenderers = previewModel.GetComponentsInChildren<Renderer>();
        previewColors = new Color[previewRenderers.Length];
        for (int i = 0; i < previewRenderers.Length; i++)
        {
            Material material = previewRenderers[i].sharedMaterial;
            previewColors[i] = material != null && material.HasProperty("_Color") ? material.color : Color.white;
            previewRenderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private void ShowFacingArrow(Vector3 position, Vector3 forward, float length, bool blocked)
    {
        facingArrow.gameObject.SetActive(true);
        Vector3 center = position + Vector3.up * 1.25f;
        Vector3 tip = center + forward * Mathf.Max(0.65f, length * 0.5f);
        Vector3 side = Vector3.Cross(Vector3.up, forward).normalized * 0.25f;
        Vector3 back = tip - forward * 0.3f;
        facingArrow.SetPositions(new[] { center, tip, back + side, tip, back - side });
        facingArrow.startColor = facingArrow.endColor = blocked ? Color.red : Color.cyan;
    }

    private void OnDestroy()
    {
        if (terrainRoot != null) Destroy(terrainRoot);
        if (hillMaterial != null) Destroy(hillMaterial);
        if (mountainMaterial != null) Destroy(mountainMaterial);
        if (hillTopMaterial != null) Destroy(hillTopMaterial);
        foreach (Mesh mesh in terrainMeshes) if (mesh != null) Destroy(mesh);
        if (ghostObject != null) Destroy(ghostObject);
        if (facingArrow != null) Destroy(facingArrow.gameObject);
        if (arrowMaterial != null) Destroy(arrowMaterial);
    }

    //Visualization for demonstrations purposes (Completely Generated)

    private void OnDrawGizmos()
    {
        if (!showGizmos || grid == null || flowField == null) return;

        for (int x = 0; x < grid.width; x++)
        {
            for (int y = 0; y < grid.height; y++)
            {
                var cell = new Vector2Int(x, y);
                Vector3 center = CellToWorld(cell) + Vector3.up * 0.05f;
                int cost = grid.GetCost(cell);

                // Cost heatmap tile
                if (showCostHeatmap && !grid.IsBlocked(cell) && cost > 1)
                {
                    float t = Mathf.Clamp01((float)(cost - 1) / Mathf.Max(1, maxVisualCost - 1));
                    // Transitions from soft amber (low-mid cost) to deep crimson (high cost)
                    Color heatColor = Color.Lerp(new Color(1f, 0.75f, 0.1f, 0.35f), new Color(0.85f, 0.15f, 0.1f, 0.65f), t);
                    Gizmos.color = heatColor;
                    Gizmos.DrawCube(center, new Vector3(gridSize * 0.92f, 0.01f, gridSize * 0.92f));
                }

                // Cell grid outlines
                if (cell == spawnCell)
                    Gizmos.color = Color.green;
                else if (cell == goalCell)
                    Gizmos.color = Color.blue;
                else if (grid.IsBlocked(cell))
                {
                    Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
                    Gizmos.DrawCube(center, new Vector3(gridSize * 0.92f, 0.01f, gridSize * 0.92f));
                    Gizmos.color = Color.red;
                }
                else if (cost > 1 && showCostHeatmap)
                {
                    float t = Mathf.Clamp01((float)(cost - 1) / Mathf.Max(1, maxVisualCost - 1));
                    Gizmos.color = Color.Lerp(new Color(1f, 0.75f, 0.1f, 0.8f), new Color(1f, 0.3f, 0.2f, 0.9f), t);
                }
                else
                {
                    Gizmos.color = new Color(1f, 1f, 1f, 0.15f);
                }

                Gizmos.DrawWireCube(center, new Vector3(gridSize, 0.01f, gridSize));

                // Flow arrows
                if (grid.IsBlocked(cell) || !flowField.IsReachable(cell)) continue;

                Vector2Int dir = flowField.GetDirection(cell);
                if (dir != Vector2Int.zero)
                {
                    Vector3 d = new Vector3(dir.x, 0f, dir.y) * gridSize * 0.35f;
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(center - d, center + d);
                    Gizmos.DrawSphere(center + d, gridSize * 0.07f);   // dot marks the arrow head
                }

#if UNITY_EDITOR
                if (showDistanceLabels)
                {
                    int dist = flowField.GetDistance(cell);
                    string label = cost > 1 ? $"{dist}\n(c:{cost})" : dist.ToString();
                    UnityEditor.Handles.Label(center + Vector3.up * 0.12f, label);
                }
#endif
            }
        }
    }
}
