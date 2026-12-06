using UnityEngine;

public class ArmoryTankVisual : MonoBehaviour
{
    private Transform turret;
    public void BuildArmory()
    {
        Renderer original = GetComponent<Renderer>();
        if (original != null) original.enabled = false;
        VisualPrefabLibrary.InstantiateVisual("Armory", transform);
    }
    public void BuildTank()
    {
        GameObject visual = VisualPrefabLibrary.InstantiateVisual("Tank", transform);
        if (visual == null) return;
        turret = visual.transform.Find("Turret pivot");
        if (turret == null) Debug.LogWarning("Tank prefab is missing its Turret pivot.", this);
    }
    public void AimTurret(Vector3 target)
    {
        if (turret == null) return;
        Vector3 direction = target - turret.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f) turret.rotation = Quaternion.LookRotation(direction);
    }
}
