using UnityEngine;

public class RifleNestVisual : MonoBehaviour
{
    private Transform riflePivot;
    public Vector3 MuzzlePosition => riflePivot != null ? riflePivot.TransformPoint(0.1f, 0.22f, 0.48f) : transform.position + Vector3.up * 0.65f;
    private void Awake()
    {
        Renderer original = GetComponent<Renderer>();
        if (original != null) original.enabled = false;
        GameObject visual = VisualPrefabLibrary.InstantiateVisual("Rifle", transform);
        if (visual == null) return;
        riflePivot = visual.transform.Find("Rifle and soldier");
        if (riflePivot == null) Debug.LogWarning("Rifle prefab is missing its Rifle and soldier pivot.", this);
    }
    public void AimAt(Vector3 target)
    {
        if (riflePivot == null) return;
        Vector3 direction = target - riflePivot.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f) riflePivot.rotation = Quaternion.LookRotation(direction);
    }
}
