using UnityEngine;

// Animated model and aiming pivot; movement and combat remain on the enemy root.
public class SpewerVisual : MonoBehaviour
{
    private Transform leftLeg, rightLeg, leftArm, rightArm, launcher;
    private Vector3 lastPosition;
    private float step;
    public Vector3 MuzzlePosition => launcher != null ? launcher.TransformPoint(0f, 0.18f, 0.55f) : transform.position;

    private void Awake()
    {
        Renderer original = GetComponent<Renderer>();
        if (original != null) original.enabled = false;
        GameObject visual = VisualPrefabLibrary.InstantiateVisual("Spewer", transform);
        if (visual == null) return;
        leftLeg = visual.transform.Find("Left leg");
        rightLeg = visual.transform.Find("Right leg");
        leftArm = visual.transform.Find("Left arm");
        rightArm = visual.transform.Find("Right arm");
        launcher = visual.transform.Find("Acid launcher pivot");
        lastPosition = transform.position;
        if (leftLeg == null || rightLeg == null || leftArm == null || rightArm == null || launcher == null)
            Debug.LogWarning("Spewer prefab is missing a limb or launcher pivot.", this);
    }

    public void AimAt(Vector3 position)
    {
        if (launcher == null) return;
        Vector3 direction = position - launcher.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f) launcher.rotation = Quaternion.LookRotation(direction);
    }

    private void LateUpdate()
    {
        if (GameManager.Instance != null && GameManager.Instance.WavePaused) return;
        if (leftLeg == null || rightLeg == null || leftArm == null || rightArm == null) return;
        float moved = Vector3.Distance(transform.position, lastPosition);
        lastPosition = transform.position;
        if (moved > 0.0001f) step += moved * 10f;
        float swing = moved > 0.0001f ? Mathf.Sin(step) * 20f : 0f;
        leftLeg.localRotation = Quaternion.Euler(swing, 0f, 30f);
        rightLeg.localRotation = Quaternion.Euler(-swing, 0f, -30f);
        leftArm.localRotation = Quaternion.Euler(-swing, 0f, 30f);
        rightArm.localRotation = Quaternion.Euler(swing, 0f, -30f);
    }
}
