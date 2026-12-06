using UnityEngine;

public class FieldDefenseVisual : MonoBehaviour
{
    public void BuildBarricade() => VisualPrefabLibrary.InstantiateVisual("Barricade", transform);
    public void BuildWire() => VisualPrefabLibrary.InstantiateVisual("BarbedWire", transform);
}
