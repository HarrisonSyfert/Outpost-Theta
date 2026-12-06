using UnityEngine;

// Shows the current spawn cell without adding colliders or blocking gameplay.
public class EnemySpawnIndicator : MonoBehaviour
{
    private NewGridSystem grid;
    private Transform marker;
    private LineRenderer ring, arrow;
    private Material markerMaterial;
    private GUIStyle labelStyle;
    private static readonly Color MarkerColor = new Color(1f, 0.38f, 0.16f, 0.95f);

    public void Initialize(NewGridSystem battlefield)
    {
        grid = battlefield;
        GameObject markerObject = new GameObject("Enemy Spawn Indicator");
        markerObject.transform.SetParent(transform, false);
        marker = markerObject.transform;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) { Debug.LogWarning("No compatible shader found for the enemy spawn indicator."); return; }
        markerMaterial = new Material(shader) { name = "Enemy spawn indicator" };
        ring = CreateLine("Spawn ring", 41, true);
        arrow = CreateLine("Entry direction", 4, false);
        RefreshGeometry();
    }

    private LineRenderer CreateLine(string name, int positions, bool loop)
    {
        GameObject lineObject = new GameObject(name);
        lineObject.transform.SetParent(marker, false);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = loop;
        line.positionCount = positions;
        line.sharedMaterial = markerMaterial;
        line.startColor = line.endColor = MarkerColor;
        line.startWidth = line.endWidth = 0.055f;
        line.numCapVertices = 3;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    private void LateUpdate()
    {
        if (grid == null || marker == null) return;
        bool valid = grid.IsInBounds(grid.spawnCell);
        marker.gameObject.SetActive(valid);
        if (valid) RefreshGeometry();
    }

    private void RefreshGeometry()
    {
        if (grid == null || marker == null || ring == null || arrow == null) return;
        float size = Mathf.Max(0.1f, grid.gridSize);
        marker.position = grid.CellToWorld(grid.spawnCell) + Vector3.up * 0.08f;
        float radius = size * 0.43f;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / (ring.positionCount - 1);
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }
        Vector3 direction = grid.CellToWorld(grid.goalCell) - grid.CellToWorld(grid.spawnCell);
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) direction = Vector3.forward;
        direction.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, direction);
        Vector3 tip = direction * size * 0.31f;
        Vector3 tail = -direction * size * 0.22f;
        arrow.SetPosition(0, tail);
        arrow.SetPosition(1, tip);
        arrow.SetPosition(2, tip - direction * size * 0.19f + side * size * 0.15f);
        arrow.SetPosition(3, tip - direction * size * 0.19f - side * size * 0.15f);
    }

    private void OnGUI()
    {
        if (grid == null || marker == null || !marker.gameObject.activeInHierarchy || Camera.main == null) return;
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 12 };
            labelStyle.normal.textColor = new Color(1f, 0.65f, 0.40f);
        }
        Vector3 projected = Camera.main.WorldToScreenPoint(marker.position + Vector3.up * 0.35f);
        bool onscreen = projected.z > 0f && projected.x >= 60f && projected.x <= Screen.width - 60f && projected.y >= 35f && projected.y <= Screen.height - 35f;
        if (onscreen)
        {
            GUI.Label(new Rect(projected.x - 65f, Screen.height - projected.y - 24f, 130f, 22f), "ENEMY SPAWN", labelStyle);
            return;
        }
        // Point toward the spawn when it is outside the view, including behind the camera.
        Vector2 direction = new Vector2(projected.x - Screen.width * 0.5f, Screen.height * 0.5f - projected.y);
        if (projected.z < 0f) direction = -direction;
        if (direction.sqrMagnitude < 0.001f) direction = Vector2.up;
        float halfWidth = Mathf.Max(1f, Screen.width * 0.5f - 80f);
        float halfHeight = Mathf.Max(1f, Screen.height * 0.5f - 35f);
        float scale = Mathf.Min(halfWidth / Mathf.Max(0.001f, Mathf.Abs(direction.x)), halfHeight / Mathf.Max(0.001f, Mathf.Abs(direction.y)));
        Vector2 position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) + direction * scale;
        GUI.Label(new Rect(position.x - 65f, position.y - 11f, 130f, 22f), "ENEMY SPAWN", labelStyle);
    }

    private void OnDestroy()
    {
        if (markerMaterial != null) Destroy(markerMaterial);
    }
}
