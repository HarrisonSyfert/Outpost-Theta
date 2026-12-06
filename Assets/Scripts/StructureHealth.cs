using UnityEngine;

public class StructureHealth : MonoBehaviour
{
    public float MaxHealth { get; private set; }
    public float CurrentHealth { get; private set; }
    public bool Repairable { get; private set; }
    public TowerType Type { get; private set; }
    public Vector2Int FootprintSize { get; private set; }
    private int purchaseCost;
    private bool usedInWave;
    private NewGridSystem grid;
    private Vector2Int cell;
    private TankUnit tank;
    private float defenseResearchBonus;

    public void Initialize(NewGridSystem owner, Vector2Int occupiedCell, float maxHealth, bool repairable, TowerType type, Vector2Int footprintSize, int cost, bool builtDuringWave)
    {
        grid = owner;
        cell = occupiedCell;
        MaxHealth = maxHealth;
        CurrentHealth = maxHealth;
        Repairable = repairable;
        Type = type;
        defenseResearchBonus = type == TowerType.Barricade && GameManager.Instance != null ? GameManager.Instance.ResearchDefenseBonus : 0f;
        FootprintSize = footprintSize;
        purchaseCost = cost;
        usedInWave = builtDuringWave;
    }

    public void MarkWaveSurvived() => usedInWave = true;

    public void SetDefenseResearchBonus(float bonus)
    {
        if (Type != TowerType.Barricade || CurrentHealth <= 0f) return;
        float fraction = Mathf.Clamp01(CurrentHealth / Mathf.Max(0.01f, MaxHealth));
        MaxHealth = Mathf.Max(1f, MaxHealth - defenseResearchBonus + Mathf.Max(0f, bonus));
        defenseResearchBonus = Mathf.Max(0f, bonus);
        CurrentHealth = MaxHealth * fraction;
    }

    public int RemovalRefund => Mathf.FloorToInt(purchaseCost * (usedInWave ? 0.6f : 1f) * Mathf.Clamp01(CurrentHealth / MaxHealth));

    public void RemoveByPlayer()
    {
        if (CurrentHealth <= 0f) return;
        if (tank != null) { GameManager.Instance.ShowHint("Use Recall in the armory menu to return a tank."); return; }
        int refund = RemovalRefund;
        grid.RemoveStructure(cell, this);
        CurrentHealth = 0f;
        GameManager.Instance.Refund(refund);
        GameManager.Instance.ShowHint($"Removed structure. Refunded {refund} supplies.");
        Destroy(gameObject);
    }

    public void TakeDamage(float damage)
    {
        if (CurrentHealth <= 0f) return;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - Mathf.Max(0f, damage));
        if (CurrentHealth <= 0f)
        {
            if (tank != null) { tank.DestroyedInBattle(); return; }
            grid.RemoveStructure(cell, this);
            Destroy(gameObject);
        }
    }

    public void InitializeTank(NewGridSystem owner, Vector2Int location, TankUnit tankUnit, float health)
    {
        grid = owner; cell = location; tank = tankUnit;
        MaxHealth = tankUnit.MaxHealth; CurrentHealth = health; Repairable = false; Type = TowerType.Tank; FootprintSize = Vector2Int.one;
    }

    public void UpgradeTankHealth(float newMax)
    {
        if (tank == null || CurrentHealth <= 0f || newMax <= MaxHealth) return;
        CurrentHealth = Mathf.Min(newMax, CurrentHealth + newMax - MaxHealth);
        MaxHealth = newMax;
    }

    public void RegenerateTank(float amount)
    {
        if (tank != null && CurrentHealth > 0f) CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + Mathf.Max(0f, amount));
    }

    public void Repair(float amount)
    {
        if (Repairable && CurrentHealth > 0f)
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + Mathf.Max(0f, amount));
    }

    private void OnGUI()
    {
        if (tank != null || Camera.main == null || CurrentHealth <= 0f || CurrentHealth >= MaxHealth) return;
        Vector3 point = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.2f);
        if (point.z <= 0f) return;
        float fraction = CurrentHealth / MaxHealth;
        Color previous = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(point.x - 20f, Screen.height - point.y - 1f, 40f, 8f), Texture2D.whiteTexture);
        GUI.color = Color.Lerp(Color.red, Color.green, fraction);
        GUI.DrawTexture(new Rect(point.x - 19f, Screen.height - point.y, 38f * fraction, 6f), Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
