using UnityEngine;

// The mini-boss keeps the normal enemy controller and animates an editable six-legged prefab.
public class SwarmEmperorVisual : MonoBehaviour
{
    private readonly Transform[] legs = new Transform[6];
    private Vector3 lastPosition;
    private float step;

    private void Awake()
    {
        Renderer original = GetComponent<Renderer>();
        if (original != null) original.enabled = false;
        GameObject visual = VisualPrefabLibrary.InstantiateVisual("SwarmEmperor", transform);
        if (visual == null) return;
        visual.transform.localScale = Vector3.one * 1.45f;
        visual.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        string[] names = { "Left front leg", "Right front leg", "Left middle leg", "Right middle leg", "Left rear leg", "Right rear leg" };
        for (int i = 0; i < legs.Length; i++)
        {
            legs[i] = visual.transform.Find(names[i]);
            if (legs[i] == null) Debug.LogWarning($"Swarm Emperor prefab is missing {names[i]}.", this);
        }
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (GameManager.Instance != null && GameManager.Instance.WavePaused) return;
        float moved = Vector3.Distance(transform.position, lastPosition);
        lastPosition = transform.position;
        if (moved > 0.0001f) step += moved * 5f;
        float swing = moved > 0.0001f ? Mathf.Sin(step) * 16f : 0f;
        for (int i = 0; i < legs.Length; i++)
        {
            if (legs[i] == null) continue;
            float phase = (i == 0 || i == 3 || i == 4) ? 1f : -1f;
            legs[i].localRotation = Quaternion.Euler(swing * phase, 0f, 0f);
        }
    }
}
