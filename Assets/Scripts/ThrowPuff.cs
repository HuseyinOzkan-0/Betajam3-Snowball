using UnityEngine;

// The snow cloud that bursts out when the penguin throws.
// Its 12 frames are stretched to fit the weapon's time between shots, so a slow cannon
// gets a big slow puff and a fast rifle a quick one, and a puff never overlaps itself.
public class ThrowPuff : MonoBehaviour
{
    private const int FrameCount = 12;
    private static Sprite[] frames;
    private static bool loadFailed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        frames = null;
        loadFailed = false;
    }

    private SpriteRenderer spriteRenderer;
    private float duration;
    private float time;

    // Shortest and longest a puff may take. Weapons faster than the shortest skip puffs
    // (the caller only spawns a new one when the last has finished).
    public const float MinDuration = 0.3f;
    public const float MaxDuration = 0.6f;

    public static float DurationFor(float secondsBetweenShots) => Mathf.Clamp(secondsBetweenShots, MinDuration, MaxDuration);

    public static bool Spawn(Vector2 position, Vector2 direction, float duration, float size)
    {
        Sprite[] sprites = Frames;
        if (sprites == null)
        {
            return false;
        }

        GameObject go = new GameObject("Throw Puff");
        go.transform.position = position;
        // The drawn puff blows to the right; turn it to the throw direction (kept upright when throwing left).
        bool left = direction.x < 0f;
        float angle = Mathf.Atan2(direction.y, Mathf.Abs(direction.x)) * Mathf.Rad2Deg * 0.5f;
        go.transform.rotation = Quaternion.Euler(0f, 0f, left ? -angle : angle);
        go.transform.localScale = new Vector3(left ? -size : size, size, 1f);

        ThrowPuff puff = go.AddComponent<ThrowPuff>();
        puff.spriteRenderer = go.AddComponent<SpriteRenderer>();
        puff.spriteRenderer.sprite = sprites[0];
        puff.spriteRenderer.sortingOrder = 9; // just under the snowball
        puff.duration = Mathf.Max(0.05f, duration);
        return true;
    }

    private static Sprite[] Frames
    {
        get
        {
            if (frames != null || loadFailed)
            {
                return frames;
            }

            Sprite[] loaded = new Sprite[FrameCount];
            for (int i = 0; i < FrameCount; i++)
            {
                Texture2D texture = Resources.Load<Texture2D>("FX/puff_" + i);
                if (texture == null)
                {
                    Debug.LogWarning("Throw puff frames are missing from Assets/Resources/FX.");
                    loadFailed = true;
                    return null;
                }

                // 184 px frames, 1 world unit across before scaling.
                loaded[i] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            }

            frames = loaded;
            return frames;
        }
    }

    void Update()
    {
        time += Time.deltaTime;
        int frame = Mathf.FloorToInt(time / duration * FrameCount);
        if (frame >= FrameCount)
        {
            Destroy(gameObject);
            return;
        }

        spriteRenderer.sprite = frames[frame];
    }
}
