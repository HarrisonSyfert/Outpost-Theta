using UnityEngine;

// The editable stalker prefab supplies the model; combat stays on the enemy root.
public class StealthStalkerVisual : MonoBehaviour
{
    private Transform leftLeg, rightLeg, leftArm, rightArm;
    private Vector3 lastPosition;
    private float step;
    private Renderer[] cloakRenderers;
    private Color[] baseColors;
    private MaterialPropertyBlock cloakProperties;
    private EnemyHealth health;
    private bool lastMarked;
    private bool cloakInitialized;

    private void Awake()
    {
        Renderer original = GetComponent<Renderer>();
        if (original != null) original.enabled = false;
        GameObject visual = VisualPrefabLibrary.InstantiateVisual("StealthStalker", transform);
        if (visual == null) return;
        cloakRenderers = visual.GetComponentsInChildren<Renderer>();
        baseColors = new Color[cloakRenderers.Length];
        cloakProperties = new MaterialPropertyBlock();
        for (int i = 0; i < cloakRenderers.Length; i++)
        {
            Material material = cloakRenderers[i].sharedMaterial;
            baseColors[i] = material != null && material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
        }
        leftLeg = visual.transform.Find("Left leg");
        rightLeg = visual.transform.Find("Right leg");
        leftArm = visual.transform.Find("Left arm");
        rightArm = visual.transform.Find("Right arm");
        lastPosition = transform.position;
        if (leftLeg == null || rightLeg == null || leftArm == null || rightArm == null)
            Debug.LogWarning("Stealth Stalker prefab is missing one or more limb pivots.", this);
    }

    private void LateUpdate()
    {
        if (GameManager.Instance != null && GameManager.Instance.WavePaused) return;
        if (health == null) health = GetComponent<EnemyHealth>();
        bool marked = health != null && health.IsMarked;
        if (!cloakInitialized || marked != lastMarked)
        {
            UpdateCloak(marked);
            lastMarked = marked;
            cloakInitialized = true;
        }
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

    private void UpdateCloak(bool marked)
    {
        if (cloakRenderers == null || cloakProperties == null) return;
        for (int i = 0; i < cloakRenderers.Length; i++)
        {
            if (cloakRenderers[i] == null) continue;
            Color color = baseColors[i];
            color.a = marked ? 0.65f : 0.22f;
            cloakRenderers[i].GetPropertyBlock(cloakProperties);
            cloakProperties.SetColor("_BaseColor", color);
            cloakProperties.SetColor("_Color", color);
            cloakRenderers[i].SetPropertyBlock(cloakProperties);
        }
    }
}
