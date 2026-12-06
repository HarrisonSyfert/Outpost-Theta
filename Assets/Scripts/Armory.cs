using System.Collections.Generic;
using UnityEngine;

public class Armory : MonoBehaviour
{
    public int Number { get; private set; }
    public string CustomName { get; set; } = "";
    public string DisplayName => string.IsNullOrWhiteSpace(CustomName) ? $"Vehicle Foundry {Number}" : $"Vehicle Foundry {Number}: {CustomName}";
    public void SetNumber(int number) { Number = number; gameObject.name = $"Vehicle Foundry {number}"; }

    private void OnGUI()
    {
        if (Camera.main == null || Number == 0) return;
        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.25f);
        if (screen.z <= 0f) return;
        GUIStyle style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        GUI.Label(new Rect(screen.x - 125f, Screen.height - screen.y - 24f, 250f, 22f), DisplayName, style);
    }
    private readonly List<TankUnit> tanks = new List<TankUnit>();
    public int TankCount => tanks.Count;
    public const int AdditionalTankCost = 5000;
    public bool Tungsten { get; private set; }
    public bool EnhancedOil { get; private set; }
    public bool EnhancedTracks { get; private set; }
    public TankUnit GetTank(int index) => tanks[index];

    private void Start() => AddTank();

    private void AddTank()
    {
        GameObject obj = new GameObject("Hover Tank " + (tanks.Count + 1));
        obj.transform.SetParent(transform, false);
        TankUnit tank = obj.AddComponent<TankUnit>();
        tank.Initialize(this, FindFirstObjectByType<NewGridSystem>());
        tanks.Add(tank);
    }

    public bool BuyTank()
    {
        if (tanks.Count >= 4 || !GameManager.Instance.TrySpend(AdditionalTankCost)) return false;
        AddTank();
        return true;
    }

    public bool BuyUpgrade(int upgrade)
    {
        if ((upgrade == 0 && Tungsten) || (upgrade == 1 && EnhancedOil) || (upgrade == 2 && EnhancedTracks)) return false;
        if (!GameManager.Instance.TrySpend(upgrade == 1 ? 2000 : 1000)) return false;
        if (upgrade == 0) Tungsten = true;
        else if (upgrade == 1) { EnhancedOil = true; foreach (TankUnit tank in tanks) if (tank != null) tank.ApplyHealthUpgrade(); }
        else EnhancedTracks = true;
        return true;
    }

    public void CompleteWave()
    {
        foreach (TankUnit tank in tanks) if (tank != null) tank.CompleteWave();
    }
}
