using UnityEngine;

// The editable crawler prefab supplies the model; movement and combat stay on the enemy root.
public class BreachBeastVisual : MonoBehaviour
{
    private Transform leftLeg, rightLeg, leftArm, rightArm;
    private Vector3 lastPosition;
    private float step;

    private void Awake()
    {
        Renderer original = GetComponent<Renderer>();
        if (original != null) original.enabled = false;
        GameObject visual = VisualPrefabLibrary.InstantiateVisual("BreachBeast", transform);
        if (visual == null) return;
        visual.transform.localScale = new Vector3(1.35f, 1.2f, 1.35f);
        visual.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        leftLeg = visual.transform.Find("Left leg");
        rightLeg = visual.transform.Find("Right leg");
        leftArm = visual.transform.Find("Left arm");
        rightArm = visual.transform.Find("Right arm");
        lastPosition = transform.position;
        if (leftLeg == null || rightLeg == null || leftArm == null || rightArm == null)
            Debug.LogWarning("Breach Beast prefab is missing one or more limb pivots.", this);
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
