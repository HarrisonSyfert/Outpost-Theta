using UnityEngine;

public class SupportBuildingVisual : MonoBehaviour
{
    public void Build(TowerType type)
    {
        Renderer original = GetComponent<Renderer>();
        if (original != null) original.enabled = false;
        VisualPrefabLibrary.InstantiateVisual(type.ToString(), transform);
    }
}
