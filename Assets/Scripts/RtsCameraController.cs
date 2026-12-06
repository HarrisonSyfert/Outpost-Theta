using UnityEngine;
using UnityEngine.InputSystem;

// Moves and rotates the view around a focus point constrained to the battlefield.
[RequireComponent(typeof(Camera))]
public class RtsCameraController : MonoBehaviour
{
    public float panSpeed = 12f;
    public float zoomStep = 2.5f;
    public float rotationSensitivity = 0.2f;
    public float minimumPitch = 20f;
    public float maximumPitch = 75f;
    public float minimumDistance = 8f;
    public float maximumDistance = 45f;
    public float minimumOrthographicSize = 4f;
    public float maximumOrthographicSize = 20f;

    private Camera controlledCamera;
    private NewGridSystem grid;
    private Vector3 focus;
    private float distance;
    private float groundHeight;
    private bool rotating;

    public void Initialize(NewGridSystem battlefield)
    {
        controlledCamera = GetComponent<Camera>();
        grid = battlefield;
        groundHeight = battlefield.transform.position.y;
        Ray centerRay = new Ray(transform.position, transform.forward);
        Plane ground = new Plane(Vector3.up, new Vector3(0f, groundHeight, 0f));
        if (ground.Raycast(centerRay, out float hitDistance))
        {
            distance = Mathf.Max(0.01f, hitDistance);
            focus = centerRay.GetPoint(hitDistance);
        }
        else
        {
            distance = Mathf.Clamp(20f, minimumDistance, maximumDistance);
            focus = battlefield.CellToWorld(new Vector2Int(battlefield.gridWidth / 2, battlefield.gridHeight / 2));
            focus.y = groundHeight;
        }
        // Preserve the initial scene view, including any position outside the zoom range.
        ClampFocus();
        transform.position = focus - transform.forward * distance;
    }

    private void Update()
    {
        if (grid == null || controlledCamera == null) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsEditingBuildingName || GameManager.Instance.PauseMenuOpen))
        {
            rotating = false;
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.rightButton.wasPressedThisFrame)
                rotating = GameManager.Instance == null || !GameManager.Instance.IsPointerOverBuildPanel(mouse.position.ReadValue());
            if (!mouse.rightButton.isPressed) rotating = false;
            if (rotating)
            {
                Vector2 delta = mouse.delta.ReadValue();
                Vector3 angles = transform.eulerAngles;
                float pitch = angles.x > 180f ? angles.x - 360f : angles.x;
                pitch = Mathf.Clamp(pitch - delta.y * rotationSensitivity, minimumPitch, maximumPitch);
                transform.rotation = Quaternion.Euler(pitch, angles.y + delta.x * rotationSensitivity, 0f);
            }
        }
        else rotating = false;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            Vector2 movement = new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
            if (movement.sqrMagnitude > 1f) movement.Normalize();
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
            focus += (right * movement.x + forward * movement.y) * panSpeed * Time.unscaledDeltaTime;
        }

        if (mouse != null && (GameManager.Instance == null || !GameManager.Instance.IsPointerOverBuildPanel(mouse.position.ReadValue())))
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 10f) scroll /= 120f;
            if (Mathf.Abs(scroll) > 0.001f)
            {
                if (controlledCamera.orthographic)
                    controlledCamera.orthographicSize = Mathf.Clamp(controlledCamera.orthographicSize - scroll * zoomStep, minimumOrthographicSize, maximumOrthographicSize);
                else
                    distance = Mathf.Clamp(distance - scroll * zoomStep, minimumDistance, maximumDistance);
            }
        }

        ClampFocus();
        transform.position = focus - transform.forward * distance;
    }

    private void ClampFocus()
    {
        float lastX = Mathf.Max(0, grid.gridWidth - 1) * grid.gridSize;
        float lastZ = Mathf.Max(0, grid.gridHeight - 1) * grid.gridSize;
        focus.x = Mathf.Clamp(focus.x, Mathf.Min(0f, lastX), Mathf.Max(0f, lastX));
        focus.z = Mathf.Clamp(focus.z, Mathf.Min(0f, lastZ), Mathf.Max(0f, lastZ));
        focus.y = groundHeight;
    }
}
