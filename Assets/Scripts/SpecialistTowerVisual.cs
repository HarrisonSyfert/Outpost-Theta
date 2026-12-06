using UnityEngine;

public class SpecialistTowerVisual : MonoBehaviour
{
    private Transform weaponPivot;
    private Vector3 muzzleOffset;
    public Vector3 MuzzlePosition => weaponPivot != null ? weaponPivot.TransformPoint(muzzleOffset) : transform.position + Vector3.up * 0.65f;
    public void Build(TowerType type)
    {
        Renderer original = GetComponent<Renderer>();
        if (original != null) original.enabled = false;
        GameObject visual = VisualPrefabLibrary.InstantiateVisual(type.ToString(), transform);
        if (visual == null) return;
        weaponPivot = visual.transform.Find("Weapon mount");
        muzzleOffset = type switch
        {
            TowerType.Sniper => new Vector3(0.1f, 0.16f, 0.55f),
            TowerType.MachineGun => new Vector3(0f, 0.15f, 0.55f),
            TowerType.Flamethrower => new Vector3(0.1f, 0.14f, 0.42f),
            TowerType.Grenade => new Vector3(0f, 0.27f, 0.39f),
            TowerType.Mortar => new Vector3(0f, 0.32f, 0.28f),
            _ => Vector3.zero
        };
        if (weaponPivot == null) Debug.LogWarning($"{type} prefab is missing its Weapon mount pivot.", this);
    }
    public void AimAt(Vector3 target)
    {
        if (weaponPivot == null) return;
        Vector3 direction = target - weaponPivot.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f) weaponPivot.rotation = Quaternion.LookRotation(direction);
    }
}
