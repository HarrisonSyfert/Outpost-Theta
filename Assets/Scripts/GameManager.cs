using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Economy")]
    public int startingMoney = 150;
    public int towerCost = 25;
    public int sniperCost = 50;
    public int barricadeCost = 10;
    public int grenadeCost = 100;
    public int wireCost = 30;
    public int flamethrowerCost = 75;
    public int searchlightCost = 60;
    public int machineGunCost = 450;
    public int mortarCost = 800;
    public int medicCost = 100;
    public int airfieldCost = 4000;
    public int armoryCost = 8000;
    public int TowerCount { get; private set; }
    public int BarricadeCount { get; private set; }
    public int RecruitmentCount { get; private set; }
    public int EngineeringCount { get; private set; }
    public int SupplyCenterCount { get; private set; }
    public int ResearchLabCount { get; private set; }
    private readonly int[] researchLevels = new int[5];
    private readonly int[] purchasedResearchLevels = new int[5];
    private int researchSpent;
    private int requisitionRemainder;
    public int ResearchCapacity => ResearchLabCount * 3;
    public int ResearchSpent => researchSpent;
    public float ResearchDefenseBonus => researchLevels[0] * 25f;
    public float ResearchFireRateMultiplier => 1f + researchLevels[1] * 0.05f;
    public float ResearchDamageMultiplier => 1f + researchLevels[2] * 0.025f;
    public float ResearchHealingMultiplier => 1f + researchLevels[3] * 0.10f;
    public int ResearchLevel(int index) => index >= 0 && index < researchLevels.Length ? researchLevels[index] : 0;
    public int PurchasedResearchLevel(int index) => index >= 0 && index < purchasedResearchLevels.Length ? purchasedResearchLevels[index] : 0;
    public int ResearchLabCost => 200 + ResearchLabCount * 100;
    public int TowerLimit => 10 + RecruitmentCount * 10;
    public int BarricadeLimit => 10 + EngineeringCount * 5;
    public int RecruitmentCost => 400 + RecruitmentCount * 100;
    public int EngineeringCost => 200 + EngineeringCount * 100;
    public int SupplyCenterCost => 500 + SupplyCenterCount * 100;
    public int Money { get; private set; }
    public TowerType SelectedTowerType { get; private set; } = TowerType.Rifle;
    public bool RemovalMode { get; private set; }
    public int SelectedTowerCost => SelectedTowerType switch
    {
        TowerType.Sniper => sniperCost,
        TowerType.Barricade => barricadeCost,
        TowerType.Grenade => grenadeCost,
        TowerType.BarbedWire => wireCost,
        TowerType.Flamethrower => flamethrowerCost,
        TowerType.Searchlight => searchlightCost,
        TowerType.MachineGun => machineGunCost,
        TowerType.Mortar => mortarCost,
        TowerType.Medic => medicCost,
        TowerType.RecruitmentCenter => RecruitmentCost,
        TowerType.EngineeringStation => EngineeringCost,
        TowerType.SupplyCenter => SupplyCenterCost,
        TowerType.Airfield => airfieldCost,
        TowerType.Armory => armoryCost,
        TowerType.ResearchLab => ResearchLabCost,
        _ => towerCost
    };

    [Header("Headquarters")]
    public float startingHeadquartersHealth = 500f;
    public float HeadquartersHealth { get; private set; }
    public float HeadquartersMaxHealth { get; private set; }
    public bool IsGameOver { get; private set; }
    public int CurrentWave { get; private set; }

    private NewGridSystem gridSystem;
    private bool waveActive;
    public bool WaveActive => waveActive;
    private bool wavePaused, pauseMenuOpen, pauseInfoOpen;
    private int pauseInfoTab;
    private Vector2 pauseInfoScroll;
    public bool WavePaused => wavePaused || pauseMenuOpen;
    public bool PauseMenuOpen => pauseMenuOpen;
    private string endMessage;
    private string hint;
    private float hintExpiresAt;
    private bool restarting;
    private bool awaitingCampaignChoice;
    private bool unlimitedMode;
    private enum EnemyType { Crawler, BreachBeast, Spewer, Stealth, SwarmLord, SwarmEmperor }
    private readonly struct EnemySpawnEntry
    {
        public readonly EnemyType Type;
        public readonly int UnlockWave;
        public readonly int Weight;
        public EnemySpawnEntry(EnemyType type, int unlockWave, int weight) { Type = type; UnlockWave = unlockWave; Weight = weight; }
    }
    // Add new enemy types here as they are introduced; earlier types remain in the pool.
    private static readonly EnemySpawnEntry[] EnemyPool =
    {
        new EnemySpawnEntry(EnemyType.Crawler, 1, 4),
        new EnemySpawnEntry(EnemyType.BreachBeast, 5, 1),
        new EnemySpawnEntry(EnemyType.Spewer, 15, 1),
        new EnemySpawnEntry(EnemyType.Stealth, 20, 1),
        new EnemySpawnEntry(EnemyType.SwarmLord, 30, 1),
        new EnemySpawnEntry(EnemyType.SwarmEmperor, 40, 1)
    };
    private enum BuildCategory { None, Attack, Support, Barricades, Airfield, Armory }
    private BuildCategory openCategory;
    private BuildCategory vehicleCategory;
    private Airfield selectedAirfield;
    private Armory selectedArmory;
    private int nextAirfieldNumber = 1;
    private int nextArmoryNumber = 1;
    public bool IsEditingBuildingName { get; private set; }
    private bool menuCollapsed;
    private bool researchOpen;
    private bool artilleryOpen, choosingArtilleryTarget;
    private Tower selectedArtillery;
    private LineRenderer artilleryRange, artilleryMarker;
    private Material artilleryLineMaterial;
    public bool SelectingArtilleryTarget => choosingArtilleryTarget && selectedArtillery != null;
    private string researchFeedback;
    private float researchFeedbackUntil;
    private TankUnit pendingTank;
    private Airfield pendingAirship;
    public bool SelectingAirshipDestination => pendingAirship != null;
    public Airfield PendingAirship => pendingAirship;
    public void SelectAirshipDestination(Airfield pad) { choosingArtilleryTarget = false; pendingTank = null; pendingAirship = pad; RemovalMode = false; ShowHint("Click an available airship destination."); }
    public void SetAirshipDestination(Vector2Int cell) { if (pendingAirship != null && pendingAirship.OrderDestination(cell)) { pendingAirship = null; ShowHint("Airship moving to destination."); } else ShowHint("Airspace unavailable or airship servicing."); }
    public bool SelectingTankDestination => pendingTank != null;
    public TankUnit PendingTank => pendingTank;
    private int MenuRows => openCategory == BuildCategory.Attack ? 4 : openCategory == BuildCategory.Support ? 3 : openCategory == BuildCategory.Barricades ? 1 : 0;
    public Rect BuildPanelRect => menuCollapsed && !IsGameOver
        ? new Rect(12, 12, 170, 36)
        : new Rect(12, 12, 600, 230 + MenuRows * 28);
    private Rect WavePanelRect => new Rect(Mathf.Max(12f, Screen.width - 190f), 12f, 178f, 60f);
    private Rect WaveControlRect => new Rect(WavePanelRect.x, WavePanelRect.yMax + 6f, WavePanelRect.width, 26f);
    private bool ResearchAvailable => ResearchLabCount > 0 || researchSpent > 0;
    private Rect ResearchTabRect => menuCollapsed ? new Rect(190, 18, 110, 22) : new Rect(360, 16, 110, 22);
    private Rect ResearchPanelRect => new Rect(Mathf.Max(12f, Screen.width - 370f), 112f, 350f, 250f);
    private Rect ArtilleryTabRect => menuCollapsed ? new Rect(310, 18, 110, 22) : new Rect(240, 16, 110, 22);
    private Rect VehiclePanelRect => new Rect(Mathf.Max(12f, Screen.width - 612f), 112f, 600f, vehicleCategory == BuildCategory.Armory ? 250f : 194f);
    private Rect VehicleTabRect(bool foundry) => new Rect(foundry ? 132f : 12f, Mathf.Max(12f, Screen.height - 36f), 112f, 24f);
    private Rect ArtilleryPanelRect => new Rect(Mathf.Max(12f, Screen.width - 370f), 112f, 350f, 150f);

    public void SelectAirfield(Airfield field) { if (field != null && field.Number == 0) field.SetNumber(nextAirfieldNumber++); selectedAirfield = field; }
    public void SelectArmory(Armory armory) { if (armory != null && armory.Number == 0) armory.SetNumber(nextArmoryNumber++); selectedArmory = armory; }
    public void SelectTankDestination(TankUnit tank) { choosingArtilleryTarget = false; pendingAirship = null; pendingTank = tank; RemovalMode = false; ShowHint("Click a free destination cell for the tank."); }
    public void SetTankDestination(Vector2Int cell) { if (pendingTank != null && pendingTank.OrderDestination(cell)) { pendingTank = null; ShowHint("Tank moving to destination."); } else ShowHint("Destination unavailable or no route."); }
    public void SetArtilleryTarget(Vector2Int cell)
    {
        if (SelectingArtilleryTarget && selectedArtillery.SetArtilleryTarget(cell, gridSystem)) { choosingArtilleryTarget = false; ShowHint("Artillery target set."); }
        else ShowHint("Target must be inside the artillery's range.");
    }

    public bool IsPointerOverBuildPanel(Vector2 screenPosition)
    {
        if (pauseMenuOpen) return true;
        Vector2 guiPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
        return BuildPanelRect.Contains(guiPosition) || WavePanelRect.Contains(guiPosition) || (!IsGameOver && WaveControlRect.Contains(guiPosition)) ||
            (!IsGameOver && ResearchAvailable && (ResearchTabRect.Contains(guiPosition) || (researchOpen && ResearchPanelRect.Contains(guiPosition)))) ||
            (!IsGameOver && (ArtilleryTabRect.Contains(guiPosition) || (artilleryOpen && ArtilleryPanelRect.Contains(guiPosition)))) ||
            (!IsGameOver && (VehicleTabRect(false).Contains(guiPosition) || VehicleTabRect(true).Contains(guiPosition) || (vehicleCategory != BuildCategory.None && VehiclePanelRect.Contains(guiPosition))));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneInitialization()
    {
        SceneManager.sceneLoaded -= InitializeScene;
        SceneManager.sceneLoaded += InitializeScene;
    }

    private static void InitializeScene(Scene scene, LoadSceneMode mode)
    {
        if (scene.path == MainMenuController.ScenePath) return;
        if (FindFirstObjectByType<GameManager>() == null)
            new GameObject("Game Manager").AddComponent<GameManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Money = startingMoney;
        HeadquartersMaxHealth = Mathf.Max(1f, startingHeadquartersHealth);
        HeadquartersHealth = HeadquartersMaxHealth;
        AudioClip combatTheme = Resources.Load<AudioClip>("Audio/Music/Combat Theme");
        if (combatTheme != null)
        {
            AudioSource music = gameObject.AddComponent<AudioSource>();
            music.clip = combatTheme;
            music.loop = true;
            music.spatialBlend = 0f;
            music.volume = 0.35f;
            music.Play();
        }
    }

    private void OnDestroy()
    {
        if (WavePaused) Time.timeScale = 1f;
        if (artilleryLineMaterial != null) Destroy(artilleryLineMaterial);
        if (Instance == this) Instance = null;
    }

    private IEnumerator RestartGame()
    {
        if (restarting) yield break;
        restarting = true;
        Time.timeScale = 1f;
        yield return null;
        Scene current = SceneManager.GetActiveScene();
        if (current.buildIndex >= 0)
            SceneManager.LoadScene(current.buildIndex, LoadSceneMode.Single);
        else
        {
            restarting = false;
            Time.timeScale = WavePaused ? 0f : 1f;
            Debug.LogError($"Cannot restart '{current.name}' because it is not included in Build Settings.");
            ShowHint("Add this scene to Build Settings to restart.");
        }
    }

    private IEnumerator Start()
    {
        yield return null;
        gridSystem = FindFirstObjectByType<NewGridSystem>();
        if (gridSystem == null)
        {
            endMessage = "No NewGridSystem found in this scene.";
            IsGameOver = true;
            yield break;
        }
        gameObject.AddComponent<BattlefieldVisual>().Initialize(gridSystem);
        gameObject.AddComponent<EnemySpawnIndicator>().Initialize(gridSystem);
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            RtsCameraController controller = mainCamera.GetComponent<RtsCameraController>();
            if (controller == null) controller = mainCamera.gameObject.AddComponent<RtsCameraController>();
            controller.Initialize(gridSystem);
        }
        CreateHeadquartersMarker();
        foreach (EnemyAi oldTestEnemy in FindObjectsByType<EnemyAi>(FindObjectsSortMode.None))
            if (oldTestEnemy.GetComponent<EnemyHealth>() == null)
                Destroy(oldTestEnemy.gameObject);
    }

    public bool TrySpend(int amount)
    {
        if (IsGameOver || WavePaused || Money < amount) return false;
        Money -= amount;
        return true;
    }

    public void Refund(int amount) => AddMoney(amount);
    public void AddMoney(int amount) => Money = (int)System.Math.Min(int.MaxValue, (long)Money + Mathf.Max(0, amount));

    private int ResearchUpgradeCost(int index) => index == 4 ? (int)System.Math.Min(int.MaxValue, 300L + 150L * purchasedResearchLevels[4]) : index == 1 || index == 2 ? 300 : 200;

    private bool TryBuyResearch(int index)
    {
        if (index < 0 || index >= researchLevels.Length || purchasedResearchLevels[index] >= ResearchCapacity)
        {
            ShowResearchHint("Upgrade limit reached. Build another lab.");
            return false;
        }
        int cost = ResearchUpgradeCost(index);
        if (!TrySpend(cost)) { ShowResearchHint("Not enough resources for research."); return false; }
        purchasedResearchLevels[index]++;
        researchSpent++;
        RefreshActiveResearch();
        ShowResearchHint("Research completed.");
        GameSoundEmitter.PlayOn(gameObject, "Research Complete", false);
        return true;
    }

    private void ShowResearchHint(string message)
    {
        researchFeedback = message;
        researchFeedbackUntil = Time.time + 2.5f;
        ShowHint(message);
    }

    private void RefreshActiveResearch()
    {
        float previousDefenseBonus = ResearchDefenseBonus;
        for (int i = 0; i < researchLevels.Length; i++)
            researchLevels[i] = Mathf.Min(ResearchCapacity, purchasedResearchLevels[i]);
        if (Mathf.Approximately(previousDefenseBonus, ResearchDefenseBonus)) return;
        foreach (StructureHealth structure in FindObjectsByType<StructureHealth>(FindObjectsSortMode.None)) structure.SetDefenseResearchBonus(ResearchDefenseBonus);
        foreach (BarbedWire fence in FindObjectsByType<BarbedWire>(FindObjectsSortMode.None)) fence.SetDefenseResearchBonus(ResearchDefenseBonus);
    }

    private static int TowerCapacityCost(TowerType type) => type switch
    {
        TowerType.Tank => 0,
        TowerType.ResearchLab => 0,
        TowerType.Sniper => 2,
        TowerType.Grenade => 2,
        TowerType.Flamethrower => 3,
        TowerType.MachineGun => 3,
        TowerType.Mortar => 4,
        TowerType.Airfield => 10,
        TowerType.Armory => 10,
        _ => 1
    };

    public bool HasCapacity(TowerType type)
    {
        if (type == TowerType.RecruitmentCenter || type == TowerType.EngineeringStation || type == TowerType.ResearchLab) return true;
        return type == TowerType.Barricade || type == TowerType.BarbedWire
            ? BarricadeCount < BarricadeLimit : TowerCount + TowerCapacityCost(type) <= TowerLimit;
    }

    public void RegisterPlaced(TowerType type)
    {
        if (type == TowerType.Tank) return;
        if (type == TowerType.RecruitmentCenter) RecruitmentCount++;
        else if (type == TowerType.EngineeringStation) EngineeringCount++;
        else if (type == TowerType.Barricade || type == TowerType.BarbedWire) BarricadeCount++;
        else
        {
            TowerCount += TowerCapacityCost(type);
            if (type == TowerType.SupplyCenter) SupplyCenterCount++;
            if (type == TowerType.ResearchLab) { ResearchLabCount++; RefreshActiveResearch(); }
        }
    }

    public void RegisterRemoved(TowerType type)
    {
        if (type == TowerType.Tank) return;
        if (type == TowerType.RecruitmentCenter) RecruitmentCount = Mathf.Max(0, RecruitmentCount - 1);
        else if (type == TowerType.EngineeringStation) EngineeringCount = Mathf.Max(0, EngineeringCount - 1);
        else if (type == TowerType.Barricade || type == TowerType.BarbedWire) BarricadeCount = Mathf.Max(0, BarricadeCount - 1);
        else
        {
            TowerCount = Mathf.Max(0, TowerCount - TowerCapacityCost(type));
            if (type == TowerType.SupplyCenter) SupplyCenterCount = Mathf.Max(0, SupplyCenterCount - 1);
            if (type == TowerType.ResearchLab) { ResearchLabCount = Mathf.Max(0, ResearchLabCount - 1); RefreshActiveResearch(); }
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            pendingAirship = null;
            pendingTank = null;
            choosingArtilleryTarget = false;
            if (pauseMenuOpen && pauseInfoOpen) pauseInfoOpen = false;
            else SetPauseMenu(!pauseMenuOpen);
        }
        if (!pauseMenuOpen && !IsEditingBuildingName && Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            Money = (int)System.Math.Min((long)Money + 10000000L, int.MaxValue);
        if (!pauseMenuOpen && !IsEditingBuildingName && Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame && !IsGameOver)
        {
            if (waveActive) ShowHint("Finish the current wave before using F8.");
            else
            {
                int limit = unlimitedMode ? int.MaxValue - 1 : 49;
                CurrentWave = (int)System.Math.Min((long)CurrentWave + 5L, limit);
                ShowHint($"Wave counter set to {CurrentWave}. Start wave {CurrentWave + 1} when ready.");
            }
        }
        UpdateArtilleryIndicators();
    }

    private void SetPauseMenu(bool open)
    {
        pauseMenuOpen = open;
        pauseInfoOpen = false;
        IsEditingBuildingName = false;
        Time.timeScale = WavePaused ? 0f : 1f;
    }

    public void ShowHint(string message)
    {
        hint = message;
        hintExpiresAt = Time.time + 2.5f;
    }

    public void DamageHeadquarters(float damage)
    {
        if (IsGameOver || damage <= 0f) return;
        HeadquartersHealth = Mathf.Max(0f, HeadquartersHealth - damage);
        if (HeadquartersHealth <= 0)
            EndGame("Headquarters overrun");
    }

    public void StartNextWave()
    {
        if (IsGameOver || waveActive) return;
        StartCoroutine(SpawnWave(++CurrentWave));
    }

    private void ToggleWavePause()
    {
        if (!waveActive || IsGameOver) return;
        wavePaused = !wavePaused;
        Time.timeScale = WavePaused ? 0f : 1f;
        if (WavePaused)
        {
            GUI.FocusControl(null);
            IsEditingBuildingName = false;
        }
    }

    private IEnumerator SpawnWave(int wave)
    {
        waveActive = true;
        int count = (int)System.Math.Min(int.MaxValue, 5L + wave * 3L);
        if (wave == 5) ShowHint("New enemy: Breach Beast hunts the closest tower!");
        if (wave == 15) ShowHint("New enemy: Spewer fires acid at distant towers!");
        if (wave == 20) ShowHint("New enemy: Stealth Stalker requires Tachyon Sensor detection!");
        if (wave == 30) ShowHint("Mini-boss approaching: Swarm Lord!");
        if (wave == 40) ShowHint("Boss approaching: Swarm Emperor!");
        for (int i = 0; i < count && !IsGameOver; i++)
        {
            EnemyType type = wave == 5 && i == 0 ? EnemyType.BreachBeast : wave == 15 && i == 0 ? EnemyType.Spewer : wave == 20 && i == 0 ? EnemyType.Stealth : wave == 30 && i == 0 ? EnemyType.SwarmLord : wave == 40 && i == 0 ? EnemyType.SwarmEmperor : ChooseEnemy(wave);
            SpawnEnemy(wave, type);
            yield return new WaitForSeconds(Mathf.Max(0.35f, 0.9f - wave * 0.04f));
        }
        while (!IsGameOver && (WavePaused || FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None).Length > 0))
            yield return null;
        waveActive = false;
        if (!IsGameOver)
        {
            CompleteHeadquartersWave();
            foreach (Armory armory in FindObjectsByType<Armory>(FindObjectsSortMode.None)) armory.CompleteWave();
            foreach (Airfield pad in FindObjectsByType<Airfield>(FindObjectsSortMode.None)) pad.CompleteWave();
            foreach (StructureHealth structure in FindObjectsByType<StructureHealth>(FindObjectsSortMode.None)) structure.MarkWaveSurvived();
            foreach (BarbedWire wire in FindObjectsByType<BarbedWire>(FindObjectsSortMode.None)) wire.MarkWaveSurvived();
        }
        if (!IsGameOver && SupplyCenterCount > 0)
        {
            long thousandths = (long)SupplyCenterCount * 25L * (1000L + 100L * researchLevels[4]) + requisitionRemainder;
            int payout = (int)System.Math.Min(int.MaxValue, thousandths / 1000L);
            requisitionRemainder = (int)(thousandths % 1000L);
            AddMoney(payout);
            GameSoundEmitter.PlayOn(gameObject, "Supply Delivery", false);
            ShowHint($"Requisition hubs delivered {payout} resources.");
        }
        if (wave == 50 && !unlimitedMode && !IsGameOver)
        {
            awaitingCampaignChoice = true;
            EndGame("Wave 50 complete!");
        }
    }

    private void CompleteHeadquartersWave()
    {
        HeadquartersMaxHealth *= 1.02f;
        HeadquartersHealth = Mathf.Min(HeadquartersMaxHealth, HeadquartersHealth + HeadquartersMaxHealth * 0.05f);
    }

    private static int EnemyWeight(EnemySpawnEntry entry, int wave)
    {
        if (wave < entry.UnlockWave) return 0;
        if (entry.Type == EnemyType.BreachBeast) return wave < 20 ? 4 : Mathf.Min(44, 8 + (wave - 20));
        if (entry.Type == EnemyType.Crawler)
            return (wave < 20 ? 40 : 4) * Mathf.Max(1, entry.Weight - (wave - 1) / 10);
        if (entry.Type == EnemyType.SwarmLord || entry.Type == EnemyType.SwarmEmperor)
        {
            long elapsed = (long)wave - entry.UnlockWave;
            return (int)System.Math.Min(500000000L, entry.Weight + elapsed * 2L);
        }
        int timeBonus = Mathf.Min(10, (wave - entry.UnlockWave) / 10);
        int tierBonus = (entry.UnlockWave - 1) / 5;
        return (wave < 20 ? 40 : 4) * (entry.Weight + timeBonus + tierBonus);
    }

    private static EnemyType ChooseEnemy(int wave)
    {
        int totalWeight = 0;
        foreach (EnemySpawnEntry entry in EnemyPool)
            totalWeight += EnemyWeight(entry, wave);
        int roll = Random.Range(0, totalWeight);
        foreach (EnemySpawnEntry entry in EnemyPool)
        {
            int weight = EnemyWeight(entry, wave);
            if (roll < weight) return entry.Type;
            roll -= weight;
        }
        return EnemyType.Crawler;
    }

    private static int EnemyUnlockWave(EnemyType type)
    {
        foreach (EnemySpawnEntry entry in EnemyPool)
            if (entry.Type == type) return entry.UnlockWave;
        return 1;
    }

    private void SpawnEnemy(int wave, EnemyType type)
    {
        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        bool breach = type == EnemyType.BreachBeast;
        bool spewer = type == EnemyType.Spewer;
        bool stealth = type == EnemyType.Stealth;
        bool emperor = type == EnemyType.SwarmEmperor;
        bool boss = type == EnemyType.SwarmLord || emperor;
        enemy.name = breach ? "Breach Beast" : spewer ? "Spewer" : stealth ? "Stealth Stalker" : emperor ? "Swarm Emperor" : boss ? "Swarm Lord" : "Alien Crawler";
        enemy.transform.position = gridSystem.CellToWorld(gridSystem.spawnCell) + Vector3.up;
        if (breach) enemy.AddComponent<BreachBeastVisual>();
        else if (spewer) { enemy.AddComponent<SpewerVisual>(); enemy.AddComponent<SpewerAttack>(); }
        else if (stealth) enemy.AddComponent<StealthStalkerVisual>();
        else if (emperor) enemy.AddComponent<SwarmEmperorVisual>();
        else if (boss) enemy.AddComponent<SwarmLordVisual>();
        else enemy.AddComponent<ZombieVisual>();
        EnemyAi ai = enemy.AddComponent<EnemyAi>();
        ai.gridSystem = gridSystem;
        ai.MaxSpeed = breach ? 1.35f + wave * 0.07f : spewer ? 1.7f + wave * 0.08f : stealth ? 2.3f + wave * 0.09f : boss ? 1.05f + wave * 0.04f : 2.1f + wave * 0.12f;
        ai.MaxSpeed *= type == EnemyType.Crawler ? 0.65f : 0.8f;
        ai.structureDamage = emperor ? 350f : boss ? 100f : breach ? 40f : 20f;
        ai.targetsTowers = breach;
        EnemyHealth health = enemy.AddComponent<EnemyHealth>();
        health.Configure(emperor ? 3500f : boss ? 1000f : breach || stealth ? 330f : spewer ? 110f : 23f,
            Mathf.CeilToInt((emperor ? 300 + wave * 5 : boss ? 100 + wave * 3 : breach ? 12 + wave * 2 : spewer ? 9 + wave : stealth ? 12 + wave : 5 + wave) * 1.5f),
            EnemyUnlockWave(type), stealth, breach || boss || stealth, emperor ? 2.1f : boss ? 1.2f : 0.1f, breach, boss);
    }

    private void CreateHeadquartersMarker()
    {
        GameObject hq = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hq.name = "Headquarters";
        hq.transform.position = gridSystem.CellToWorld(gridSystem.goalCell) + Vector3.up * 0.5f;
        hq.transform.localScale = new Vector3(1.4f, 1f, 1.4f);
        hq.AddComponent<HeadquartersVisual>();
    }

    private void EndGame(string message)
    {
        IsGameOver = true;
        endMessage = message;
    }

    private void OnGUI()
    {
        EnsureConsoleStyles();
        if (pauseMenuOpen) { DrawPauseMenu(); return; }
        DrawHeadquartersHealth();
        DrawWavePanel();
        if (menuCollapsed && !IsGameOver)
        {
            DrawConsolePanel(BuildPanelRect, false);
            if (FittedButton(new Rect(28, 18, 138, 22), "Tower +"))
                menuCollapsed = false;
            DrawResearchUI();
            DrawArtilleryUI();
            DrawVehicleUI();
            DrawWaveControls();
            IsEditingBuildingName = GUI.GetNameOfFocusedControl() == "building-name" && vehicleCategory != BuildCategory.None;
            return;
        }

        int extra = MenuRows * 28;
        bool priorGuiEnabled = GUI.enabled;
        if (!IsGameOver && ((researchOpen && ResearchAvailable && ResearchPanelRect.Contains(Event.current.mousePosition)) || (artilleryOpen && ArtilleryPanelRect.Contains(Event.current.mousePosition)) || (vehicleCategory != BuildCategory.None && VehiclePanelRect.Contains(Event.current.mousePosition))))
            GUI.enabled = false;
        DrawConsolePanel(BuildPanelRect, true);
        if (!IsGameOver && FittedButton(new Rect(490, 16, 100, 22), "Tower -"))
        {
            menuCollapsed = true;
            IsEditingBuildingName = false;
            GUI.FocusControl(null);
        }
        ConsoleLabel(new Rect(28, 42, 540, 22), $"Core: {HeadquartersHealth:0.#}/{HeadquartersMaxHealth:0.#}    Resources: {Money}");
        ConsoleLabel(new Rect(28, 66, 450, 22), RemovalMode ? $"Wave: {CurrentWave}    Mode: Remove" : $"Wave: {CurrentWave}    Building: {(SelectedTowerType == TowerType.Rifle ? "Laser turret" : SelectedTowerType == TowerType.Sniper ? "Railgun" : SelectedTowerType == TowerType.Grenade ? "Plasma grenade" : SelectedTowerType == TowerType.Flamethrower ? "Arc emitter" : SelectedTowerType == TowerType.MachineGun ? "Autocannon" : SelectedTowerType == TowerType.Mortar ? "Plasma artillery" : SelectedTowerType == TowerType.Searchlight ? "Tachyon sensor" : SelectedTowerType == TowerType.Medic ? "BioChemical" : SelectedTowerType == TowerType.RecruitmentCenter ? "Civil enlistment" : SelectedTowerType == TowerType.EngineeringStation ? "3D fabrication" : SelectedTowerType == TowerType.SupplyCenter ? "Requisition hub" : SelectedTowerType == TowerType.BarbedWire ? "Plasma fence" : SelectedTowerType == TowerType.Airfield ? "Launch pad" : SelectedTowerType == TowerType.Armory ? "Vehicle foundry" : SelectedTowerType.ToString())}");
        if (!IsGameOver)
        {
            if (FittedButton(new Rect(28, 90, 105, 22), "Attack", openCategory == BuildCategory.Attack)) ToggleCategory(BuildCategory.Attack);
            if (FittedButton(new Rect(140, 90, 105, 22), "Support", openCategory == BuildCategory.Support)) ToggleCategory(BuildCategory.Support);
            if (FittedButton(new Rect(252, 90, 120, 22), "Defenses", openCategory == BuildCategory.Barricades)) ToggleCategory(BuildCategory.Barricades);
            bool categoryEnabled = GUI.enabled;
            GUI.enabled = categoryEnabled && !WavePaused;
            if (openCategory == BuildCategory.Attack)
            {
                BuildOption(28, 118, "Laser turret", towerCost, TowerType.Rifle);
                BuildOption(310, 118, "Railgun", sniperCost, TowerType.Sniper);
                BuildOption(28, 146, "Plasma grenade", grenadeCost, TowerType.Grenade);
                BuildOption(310, 146, "Arc emitter", flamethrowerCost, TowerType.Flamethrower);
                BuildOption(28, 174, "Autocannon", machineGunCost, TowerType.MachineGun);
                BuildOption(310, 174, "Plasma artillery", mortarCost, TowerType.Mortar);
                BuildOption(28, 202, "Launch pad", airfieldCost, TowerType.Airfield);
                BuildOption(310, 202, "Vehicle foundry", armoryCost, TowerType.Armory);
            }
            else if (openCategory == BuildCategory.Support)
            {
                BuildOption(28, 118, "Tachyon sensor", searchlightCost, TowerType.Searchlight);
                BuildOption(310, 118, "BioChemical", medicCost, TowerType.Medic);
                BuildOption(28, 146, "Civil enlistment", RecruitmentCost, TowerType.RecruitmentCenter);
                BuildOption(310, 146, "3D fabrication", EngineeringCost, TowerType.EngineeringStation);
                BuildOption(28, 174, "Requisition hub", SupplyCenterCost, TowerType.SupplyCenter);
                BuildOption(310, 174, "Research lab", ResearchLabCost, TowerType.ResearchLab);
            }
            else if (openCategory == BuildCategory.Barricades)
            {
                BuildOption(28, 118, "Barricade", barricadeCost, TowerType.Barricade);
                BuildOption(310, 118, "Plasma fence", wireCost, TowerType.BarbedWire);
            }
            GUI.enabled = categoryEnabled;
        }
        ConsoleLabel(new Rect(28, 118 + extra, 550, 22), $"Tower capacity: {TowerCount}/{TowerLimit}    Defense capacity: {BarricadeCount}/{BarricadeLimit}");
        ConsoleLabel(new Rect(28, 142 + extra, 550, 36), gridSystem != null ? gridSystem.PlacementStatus : "Loading battlefield...");
        bool removalEnabled = GUI.enabled;
        GUI.enabled = removalEnabled && !WavePaused;
        if (!IsGameOver && FittedButton(new Rect(28, 178 + extra, 150, 22), RemovalMode ? "Cancel removal" : "Remove structure"))
        {
            RemovalMode = !RemovalMode;
            pendingAirship = null;
            pendingTank = null;
            choosingArtilleryTarget = false;
        }
        GUI.enabled = removalEnabled;

        if (Time.time < hintExpiresAt)
        {
            GUI.color = new Color(1f, 0.85f, 0.2f);
            ConsoleLabel(new Rect(28, 204 + extra, 550, 22), hint);
            GUI.color = Color.white;
        }

        GUI.enabled = priorGuiEnabled;
        if (!IsGameOver) DrawResearchUI();
        if (!IsGameOver) DrawArtilleryUI();
        if (!IsGameOver) DrawVehicleUI();
        if (!IsGameOver) DrawWaveControls();
        if (IsGameOver)
        {
            if (awaitingCampaignChoice)
            {
                GUI.Box(new Rect(Screen.width / 2 - 190, Screen.height / 2 - 60, 380, 120), endMessage);
                ConsoleLabel(new Rect(Screen.width / 2 - 172, Screen.height / 2 - 26, 350, 22), "Continue with unlimited, scaling waves or restart.");
                if (!restarting && FittedButton(new Rect(Screen.width / 2 - 155, Screen.height / 2 + 10, 150, 26), "Restart"))
                    StartCoroutine(RestartGame());
                if (!restarting && FittedButton(new Rect(Screen.width / 2 + 5, Screen.height / 2 + 10, 150, 26), "Unlimited waves"))
                {
                    awaitingCampaignChoice = false;
                    unlimitedMode = true;
                    IsGameOver = false;
                    ShowHint("Unlimited mode enabled. Start wave 51 when ready.");
                }
            }
            else
            {
                GUI.Box(new Rect(Screen.width / 2 - 140, Screen.height / 2 - 52, 280, 104), endMessage);
                if (!restarting && FittedButton(new Rect(Screen.width / 2 - 70, Screen.height / 2 + 8, 140, 26), "Restart"))
                    StartCoroutine(RestartGame());
            }
        }
        IsEditingBuildingName = GUI.GetNameOfFocusedControl() == "building-name" && (vehicleCategory == BuildCategory.Airfield || vehicleCategory == BuildCategory.Armory);
    }

    private void DrawVehicleUI()
    {
        bool hasPad = FindFirstObjectByType<Airfield>() != null;
        bool hasFoundry = FindFirstObjectByType<Armory>() != null;
        if (hasPad && FittedButton(VehicleTabRect(false), vehicleCategory == BuildCategory.Airfield ? "Launch pad -" : "Launch pad +", vehicleCategory == BuildCategory.Airfield))
            { vehicleCategory = vehicleCategory == BuildCategory.Airfield ? BuildCategory.None : BuildCategory.Airfield; researchOpen = false; artilleryOpen = false; }
        if (hasFoundry && FittedButton(VehicleTabRect(true), vehicleCategory == BuildCategory.Armory ? "Foundry -" : "Foundry +", vehicleCategory == BuildCategory.Armory))
            { vehicleCategory = vehicleCategory == BuildCategory.Armory ? BuildCategory.None : BuildCategory.Armory; researchOpen = false; artilleryOpen = false; }
        if ((vehicleCategory == BuildCategory.Airfield && !hasPad) || (vehicleCategory == BuildCategory.Armory && !hasFoundry)) vehicleCategory = BuildCategory.None;
        if (vehicleCategory == BuildCategory.None) return;
        Rect panel = VehiclePanelRect;
        DrawConsolePanel(panel, true, vehicleCategory == BuildCategory.Airfield ? "LAUNCH PAD // COMMAND" : "FOUNDRY // COMMAND");
        bool prior = GUI.enabled;
        GUI.enabled = prior && !WavePaused;
        GUI.BeginGroup(new Rect(panel.x - 12f, panel.y - 100f, Screen.width, Screen.height));
            if (vehicleCategory == BuildCategory.Airfield)
            {
                Airfield[] fields = FindObjectsByType<Airfield>(FindObjectsSortMode.InstanceID);
                if (fields.Length == 0) ConsoleLabel(new Rect(28, 118, 350, 22), "No launch pads available.");
                else
                {
                    int index = System.Array.IndexOf(fields, selectedAirfield);
                    if (index < 0) { index = 0; selectedAirfield = fields[0]; }
                    if (FittedButton(new Rect(28, 118, 65, 22), "Previous")) { index = (index + fields.Length - 1) % fields.Length; selectedAirfield = fields[index]; }
                    if (FittedButton(new Rect(100, 118, 55, 22), "Next")) { index = (index + 1) % fields.Length; selectedAirfield = fields[index]; }
                    ConsoleLabel(new Rect(164, 118, 420, 22), selectedAirfield.DisplayName);
                    if (FittedButton(new Rect(28, 146, 270, 22), selectedAirfield.CoilGuns ? "Coil guns: owned" : "Coil guns - 500")) Upgrade(selectedAirfield.BuyUpgrade(0), "Launch pad");
                    if (FittedButton(new Rect(310, 146, 270, 22), selectedAirfield.Warhead ? "Warhead: owned" : "Warhead - 2000")) Upgrade(selectedAirfield.BuyUpgrade(1), "Launch pad");
                    if (FittedButton(new Rect(28, 174, 270, 22), selectedAirfield.Thrusters ? "Thrusters: owned" : "Dark matter thrusters - 1000")) Upgrade(selectedAirfield.BuyUpgrade(2), "Launch pad");
                    if (FittedButton(new Rect(310, 174, 270, 22), selectedAirfield.EnhancedBattery ? "Battery: owned" : "Enhanced battery - 1000")) Upgrade(selectedAirfield.BuyUpgrade(3), "Launch pad");
                    string service = selectedAirfield.RoundsRemaining > 0 ? $" ({selectedAirfield.RoundsRemaining} waves left)" : "";
                    ConsoleLabel(new Rect(28, 202, 400, 22), $"Airship: {selectedAirfield.Status}{service}  HP {selectedAirfield.HealthPercent:0}%  Fuel {selectedAirfield.FuelPercent:0}%");
                    if (FittedButton(new Rect(28, 230, 120, 22), "Move airship")) SelectAirshipDestination(selectedAirfield);
                    if (FittedButton(new Rect(155, 230, 120, 22), "Recall airship")) selectedAirfield.Recall();
                    ConsoleLabel(new Rect(28, 258, 55, 22), "Name:");
                    GUI.SetNextControlName("building-name");
                    selectedAirfield.CustomName = GUI.TextField(new Rect(85, 258, 250, 22), selectedAirfield.CustomName, 40, consoleTextField);
                }
            }
            else if (vehicleCategory == BuildCategory.Armory)
            {
                Armory[] armories = FindObjectsByType<Armory>(FindObjectsSortMode.InstanceID);
                if (armories.Length == 0) ConsoleLabel(new Rect(28, 118, 350, 22), "No vehicle foundries available.");
                else
                {
                    int index = System.Array.IndexOf(armories, selectedArmory);
                    if (index < 0) { index = 0; selectedArmory = armories[0]; }
                    if (FittedButton(new Rect(28, 118, 65, 22), "Previous")) { index = (index + armories.Length - 1) % armories.Length; selectedArmory = armories[index]; }
                    if (FittedButton(new Rect(100, 118, 55, 22), "Next")) { index = (index + 1) % armories.Length; selectedArmory = armories[index]; }
                    ConsoleLabel(new Rect(164, 118, 420, 22), selectedArmory.DisplayName);
                    if (FittedButton(new Rect(28, 146, 270, 22), $"Hover tank {selectedArmory.TankCount}/4: {Armory.AdditionalTankCost} | 0 cap")) Upgrade(selectedArmory.BuyTank(), "Vehicle foundry");
                    if (FittedButton(new Rect(310, 146, 270, 22), selectedArmory.Tungsten ? "Tungsten: owned" : "Tungsten rounds - 1000")) Upgrade(selectedArmory.BuyUpgrade(0), "Vehicle foundry");
                    if (FittedButton(new Rect(28, 174, 270, 22), selectedArmory.EnhancedOil ? "Enhanced tanks: owned" : "Enhanced tanks - 2000")) Upgrade(selectedArmory.BuyUpgrade(1), "Vehicle foundry");
                    if (FittedButton(new Rect(310, 174, 270, 22), selectedArmory.EnhancedTracks ? "Hover drive: owned" : "Hover drive - 1000")) Upgrade(selectedArmory.BuyUpgrade(2), "Vehicle foundry");
                    for (int i = 0; i < selectedArmory.TankCount; i++)
                    {
                        TankUnit tank = selectedArmory.GetTank(i);
                        int y = 202 + i * 28;
                        string tankStatus = tank.RoundsRemaining > 0 ? $"{tank.Status} ({tank.RoundsRemaining} rounds left)" : tank.Status;
                        ConsoleLabel(new Rect(28, y, 370, 22), $"Hover tank {i + 1}: {tankStatus} HP {tank.HealthPercent:0}% Oil {tank.OilPercent:0}%");
                        if (FittedButton(new Rect(405, y, 80, 22), "Move")) SelectTankDestination(tank);
                        if (FittedButton(new Rect(495, y, 80, 22), "Recall")) tank.Recall();
                    }
                    ConsoleLabel(new Rect(28, 314, 55, 22), "Name:");
                    GUI.SetNextControlName("building-name");
                    selectedArmory.CustomName = GUI.TextField(new Rect(85, 314, 250, 22), selectedArmory.CustomName, 40, consoleTextField);
                }
            }
        GUI.EndGroup();
        GUI.enabled = prior;
    }

    private void DrawPauseMenu()
    {
        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, .65f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = oldColor;
        if (!pauseInfoOpen)
        {
            float width = Mathf.Min(360f, Screen.width - 30f);
            float height = Mathf.Min(260f, Screen.height - 30f);
            Rect box = new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
            DrawConsolePanel(box, true, "PAUSED  //  COMMAND");
            float x = box.x + 24f, w = box.width - 48f, y = box.y + 42f;
            if (FittedButton(new Rect(x, y, w, 34f), "Resume")) SetPauseMenu(false);
            if (FittedButton(new Rect(x, y + 42f, w, 34f), "Information")) { pauseInfoOpen = true; pauseInfoTab = 0; pauseInfoScroll = Vector2.zero; }
            if (FittedButton(new Rect(x, y + 84f, w, 34f), "Restart game") && !restarting) StartCoroutine(RestartGame());
            if (FittedButton(new Rect(x, y + 126f, w, 34f), "Quit game")) QuitApplication();
            return;
        }
        float infoWidth = Mathf.Min(720f, Screen.width - 30f);
        float infoHeight = Mathf.Min(560f, Screen.height - 30f);
        Rect info = new Rect((Screen.width - infoWidth) * .5f, (Screen.height - infoHeight) * .5f, infoWidth, infoHeight);
        DrawConsolePanel(info, true, "FIELD GUIDE  //  INFORMATION");
        string[] tabs = { "Basics", "Enemies", "Towers", "Research" };
        float tabWidth = (info.width - 49f) / tabs.Length;
        for (int i = 0; i < tabs.Length; i++)
            if (FittedButton(new Rect(info.x + 20f + i * (tabWidth + 3f), info.y + 37f, tabWidth, 28f), tabs[i], i == pauseInfoTab))
            { pauseInfoTab = i; pauseInfoScroll = Vector2.zero; }
        Rect viewport = new Rect(info.x + 20f, info.y + 76f, info.width - 40f, Mathf.Max(30f, info.height - 134f));
        GUIStyle textStyle = new GUIStyle(consoleLabel) { wordWrap = true, richText = true, fontSize = 15 };
        string text = MainMenuController.InfoText(pauseInfoTab);
        float contentWidth = Mathf.Max(20f, viewport.width - 20f);
        float contentHeight = textStyle.CalcHeight(new GUIContent(text), contentWidth);
        pauseInfoScroll = GUI.BeginScrollView(viewport, pauseInfoScroll, new Rect(0f, 0f, contentWidth, contentHeight));
        GUI.Label(new Rect(0f, 0f, contentWidth, contentHeight), text, textStyle);
        GUI.EndScrollView();
        if (FittedButton(new Rect(info.center.x - 75f, info.yMax - 45f, 150f, 30f), "Back")) pauseInfoOpen = false;
    }

    private static void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private Tower[] ArtilleryPieces()
    {
        Tower[] all = FindObjectsByType<Tower>(FindObjectsSortMode.InstanceID);
        var pieces = new System.Collections.Generic.List<Tower>();
        foreach (Tower tower in all) if (tower.towerType == TowerType.Mortar) pieces.Add(tower);
        return pieces.ToArray();
    }

    private void DrawArtilleryUI()
    {
        Tower[] pieces = ArtilleryPieces();
        if (pieces.Length == 0) { artilleryOpen = false; choosingArtilleryTarget = false; selectedArtillery = null; return; }
        if (FittedButton(ArtilleryTabRect, artilleryOpen ? "Artillery -" : "Artillery +", artilleryOpen))
        {
            artilleryOpen = !artilleryOpen;
            if (artilleryOpen) { researchOpen = false; vehicleCategory = BuildCategory.None; }
            else choosingArtilleryTarget = false;
        }
        if (!artilleryOpen) return;
        int index = System.Array.IndexOf(pieces, selectedArtillery);
        if (index < 0) { index = 0; selectedArtillery = pieces[0]; choosingArtilleryTarget = false; }
        Rect panel = ArtilleryPanelRect;
        DrawConsolePanel(panel, true, "ARTILLERY  //  TARGETING");
        if (FittedButton(new Rect(panel.x + 272, panel.y + 4, 65, 20), "Close")) { artilleryOpen = false; choosingArtilleryTarget = false; }
        if (FittedButton(new Rect(panel.x + 14, panel.y + 34, 70, 22), "Previous")) { index = (index + pieces.Length - 1) % pieces.Length; selectedArtillery = pieces[index]; choosingArtilleryTarget = false; }
        if (FittedButton(new Rect(panel.x + 90, panel.y + 34, 70, 22), "Next")) { index = (index + 1) % pieces.Length; selectedArtillery = pieces[index]; choosingArtilleryTarget = false; }
        ConsoleLabel(new Rect(panel.x + 170, panel.y + 34, 160, 22), $"Artillery {index + 1} / {pieces.Length}");
        bool previous = GUI.enabled;
        GUI.enabled = previous && !WavePaused;
        if (FittedButton(new Rect(panel.x + 14, panel.y + 68, 160, 25), choosingArtilleryTarget ? "Cancel targeting" : "Choose target"))
        {
            choosingArtilleryTarget = !choosingArtilleryTarget;
            if (choosingArtilleryTarget) { pendingTank = null; pendingAirship = null; RemovalMode = false; ShowHint("Click a cell within artillery range. Escape cancels."); }
        }
        GUI.enabled = previous;
        string status = selectedArtillery.HasArtilleryTarget ? $"Target: {selectedArtillery.ArtilleryTargetCell.x}, {selectedArtillery.ArtilleryTargetCell.y}" : "No target selected";
        ConsoleLabel(new Rect(panel.x + 14, panel.y + 103, 320, 23), status);
    }

    private void UpdateArtilleryIndicators()
    {
        bool show = artilleryOpen && selectedArtillery != null && !IsGameOver && gridSystem != null;
        if (!show)
        {
            if (artilleryRange != null) artilleryRange.gameObject.SetActive(false);
            if (artilleryMarker != null) artilleryMarker.gameObject.SetActive(false);
            return;
        }
        if (artilleryRange == null)
        {
            artilleryLineMaterial = new Material(Shader.Find("Sprites/Default"));
            artilleryRange = CreateArtilleryLine("Artillery range");
            artilleryMarker = CreateArtilleryLine("Artillery target");
        }
        artilleryRange.gameObject.SetActive(true);
        DrawArtilleryCircle(artilleryRange, selectedArtillery.transform.position + Vector3.up * 0.12f, selectedArtillery.range, new Color(.2f, .85f, 1f, .85f));
        artilleryMarker.gameObject.SetActive(selectedArtillery.HasArtilleryTarget);
        if (selectedArtillery.HasArtilleryTarget)
            DrawArtilleryCircle(artilleryMarker, gridSystem.TargetCellToWorld(selectedArtillery.ArtilleryTargetCell) + Vector3.up * .16f, .38f, new Color(1f, .45f, .15f, 1f));
    }

    private LineRenderer CreateArtilleryLine(string label)
    {
        GameObject obj = new GameObject(label);
        obj.transform.SetParent(transform, false);
        LineRenderer line = obj.AddComponent<LineRenderer>();
        line.useWorldSpace = true; line.loop = true; line.positionCount = 96;
        line.startWidth = line.endWidth = .07f; line.sharedMaterial = artilleryLineMaterial;
        return line;
    }

    private static void DrawArtilleryCircle(LineRenderer line, Vector3 center, float radius, Color color)
    {
        line.startColor = line.endColor = color;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / line.positionCount;
            line.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }
    }

    private void DrawResearchUI()
    {
        if (!ResearchAvailable) return;
        if (FittedButton(ResearchTabRect, researchOpen ? "Research -" : "Research +", researchOpen))
        { researchOpen = !researchOpen; if (researchOpen) { artilleryOpen = false; choosingArtilleryTarget = false; vehicleCategory = BuildCategory.None; } }
        if (!researchOpen) return;

        Rect panel = ResearchPanelRect;
        DrawConsolePanel(panel, true, "RESEARCH  //  UPGRADES");
        if (FittedButton(new Rect(panel.x + 272, panel.y + 4, 65, 20), "Close")) researchOpen = false;
        ConsoleLabel(new Rect(panel.x + 14, panel.y + 29, 320, 20), $"Cap per upgrade: {ResearchCapacity}   Labs: {ResearchLabCount}   Lv: active/owned");
        ResearchButton(0, "Barrier + fence HP +25", panel, 54);
        ResearchButton(1, "Tower fire rate +5%", panel, 85);
        ResearchButton(2, "Tower damage +2.5%", panel, 116);
        ResearchButton(3, "BioChemical healing +10%", panel, 147);
        ResearchButton(4, "Requisition income +10%", panel, 178);
        bool paused = false;
        for (int i = 0; i < researchLevels.Length; i++)
            if (purchasedResearchLevels[i] > ResearchCapacity) { paused = true; break; }
        string status = paused ? "Excess levels paused; rebuild labs to restore." : "Each lab adds 3 levels to every upgrade.";
        if (Time.time < researchFeedbackUntil) status = researchFeedback;
        ConsoleLabel(new Rect(panel.x + 14, panel.y + 216, 325, 22), status);
    }

    private void ResearchButton(int index, string label, Rect panel, int offset)
    {
        string levels = $"{ResearchLevel(index)}/{PurchasedResearchLevel(index)}";
        bool previous = GUI.enabled;
        GUI.enabled = previous && !WavePaused && purchasedResearchLevels[index] < ResearchCapacity;
        if (FittedButton(new Rect(panel.x + 14, panel.y + offset, 322, 25), $"{label}  |  {ResearchUpgradeCost(index)}  |  Lv {levels}"))
            TryBuyResearch(index);
        GUI.enabled = previous;
    }

    private void DrawHeadquartersHealth()
    {
        if (gridSystem == null || Camera.main == null) return;
        Vector3 screen = Camera.main.WorldToScreenPoint(gridSystem.CellToWorld(gridSystem.goalCell) + Vector3.up * 2.1f);
        if (screen.z <= 0f) return;
        const float width = 90f;
        float x = screen.x - width / 2f, y = Screen.height - screen.y;
        float fraction = Mathf.Clamp01(HeadquartersHealth / Mathf.Max(1f, HeadquartersMaxHealth));
        Color previous = GUI.color;
        GUI.color = new Color(0.04f, 0.07f, 0.09f, 0.95f);
        GUI.DrawTexture(new Rect(x - 2f, y - 2f, width + 4f, 12f), Texture2D.whiteTexture);
        GUI.color = new Color(0.45f, 0.12f, 0.12f);
        GUI.DrawTexture(new Rect(x, y, width, 8f), Texture2D.whiteTexture);
        GUI.color = Color.Lerp(new Color(0.9f, 0.25f, 0.18f), new Color(0.2f, 0.8f, 0.75f), fraction);
        GUI.DrawTexture(new Rect(x, y, width * fraction, 8f), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void DrawWavePanel()
    {
        Rect panel = WavePanelRect;
        DrawConsolePanel(panel, false);
        GUI.Label(new Rect(panel.x + 12f, panel.y + 6f, panel.width - 24f, 22f), $"WAVE  {CurrentWave}", consoleHeader);
        string status = IsGameOver ? (awaitingCampaignChoice ? "VICTORY" : "GAME OVER") : WavePaused ? "PAUSED" : waveActive ? "IN PROGRESS" : "READY";
        GUI.Label(new Rect(panel.x + 12f, panel.y + 30f, panel.width - 24f, 22f), status, consoleLabel);
    }

    private void DrawWaveControls()
    {
        string label = waveActive ? (WavePaused ? "Resume wave" : "Pause wave") : "Start next wave";
        if (!FittedButton(WaveControlRect, label)) return;
        if (waveActive) ToggleWavePause();
        else StartNextWave();
    }

    private static GUIStyle consoleButton, consoleSelectedButton, consoleLabel, consoleHeader, consoleTextField;
    private static Texture2D panelBackground, panelHeader, borderAccent, buttonBackground, buttonHover, buttonPressed, buttonSelected, inputBackground;

    private static Texture2D SolidTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private static void EnsureConsoleStyles()
    {
        if (consoleButton != null) return;
        panelBackground = SolidTexture(new Color(0.035f, 0.07f, 0.10f, 0.96f));
        panelHeader = SolidTexture(new Color(0.06f, 0.14f, 0.19f, 1f));
        borderAccent = SolidTexture(new Color(0.14f, 0.55f, 0.62f, 1f));
        buttonBackground = SolidTexture(new Color(0.09f, 0.17f, 0.21f, 1f));
        buttonHover = SolidTexture(new Color(0.14f, 0.31f, 0.36f, 1f));
        buttonPressed = SolidTexture(new Color(0.19f, 0.43f, 0.47f, 1f));
        buttonSelected = SolidTexture(new Color(0.13f, 0.38f, 0.42f, 1f));
        inputBackground = SolidTexture(new Color(0.035f, 0.11f, 0.14f, 1f));
        Color text = new Color(0.85f, 0.94f, 0.94f);
        consoleButton = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        consoleButton.normal.background = buttonBackground;
        consoleButton.hover.background = buttonHover;
        consoleButton.active.background = buttonPressed;
        consoleButton.focused.background = buttonBackground;
        consoleButton.normal.textColor = consoleButton.hover.textColor = consoleButton.active.textColor = consoleButton.focused.textColor = text;
        consoleSelectedButton = new GUIStyle(consoleButton);
        consoleSelectedButton.normal.background = buttonSelected;
        consoleSelectedButton.focused.background = buttonSelected;
        consoleLabel = new GUIStyle(GUI.skin.label);
        consoleLabel.normal.textColor = text;
        consoleHeader = new GUIStyle(consoleLabel) { fontStyle = FontStyle.Bold, fontSize = 13, alignment = TextAnchor.MiddleLeft };
        consoleHeader.normal.textColor = new Color(0.38f, 0.91f, 0.95f);
        consoleTextField = new GUIStyle(GUI.skin.textField);
        consoleTextField.normal.background = inputBackground;
        consoleTextField.focused.background = buttonHover;
        consoleTextField.normal.textColor = consoleTextField.focused.textColor = text;
    }

    private static void DrawConsolePanel(Rect rect, bool expanded, string title = "OUTPOST: THETA  //  COMMAND")
    {
        GUI.DrawTexture(rect, panelBackground);
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), borderAccent);
        GUI.DrawTexture(new Rect(rect.x, rect.y, 2f, rect.height), borderAccent);
        GUI.DrawTexture(new Rect(rect.xMax - 2f, rect.y, 2f, rect.height), borderAccent);
        GUI.DrawTexture(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), borderAccent);
        if (!expanded) return;
        GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, 25f), panelHeader);
        GUI.Label(new Rect(rect.x + 16f, rect.y + 3f, 270f, 22f), title, consoleHeader);
    }

    private static void ConsoleLabel(Rect rect, string text) => GUI.Label(rect, text, consoleLabel);

    private static bool FittedButton(Rect rect, string text, bool selected = false)
    {
        GUIStyle style = new GUIStyle(selected ? consoleSelectedButton : consoleButton);
        GUIContent content = new GUIContent(text);
        int size = style.fontSize > 0 ? style.fontSize : (GUI.skin.font != null ? GUI.skin.font.fontSize : 12);
        if (size <= 0) size = 12;
        style.fontSize = size;
        while (style.fontSize > 8 && style.CalcSize(content).x > rect.width)
            style.fontSize--;
        return UIButtonSound.Button(rect, content, style);
    }

    private void ToggleCategory(BuildCategory category)
    {
        openCategory = openCategory == category ? BuildCategory.None : category;
    }

    private void Upgrade(bool purchased, string building = "Airfield")
    {
        ShowHint(purchased ? $"{building} upgraded." : "Upgrade unavailable or insufficient supplies.");
    }

    private void BuildOption(int x, int y, string label, int cost, TowerType type)
    {
        int capacity = type == TowerType.RecruitmentCenter || type == TowerType.EngineeringStation
            ? 0 : type == TowerType.Barricade || type == TowerType.BarbedWire ? 1 : TowerCapacityCost(type);
        string capacityType = type == TowerType.Barricade || type == TowerType.BarbedWire ? "def" : "cap";
        if (FittedButton(new Rect(x, y, 270, 22), $"{label}: {cost} | {capacity} {capacityType}", SelectedTowerType == type && !RemovalMode))
        {
            SelectedTowerType = type;
            pendingAirship = null;
            pendingTank = null;
            choosingArtilleryTarget = false;
            RemovalMode = false;
        }
    }
}
