using UnityEngine;

public class HeadquartersVisual : MonoBehaviour
{
    private void Awake()
    {
        Renderer original = GetComponent<Renderer>();
        if (original != null) original.enabled = false;
        VisualPrefabLibrary.InstantiateVisual("Headquarters", transform);
    }
}
