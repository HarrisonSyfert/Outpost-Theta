using UnityEngine;

public class AirfieldVisual : MonoBehaviour
{
    public void BuildRunway()
    {
        Renderer original = GetComponent<Renderer>();
        if (original != null) original.enabled = false;
        VisualPrefabLibrary.InstantiateVisual("Airfield", transform);
    }
    public void BuildAircraft() => VisualPrefabLibrary.InstantiateVisual("Aircraft", transform);
}
