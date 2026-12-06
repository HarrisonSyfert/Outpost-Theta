using System.Collections.Generic;
using UnityEngine;

public class TankUnit : MonoBehaviour
{
    public float MaxHealth => armory != null && armory.EnhancedOil ? 1380f : 1200f;
    public float HealthPercent => health / MaxHealth * 100f;
    public float OilPercent => Mathf.Clamp01(oil) * 100f;
    public string Status => status;
    public int RoundsRemaining => serviceRounds;
    private Armory armory;
    private NewGridSystem grid;
    private GameObject model;
    private ArmoryTankVisual tankVisual;
    private StructureHealth deployedHealth;
    private Vector2Int deployedCell, reservedCell;
    private bool reserved, deployed, returning;
    private List<Vector2Int> path;
    private int pathIndex;
    private float health = 1200f, oil = 1f, oilAtWaveStart = 1f, waveElapsed;
    private int observedWave = -1, serviceRounds, serviceStartsWave;
    private float nextShot;
    private float nextRedeployAttempt;
    private bool autoRedeploy;
    private string status = "Ready";

    public void Initialize(Armory owner, NewGridSystem gridSystem) { armory = owner; grid = gridSystem; }
    public void ApplyHealthUpgrade()
    {
        if (deployedHealth != null) { deployedHealth.UpgradeTankHealth(MaxHealth); health = deployedHealth.CurrentHealth; }
        else if (health > 0f) health = Mathf.Min(MaxHealth, health + 180f);
    }

    public bool OrderDestination(Vector2Int destination)
    {
        if (grid == null || armory == null || !grid.IsTankCellFree(destination, this)) return false;
        if (serviceRounds > 0 || returning)
        {
            if (!grid.ReserveTankCell(destination, this)) return false;
            if (reserved && reservedCell != destination) grid.ReleaseTankCell(reservedCell, this);
            reserved = true; reservedCell = destination; autoRedeploy = true;
            return true;
        }
        Vector2Int start = deployed ? deployedCell : model != null ? grid.WorldCell(model.transform.position) : FindExit(destination);
        if (!grid.IsInBounds(start)) return false;
        List<Vector2Int> route = grid.TankPath(start, destination, deployed || reserved, this);
        if (route == null) return false;
        if (!grid.ReserveTankCell(destination, this)) return false;
        if (reserved && reservedCell != destination) grid.ReleaseTankCell(reservedCell, this);
        Undeploy();
        reserved = true; reservedCell = destination;
        if (model == null)
        {
            health = MaxHealth; oil = 1f;
            oilAtWaveStart = oil; waveElapsed = 0f;
            observedWave = GameManager.Instance.CurrentWave;
            CreateModel();
            model.transform.position = armory.transform.position + Vector3.up * 0.5f;
        }
        path = route;
        path.Insert(0, start);
        pathIndex = 0; returning = false; status = "Moving";
        return true;
    }

    private Vector2Int FindExit(Vector2Int destination)
    {
        Vector2Int center = grid.WorldCell(armory.transform.position);
        Vector2Int best = new Vector2Int(-1, -1);
        float bestDistance = float.MaxValue;
        for (int x = -4; x <= 4; x++) for (int y = -4; y <= 4; y++)
        {
            Vector2Int candidate = center + new Vector2Int(x, y);
            if (!grid.IsTankCellFree(candidate, this)) continue;
            List<Vector2Int> route = grid.TankPath(candidate, destination, false, this);
            float distance = (candidate - center).sqrMagnitude;
            if (route != null && distance < bestDistance) { bestDistance = distance; best = candidate; }
        }
        return best;
    }

    public void Recall(bool automatic = false)
    {
        if (model == null || armory == null || grid == null || returning) return;
        Vector2Int start = deployed ? deployedCell : grid.WorldCell(model.transform.position);
        Vector2Int exit = FindReturnExit(start);
        List<Vector2Int> route = grid.IsInBounds(exit) ? grid.TankPath(start, exit, true, this) : null;
        if (route == null) { GameManager.Instance.ShowHint("No clear route to the foundry."); return; }
        Undeploy(); autoRedeploy = automatic && reserved;
        path = route; pathIndex = 0; returning = true; status = "Returning";
    }

    private Vector2Int FindReturnExit(Vector2Int start)
    {
        Vector2Int center = grid.WorldCell(armory.transform.position);
        Vector2Int best = new Vector2Int(-1, -1);
        float bestDistance = float.MaxValue;
        for (int x = -4; x <= 4; x++) for (int y = -4; y <= 4; y++)
        {
            Vector2Int candidate = center + new Vector2Int(x, y);
            if (!grid.IsTankCellFree(candidate, this)) continue;
            if (grid.TankPath(start, candidate, true, this) == null) continue;
            float distance = (candidate - center).sqrMagnitude;
            if (distance < bestDistance) { bestDistance = distance; best = candidate; }
        }
        return best;
    }

    private void Update()
    {
        if (GameManager.Instance == null || (GameManager.Instance.IsGameOver || GameManager.Instance.WavePaused) || armory == null) return;
        if (autoRedeploy && reserved && model == null && serviceRounds == 0 && Time.time >= nextRedeployAttempt)
        {
            nextRedeployAttempt = Time.time + 1f;
            if (OrderDestination(reservedCell)) autoRedeploy = false;
            else status = "Waiting for clear route";
        }
        if (GameManager.Instance.WaveActive && observedWave != GameManager.Instance.CurrentWave)
        {
            observedWave = GameManager.Instance.CurrentWave; oilAtWaveStart = oil; waveElapsed = 0f;
        }
        if (model != null && GameManager.Instance.WaveActive)
        {
            waveElapsed += Time.deltaTime;
            float usage = 1f / (armory.EnhancedOil ? 7f : 5f);
            oil = Mathf.Max(0f, oilAtWaveStart - usage * Mathf.Clamp01(waveElapsed / 60f));
            if (oil <= 0.05f && !returning) Recall(true);
        }
        if (path != null && model != null) Move();
        if (deployed && deployedHealth != null)
        {
            health = deployedHealth.CurrentHealth;
            if (Time.time >= nextShot) Fire();
        }
    }

    private void Move()
    {
        if (pathIndex < path.Count)
        {
            Vector2Int next = path[pathIndex];
            if (!(reserved && next == reservedCell) && !grid.IsTankCellFree(next, this))
            {
                status = "Blocked";
                if (!returning && reserved && Time.time >= nextRedeployAttempt)
                {
                    nextRedeployAttempt = Time.time + 1f;
                    List<Vector2Int> alternate = grid.TankPath(grid.WorldCell(model.transform.position), reservedCell, true, this);
                    if (alternate != null) { path = alternate; pathIndex = 0; status = "Moving"; }
                }
                return;
            }
            Vector3 point = grid.TankCellToWorld(next) + Vector3.up * 0.5f;
            Vector3 direction = point - model.transform.position;
            if (direction.sqrMagnitude > 0.001f) model.transform.rotation = Quaternion.LookRotation(direction);
            model.transform.position = Vector3.MoveTowards(model.transform.position, point, (armory.EnhancedTracks ? 1.25f : 1f) * Time.deltaTime);
            if (Vector3.Distance(model.transform.position, point) < 0.01f) pathIndex++;
            return;
        }
        if (returning)
        {
            Vector3 target = armory.transform.position + Vector3.up * 0.5f;
            model.transform.position = Vector3.MoveTowards(model.transform.position, target, (armory.EnhancedTracks ? 1.25f : 1f) * Time.deltaTime);
            if (Vector3.Distance(model.transform.position, target) > 0.01f) return;
            Destroy(model); model = null; path = null; returning = false;
            serviceRounds = 1; serviceStartsWave = GameManager.Instance.CurrentWave + 1; status = "Servicing";
            return;
        }
        deployedHealth = model.AddComponent<StructureHealth>();
        deployedHealth.InitializeTank(grid, reservedCell, this, health);
        if (!grid.DeployTank(reservedCell, deployedHealth, this)) { Destroy(deployedHealth); deployedHealth = null; status = "Blocked"; return; }
        deployedCell = reservedCell; deployed = true; path = null;
        status = "Deployed";
    }

    private void Fire()
    {
        EnemyHealth nearest = null; float best = 8f * 8f;
        foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            if (!enemy.CanBeTargeted) continue;
            Vector3 offset = enemy.transform.position - model.transform.position; offset.y = 0f;
            if (offset.sqrMagnitude <= best) { best = offset.sqrMagnitude; nearest = enemy; }
        }
        if (nearest == null) return;
        Vector3 impact = nearest.transform.position;
        GameSoundEmitter.PlayAt(impact, "Tank Impact");
        if (tankVisual != null) tankVisual.AimTurret(impact);
        GameSoundEmitter.PlayOn(model, "Tank Fire Unique");
        float damageMultiplier = GameManager.Instance.ResearchDamageMultiplier;
        nearest.TakeDamage((armory.Tungsten ? 225f : 160f) * damageMultiplier, EnemyDamageType.Vehicle);
        foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            if (enemy == nearest || enemy.CurrentHealth <= 0f) continue;
            Vector3 delta = enemy.transform.position - impact; delta.y = 0f;
            if (delta.sqrMagnitude <= 9f) enemy.TakeDamage(35f * damageMultiplier, EnemyDamageType.Vehicle);
        }
        nextShot = Time.time + (armory.Tungsten ? 3f : 4f) / GameManager.Instance.ResearchFireRateMultiplier;
        GameObject blast = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        blast.transform.position = new Vector3(impact.x, 0.1f, impact.z); blast.transform.localScale = new Vector3(6f, 0.12f, 6f);
        EffectColors.Apply(blast, new Color(1f, 0.45f, 0f)); Destroy(blast.GetComponent<Collider>()); Destroy(blast, 0.2f);
    }

    public void DestroyedInBattle()
    {
        Undeploy(); autoRedeploy = reserved;
        if (model != null) Destroy(model);
        model = null; path = null; health = 0f; returning = false;
        serviceRounds = 2; serviceStartsWave = GameManager.Instance.CurrentWave + 1; status = "Rebuilding";
    }

    public void CompleteWave()
    {
        if (model != null && health > 0f)
        {
            float healing = MaxHealth * (armory.EnhancedOil ? .15f : .10f);
            if (deployedHealth != null) { deployedHealth.RegenerateTank(healing); health = deployedHealth.CurrentHealth; }
            else health = Mathf.Min(MaxHealth, health + healing);
        }
        if (model != null && observedWave == GameManager.Instance.CurrentWave)
        {
            oil = Mathf.Max(0f, oilAtWaveStart - 1f / (armory.EnhancedOil ? 7f : 5f));
            if (oil <= 0.05f && !returning) Recall(true);
        }
        if (serviceRounds > 0 && GameManager.Instance.CurrentWave >= serviceStartsWave)
        {
            serviceRounds--;
            if (serviceRounds == 0) { health = MaxHealth; oil = 1f; status = "Ready"; }
        }
    }

    private void Undeploy()
    {
        if (!deployed) return;
        if (deployedHealth != null) { health = deployedHealth.CurrentHealth; grid.UndeployTank(deployedCell, deployedHealth); Destroy(deployedHealth); }
        deployedHealth = null; deployed = false;
    }

    private void CancelReservation()
    {
        if (!reserved) return;
        grid.ReleaseTankCell(reservedCell, this); reserved = false;
    }

    private void CreateModel()
    {
        model = new GameObject("Hover Tank");
        tankVisual = model.AddComponent<ArmoryTankVisual>();
        tankVisual.BuildTank();
    }

    private void OnDestroy()
    {
        Undeploy(); CancelReservation(); if (model != null) Destroy(model);
    }

    private void OnGUI()
    {
        if (model == null || Camera.main == null) return;
        Vector3 p = Camera.main.WorldToScreenPoint(model.transform.position + Vector3.up * 1.1f);
        if (p.z <= 0f) return;
        float x = p.x - 20f, y = Screen.height - p.y;
        Color old = GUI.color;
        GUI.color = Color.white; GUI.DrawTexture(new Rect(x - 1f, y + 7f, 42f, 8f), Texture2D.whiteTexture);
        if (health < MaxHealth)
        {
            GUI.color = Color.white; GUI.DrawTexture(new Rect(x - 1f, y - 1f, 42f, 8f), Texture2D.whiteTexture);
            GUI.color = Color.red; GUI.DrawTexture(new Rect(x, y, 40f, 6f), Texture2D.whiteTexture);
            GUI.color = Color.green; GUI.DrawTexture(new Rect(x, y, 40f * Mathf.Clamp01(health / MaxHealth), 6f), Texture2D.whiteTexture);
        }
        GUI.color = Color.gray; GUI.DrawTexture(new Rect(x, y + 8f, 40f, 6f), Texture2D.whiteTexture);
        GUI.color = Color.black; GUI.DrawTexture(new Rect(x, y + 8f, 40f * Mathf.Clamp01(oil), 6f), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
