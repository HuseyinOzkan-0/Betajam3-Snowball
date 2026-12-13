using UnityEngine;
using UnityEngine.InputSystem;

public class Character : MonoBehaviour
{
    public float MovementSpeed = 5f;
    public int coinCount;
    private float UpgradeMovementSpeed = 1.0f;

    [Header("Upgrade stats")]
    [Tooltip("Snowballs inside this radius fly to the player. 0 = no magnet.")]
    public float pickupRadius = 0f;
    [Tooltip("Snowball Bag upgrade: chance to get one extra snowball on every pickup.")]
    [Range(0f, 1f)]
    public float bonusSnowballChance = 0f;

    [Header("Screen bounds")]
    public bool stayOnScreen = true;
    public float screenMargin = 0.7f;

    private Rigidbody2D rb;
    private Vector2 movement;
    private PlayerHealth health;
    private bool touchingBarrier;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<PlayerHealth>();
        // Smooth movement between physics steps, so the following camera doesn't jitter.
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            movement = Vector2.zero;
            return;
        }

        movement = Vector2.zero;

        // WASD or the arrow keys.
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
        {
            movement.y += 1f;
        }

        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
        {
            movement.y -= 1f;
        }

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
        {
            movement.x -= 1f;
        }

        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
        {
            movement.x += 1f;
        }

        movement = movement.normalized;

        // Footsteps while walking; silent when paused (menus) or dead.
        bool walking = movement != Vector2.zero && Time.timeScale > 0f && (health == null || !health.IsDead);
        GameAudio.SetFootsteps(walking);
    }

    void FixedUpdate()
    {
        rb.linearVelocity = movement * MovementSpeed * UpgradeMovementSpeed;

        if (stayOnScreen)
        {
            KeepOnScreen();
        }
    }

    // Keep the player inside the map (or inside the camera view if there is no map).
    private void KeepOnScreen()
    {
        Vector2 center;
        float halfWidth;
        float halfHeight;

        if (CameraFit.TryGetMapBounds(out Bounds map))
        {
            center = map.center;
            halfWidth = map.extents.x - screenMargin;
            halfHeight = map.extents.y - screenMargin;
        }
        else
        {
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic)
            {
                return;
            }

            center = cam.transform.position;
            halfHeight = cam.orthographicSize - screenMargin;
            halfWidth = cam.orthographicSize * cam.aspect - screenMargin;
        }

        Vector2 position = rb.position;
        Vector2 clamped = new Vector2(
            Mathf.Clamp(position.x, center.x - halfWidth, center.x + halfWidth),
            Mathf.Clamp(position.y, center.y - halfHeight, center.y + halfHeight));

        bool atBarrier = clamped != position;
        if (atBarrier)
        {
            rb.position = clamped;

            // Bump sound once when walking into the edge, not every frame while pushing.
            if (!touchingBarrier)
            {
                GameAudio.Play(Sound.BarrierHit);
            }
        }

        touchingBarrier = atBarrier;
    }

    public void CollectCoin(int amount)
    {
        coinCount += amount;
        if (bonusSnowballChance > 0f && Random.value < bonusSnowballChance)
        {
            coinCount++;
        }
    }

    // Returns false (and spends nothing) if the player doesn't have enough.
    public bool SpendCoins(int amount)
    {
        if (amount <= 0 || coinCount < amount)
        {
            return false;
        }

        coinCount -= amount;
        return true;
    }

    public void AddMovementSpeedMultiplier(float amount)
    {
        UpgradeMovementSpeed += amount;
    }
}