using UnityEngine;

// Sizes the map and moves the camera:
// - The map is scaled to Map Height In Units, whatever the image's resolution.
//   A bigger (higher resolution) map image therefore looks sharper, not bigger.
// - The camera always shows View Height units at the window's aspect ratio,
//   follows the target (the player) and never shows anything outside the map.
// Works in the editor too, so the Scene and Game views match the game.
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    public static CameraFit Instance { get; private set; }

    public SpriteRenderer map;
    [Tooltip("Height of the whole map in world units. The camera shows View Height of it.")]
    public float mapHeightInUnits = 15f;

    [Header("Camera")]
    [Tooltip("How many world units tall the view is (10 = the old full-map view). Keep this to keep characters the same size on screen.")]
    public float viewHeight = 10f;
    [Tooltip("Who the camera follows. Found automatically (the Player) if empty.")]
    public Transform target;
    [Tooltip("Higher = the camera catches up with the player faster.")]
    public float followSharpness = 8f;

    private Camera cam;

    void OnEnable()
    {
        Instance = this;
    }

    void OnDisable()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // The map's world rectangle, used to keep the player and spawns inside it.
    public static bool TryGetMapBounds(out Bounds bounds)
    {
        if (Instance != null && Instance.map != null && Instance.map.sprite != null)
        {
            bounds = Instance.map.bounds;
            return true;
        }

        bounds = default;
        return false;
    }

    void LateUpdate()
    {
        if (map == null || map.sprite == null)
        {
            return;
        }

        if (cam == null)
        {
            cam = GetComponent<Camera>();
        }

        if (target == null)
        {
            Character player = FindAnyObjectByType<Character>();
            if (player != null)
            {
                target = player.transform;
            }
        }

        ScaleMap();

        // View size: View Height at this aspect, shrunk if the map is smaller than that.
        Bounds bounds = map.bounds;
        float aspect = Mathf.Max(0.01f, cam.aspect);
        float halfHeight = Mathf.Min(viewHeight * 0.5f, bounds.extents.y, bounds.extents.x / aspect);
        float halfWidth = halfHeight * aspect;
        cam.orthographic = true;
        cam.orthographicSize = halfHeight;

        // Follow the target, but stop at the map edges.
        Vector3 desired = target != null ? target.position : bounds.center;
        desired.x = Mathf.Clamp(desired.x, bounds.min.x + halfWidth, bounds.max.x - halfWidth);
        desired.y = Mathf.Clamp(desired.y, bounds.min.y + halfHeight, bounds.max.y - halfHeight);
        desired.z = transform.position.z;

        if (Application.isPlaying)
        {
            float blend = 1f - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, blend);
        }
        else
        {
            transform.position = desired;
        }
    }

    private void ScaleMap()
    {
        float spriteHeight = map.sprite.bounds.size.y;
        if (spriteHeight <= 0f || mapHeightInUnits <= 0f)
        {
            return;
        }

        float scale = mapHeightInUnits / spriteHeight;
        if (Mathf.Abs(map.transform.localScale.x - scale) > 0.0001f)
        {
            map.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
