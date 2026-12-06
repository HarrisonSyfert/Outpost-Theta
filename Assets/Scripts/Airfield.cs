using System.Collections;
using UnityEngine;

// One controllable airship belongs to each launch pad. Its airspace does not block ground units.
public class Airfield : MonoBehaviour
{
    public int Number { get; private set; }
    public string CustomName { get; set; } = "";
    public string DisplayName => string.IsNullOrWhiteSpace(CustomName) ? $"Launch Pad {Number}" : $"Launch Pad {Number}: {CustomName}";
    public void SetNumber(int number) { Number = number; gameObject.name = $"Launch Pad {number}"; }
    public bool CoilGuns { get; private set; }
    public bool Warhead { get; private set; }
    public bool Thrusters { get; private set; }
    public bool EnhancedBattery { get; private set; }
    public float HealthPercent => 100f * health / MaxHealth;
    public float FuelPercent => 100f * Mathf.Clamp01(fuel);
    public string Status => status;
    public int RoundsRemaining => serviceRounds;
    public const float MaxHealth = 600f;
    private NewGridSystem grid;
    private GameObject ship;
    private Vector2Int destinationCell;
    private bool hasReservation, returning;
    private bool autoRedeploy;
    private float health = MaxHealth, fuel = 1f, fuelAtWaveStart = 1f, waveElapsed;
    private int observedWave = -1, serviceRounds, serviceStartsWave;
    private float nextGun, nextSwarm, nextWarhead;
    private string status = "Ready";
    private const float Altitude = 4f;

    private void Start() { grid = FindFirstObjectByType<NewGridSystem>(); }
    public bool BuyUpgrade(int upgrade)
    {
        if (upgrade < 0 || upgrade > 3) return false;
        if ((upgrade == 0 && CoilGuns) || (upgrade == 1 && Warhead) || (upgrade == 2 && Thrusters) || (upgrade == 3 && EnhancedBattery)) return false;
        int price = upgrade == 0 ? 500 : upgrade == 1 ? 2000 : 1000;
        if (!GameManager.Instance.TrySpend(price)) return false;
        if (upgrade == 0) CoilGuns = true;
        else if (upgrade == 1) Warhead = true;
        else if (upgrade == 2) Thrusters = true;
        else EnhancedBattery = true;
        return true;
    }
    public bool OrderDestination(Vector2Int cell)
    {
        if (grid == null || !grid.ReserveAirshipCell(cell, this)) return false;
        if (hasReservation && destinationCell != cell) grid.ReleaseAirshipCell(destinationCell, this);
        destinationCell = cell; hasReservation = true;
        if (serviceRounds > 0 || returning) { autoRedeploy = true; return true; }
        if (ship == null)
        {
            health = MaxHealth; fuel = 1f; fuelAtWaveStart = 1f; waveElapsed = 0f;
            observedWave = GameManager.Instance.CurrentWave;
            ship = new GameObject("Airship");
            ship.transform.position = transform.position + Vector3.up * Altitude;
            VisualPrefabLibrary.InstantiateVisual("Aircraft", ship.transform);
        }
        status = "Moving";
        return true;
    }
    public void Recall(bool automatic = false)
    {
        if (ship == null || returning) return;
        autoRedeploy = automatic && hasReservation; returning = true; status = "Returning";
    }
    private void Update()
    {
        if (GameManager.Instance == null || (GameManager.Instance.IsGameOver || GameManager.Instance.WavePaused)) return;
        if (GameManager.Instance.WaveActive && observedWave != GameManager.Instance.CurrentWave)
        { observedWave = GameManager.Instance.CurrentWave; fuelAtWaveStart = fuel; waveElapsed = 0f; }
        if (ship == null) return;
        if (GameManager.Instance.WaveActive)
        {
            waveElapsed += Time.deltaTime;
            fuel = Mathf.Max(0f, fuelAtWaveStart - Mathf.Clamp01(waveElapsed / 60f) / (EnhancedBattery ? 7f : 5f));
            if (fuel <= 0.05f && !returning) Recall(true);
        }
        Vector3 destination = returning ? transform.position + Vector3.up * Altitude : grid.CellToWorld(destinationCell) + Vector3.up * Altitude;
        Vector3 delta = destination - ship.transform.position;
        if (delta.sqrMagnitude > 0.01f)
        {
            ship.transform.rotation = Quaternion.LookRotation(delta.normalized);
            ship.transform.position = Vector3.MoveTowards(ship.transform.position, destination, (Thrusters ? 3f : 2.4f) * Time.deltaTime);
        }
        else if (returning)
        {
            Destroy(ship); ship = null; returning = false;
            serviceRounds = 1; serviceStartsWave = GameManager.Instance.CurrentWave + 1; status = "Servicing";
            return;
        }
        else status = "Deployed";
        EnemyHealth target = FindTarget();
        if (target == null) return;
        Vector3 facing = target.transform.position - ship.transform.position; facing.y = 0f;
        if (status == "Deployed" && facing.sqrMagnitude > 0.001f) ship.transform.rotation = Quaternion.LookRotation(facing);
        // The heavy missile is an additional weapon, with its own target and cooldown.
        // Launch it before the cannon can eliminate the only available target.
        if (Warhead && Time.time >= nextWarhead)
        {
            EnemyHealth eliteTarget = FindTarget(true);
            if (eliteTarget != null)
            {
                GameSoundEmitter.PlayOn(ship, "Heavy Missile");
                GrenadeProjectile.Launch(ship.transform.position, eliteTarget.transform.position, 150f, 4f, 1.5f, true, eliteTarget, 350f, EnemyDamageType.Vehicle);
                nextWarhead = Time.time + 30f;
            }
        }
        if (Time.time >= nextGun && (facing.sqrMagnitude < 0.001f || Vector3.Angle(ship.transform.forward, facing) <= 55f))
        {
            Vector3 targetPos = target.transform.position;
            GameSoundEmitter.PlayOn(ship, "Airship Cannon");
            target.TakeDamage(CoilGuns ? 100f : 65f, EnemyDamageType.Vehicle);
            StartCoroutine(ShowCannon(ship.transform.position + ship.transform.forward * 0.6f, targetPos));
            nextGun = Time.time + 1.2f;
        }
        if (target == null || !target.CanBeTargeted) target = FindTarget();
        if (target == null) return;
        Vector3 impact = target.transform.position;
        if (Time.time >= nextSwarm)
        {
            GameSoundEmitter.PlayOn(ship, "Rocket Salvo");
            GrenadeProjectile.Launch(ship.transform.position, impact, 45f, 2f, 1.2f, true, damageType: EnemyDamageType.Vehicle);
            GrenadeProjectile.Launch(ship.transform.position, impact + new Vector3(-1.8f, 0f, -1f), 45f, 2f, 1.4f, true, damageType: EnemyDamageType.Vehicle);
            GrenadeProjectile.Launch(ship.transform.position, impact + new Vector3(1.8f, 0f, -1f), 45f, 2f, 1.6f, true, damageType: EnemyDamageType.Vehicle);
            nextSwarm = Time.time + 15f;
        }
    }
    private EnemyHealth FindTarget(bool elitesOnly = false)
    {
        EnemyHealth best = null; float distance = 8f * 8f;
        foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            if (!enemy.CanBeTargeted || (elitesOnly && !(enemy.IsBreachBeast || enemy.IsBoss))) continue;
            Vector3 d = enemy.transform.position - ship.transform.position; d.y = 0f;
            if (d.sqrMagnitude <= distance) { distance = d.sqrMagnitude; best = enemy; }
        }
        return best;
    }
    private IEnumerator ShowCannon(Vector3 start, Vector3 end)
    {
        GameObject tracer = new GameObject("Airship Cannon");
        LineRenderer line = tracer.AddComponent<LineRenderer>();
        line.positionCount = 2; line.SetPosition(0, start); line.SetPosition(1, end);
        line.startWidth = 0.09f; line.endWidth = 0.03f;
        line.material = new Material(Shader.Find("Sprites/Default")); line.startColor = Color.cyan; line.endColor = Color.white;
        yield return new WaitForSeconds(0.1f);
        if (line != null) Destroy(line.material); if (tracer != null) Destroy(tracer);
    }
    // Reserved for future anti-air units; ordinary enemies do not call this.
    public void TakeAntiAirDamage(float damage)
    {
        if (ship == null || damage <= 0f) return;
        health = Mathf.Max(0f, health - damage);
        if (health > 0f) return;
        autoRedeploy = hasReservation; Destroy(ship); ship = null; returning = false;
        serviceRounds = 2; serviceStartsWave = GameManager.Instance.CurrentWave + 1; status = "Rebuilding";
    }
    public void CompleteWave()
    {
        if (ship != null && observedWave == GameManager.Instance.CurrentWave)
        {
            fuel = Mathf.Max(0f, fuelAtWaveStart - 1f / (EnhancedBattery ? 7f : 5f));
            if (fuel <= 0.05f && !returning) Recall(true);
        }
        if (serviceRounds > 0 && GameManager.Instance.CurrentWave >= serviceStartsWave && --serviceRounds == 0)
        { health = MaxHealth; fuel = 1f; status = "Ready"; if (autoRedeploy && hasReservation && OrderDestination(destinationCell)) autoRedeploy = false; }
    }
    private void ReleaseReservation() { if (hasReservation && grid != null) grid.ReleaseAirshipCell(destinationCell, this); hasReservation = false; }
    private void OnDestroy() { ReleaseReservation(); if (ship != null) Destroy(ship); }
    private void OnGUI()
    {
        if (Camera.main == null || Number == 0) return;
        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.25f);
        if (screen.z > 0f) GUI.Label(new Rect(screen.x - 125f, Screen.height - screen.y - 24f, 250f, 22f), DisplayName, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
        if (ship == null) return;
        screen = Camera.main.WorldToScreenPoint(ship.transform.position + Vector3.up);
        if (screen.z <= 0f) return;
        float x = screen.x - 20f, y = Screen.height - screen.y;
        Color old = GUI.color; GUI.color = Color.gray; GUI.DrawTexture(new Rect(x, y, 40, 6), Texture2D.whiteTexture);
        GUI.color = new Color(0.45f, 0.85f, 1f); GUI.DrawTexture(new Rect(x, y, 40 * Mathf.Clamp01(fuel), 6), Texture2D.whiteTexture);
        if (health < MaxHealth) { GUI.color = Color.red; GUI.DrawTexture(new Rect(x, y - 8, 40, 6), Texture2D.whiteTexture); GUI.color = Color.green; GUI.DrawTexture(new Rect(x, y - 8, 40 * health / MaxHealth, 6), Texture2D.whiteTexture); }
        GUI.color = old;
    }
}
