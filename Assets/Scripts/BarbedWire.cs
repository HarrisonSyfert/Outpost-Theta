using System.Collections.Generic;
using UnityEngine;

public class BarbedWire : MonoBehaviour
{
    public float radius = 1.5f;
    [Range(0f, 1f)] public float speedMultiplier = 0.5f;
    public float maxDurability = 200f;
    public float wearPerSecond = 20f;
    public float Durability { get; private set; }
    private NewGridSystem grid;
    private Vector2Int cell;
    private int purchaseCost;
    private bool usedInWave;
    private float defenseResearchBonus;
    private static readonly List<BarbedWire> active = new List<BarbedWire>();

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    public void Initialize(NewGridSystem owner, Vector2Int occupiedCell, int cost, bool builtDuringWave)
    {
        grid = owner;
        cell = occupiedCell;
        if (GameManager.Instance != null) defenseResearchBonus = GameManager.Instance.ResearchDefenseBonus;
        maxDurability += defenseResearchBonus;
        Durability = maxDurability;
        purchaseCost = cost;
        usedInWave = builtDuringWave;
    }

    public void MarkWaveSurvived() => usedInWave = true;

    public void SetDefenseResearchBonus(float bonus)
    {
        if (Durability <= 0f) return;
        float fraction = Mathf.Clamp01(Durability / Mathf.Max(0.01f, maxDurability));
        maxDurability = Mathf.Max(1f, maxDurability - defenseResearchBonus + Mathf.Max(0f, bonus));
        defenseResearchBonus = Mathf.Max(0f, bonus);
        Durability = maxDurability * fraction;
    }

    public void RemoveByPlayer()
    {
        if (Durability <= 0f) return;
        int refund = Mathf.FloorToInt(purchaseCost * (usedInWave ? 0.6f : 1f) * Mathf.Clamp01(Durability / maxDurability));
        Durability = 0f;
        enabled = false;
        grid.ReleaseWireCell(cell);
        GameManager.Instance.Refund(refund);
        GameManager.Instance.ShowHint($"Removed wire. Refunded {refund} supplies.");
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (grid != null) grid.ReleaseWireCell(cell);
    }

    private void Update()
    {
        if (GameManager.Instance == null || (GameManager.Instance.IsGameOver || GameManager.Instance.WavePaused)) return;
        foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            if (enemy.CurrentHealth <= 0f) continue;
            Vector3 offset = enemy.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > radius * radius) continue;
            Durability = Mathf.Max(0f, Durability - wearPerSecond * Time.deltaTime);
            if (Durability <= 0f)
            {
                enabled = false;
                Destroy(gameObject);
            }
            break;
        }
    }

    private void OnGUI()
    {
        if (Camera.main == null || maxDurability <= 0f || Durability <= 0f || Durability >= maxDurability) return;
        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 0.8f);
        if (screen.z <= 0f) return;

        const float width = 38f;
        const float height = 6f;
        float x = screen.x - width / 2f;
        float y = Screen.height - screen.y;
        float fraction = Mathf.Clamp01(Durability / maxDurability);
        Color previousColor = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(x - 1f, y - 1f, width + 2f, height + 2f), Texture2D.whiteTexture);
        GUI.color = Color.Lerp(Color.red, Color.green, fraction);
        GUI.DrawTexture(new Rect(x, y, width * fraction, height), Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    public static float SpeedMultiplierAt(Vector3 position)
    {
        float multiplier = 1f;
        foreach (BarbedWire wire in active)
        {
            Vector3 offset = position - wire.transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= wire.radius * wire.radius)
                multiplier = Mathf.Min(multiplier, wire.speedMultiplier);
        }
        return multiplier;
    }

    private void Start()
    {
        gameObject.AddComponent<FieldDefenseVisual>().BuildWire();
    }
}
