using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    // Every living enemy, used for spacing, auto-aim and projectile hits.
    private static readonly List<Enemy> allEnemies = new List<Enemy>();
    public static IReadOnlyList<Enemy> All => allEnemies;

    // Fired when an enemy is defeated by the player (not when a wave clears leftovers).
    public static event System.Action<Enemy> Killed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        allEnemies.Clear();
        Killed = null;
    }

    public string typeName = "Elf";
    public bool isBoss;
    public float health = 100f;
    public GameObject coinPrefab;
    [Range(0f, 100f)]
    public float coinDropChance = 25f;
    [Min(1)]
    public int coinDropCount = 1;
    public GameObject followTarget;
    public float moveSpeed = 3f;
    [Min(0f)]
    public float stoppingDistance = 1.5f;

    [Header("Attack")]
    public float attackDamage = 6f;
    [Tooltip("Seconds between attacks.")]
    [Min(0.05f)]
    public float attackCooldown = 1f;
    [Tooltip("Extra distance on top of the stopping distance where the enemy can still hit.")]
    [Min(0f)]
    public float attackRangePadding = 0.3f;

    [Header("Getting hit")]
    [Tooltip("How close a projectile must get to hit this enemy (scales with the enemy's size).")]
    public float hitRadius = 0.45f;
    public Color hitFlashColor = new Color(1f, 0.3f, 0.3f);

    [Header("Spacing between enemies")]
    [Tooltip("Enemies try to stay at least this far from each other.")]
    [Min(0f)]
    public float separationDistance = 1f;
    [Tooltip("How hard enemies push away from each other, relative to their move speed.")]
    [Min(0f)]
    public float separationStrength = 1.5f;

    [Header("Dash (set by the enemy type)")]
    public bool canDash;
    public float dashTriggerDistance = 5f;
    public float dashWarning = 0.75f;
    public float dashSpeed = 12f;
    public float dashDistance = 6.5f;
    public float dashDamage = 15f;
    public float dashCooldown = 3f;

    [Header("Ranged (set by the enemy type)")]
    public bool isRanged;
    public float throwRange = 7f;
    public float keepDistance = 4.5f;
    public float projectileSpeed = 6f;
    public float projectileSize = 0.45f;
    public float throwWindup = 0.35f;

    [Tooltip("Room this enemy takes in the wave's Max Alive (set by the enemy type).")]
    public float crowdWeight = 1f;

    [Header("Slowed by Frostbite")]
    public Color slowedTint = new Color(0.55f, 0.8f, 1f);

    public float MaxHealth { get; private set; }
    public bool IsDead => isDead;
    public float HitRadius => hitRadius * Mathf.Abs(transform.localScale.x);

    private bool isDead;
    private float attackTimer;
    private float flashTimer;
    private Color baseColor = Color.white;
    private SpriteRenderer spriteRenderer;
    private EnemyAnimation enemyAnimation;
    private PlayerHealth targetHealth;
    private GameObject cachedTarget;

    private enum DashState { None, Warning, Dashing }
    private DashState dashState;
    private float dashTimer;      // cooldown, or time left in the warning
    private float dashLeft;       // distance left to travel
    private bool dashHit;
    private Vector3 dashDirection;
    private SpriteRenderer alert;

    private float windupLeft = -1f; // > 0 while getting ready to throw
    private float slowAmount;
    private float slowTimer;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        enemyAnimation = GetComponent<EnemyAnimation>();
        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
        }

        MaxHealth = health;
    }

    void OnEnable()
    {
        allEnemies.Add(this);
    }

    void OnDisable()
    {
        allEnemies.Remove(this);
    }

    // Turns this enemy into one of the wave enemy types.
    public void ApplyType(EnemyType type)
    {
        typeName = type.name;
        isBoss = type.isBoss;
        health = type.health;
        MaxHealth = type.health;
        moveSpeed = type.moveSpeed;
        attackDamage = type.damage;
        attackCooldown = type.attackCooldown;
        coinDropChance = type.coinDropChance;
        coinDropCount = Mathf.Max(1, type.coinDropCount);
        transform.localScale = Vector3.one * type.scale;
        stoppingDistance *= Mathf.Max(1f, type.scale * 0.8f);
        separationDistance *= type.scale;

        if (type.hitRadius > 0f)
        {
            hitRadius = type.hitRadius;
        }

        baseColor = type.tint;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = baseColor;
            if (type.sprite != null)
            {
                spriteRenderer.sprite = type.sprite;
            }
        }

        if (type.animator != null)
        {
            Animator animator = GetComponent<Animator>();
            if (animator != null)
            {
                animator.runtimeAnimatorController = type.animator;
            }
        }

        if (enemyAnimation != null)
        {
            enemyAnimation.artFacesLeft = type.artFacesLeft;
        }

        canDash = type.canDash;
        dashTriggerDistance = type.dashTriggerDistance;
        dashWarning = type.dashWarning;
        dashSpeed = type.dashSpeed;
        dashDistance = type.dashDistance;
        dashDamage = type.dashDamage;
        dashCooldown = type.dashCooldown;
        dashTimer = 1f; // don't dash the moment it spawns

        isRanged = type.isRanged;
        throwRange = type.throwRange;
        keepDistance = type.keepDistance;
        projectileSpeed = type.projectileSpeed;
        projectileSize = type.projectileSize;
        throwWindup = type.throwWindup;
        crowdWeight = type.crowdWeight;
        if (isRanged)
        {
            attackTimer = Random.Range(0.8f, 1.6f); // first throw shortly after arriving
        }
    }

    // Wave and adaptive-difficulty health scaling, applied right after spawning.
    public void ScaleHealth(float multiplier)
    {
        if (multiplier > 0f)
        {
            health *= multiplier;
            MaxHealth *= multiplier;
        }
    }

    // Wave damage scaling for melee hits, dashes and thrown ornaments.
    public void ScaleDamage(float multiplier)
    {
        if (multiplier > 0f)
        {
            attackDamage *= multiplier;
            dashDamage *= multiplier;
        }
    }

    // Frostbite: slower for a few seconds. A stronger slow replaces a weaker one.
    public void ApplySlow(float amount, float duration)
    {
        if (isDead || amount <= 0f)
        {
            return;
        }

        slowAmount = Mathf.Max(slowTimer > 0f ? slowAmount : 0f, Mathf.Clamp01(amount));
        slowTimer = Mathf.Max(slowTimer, duration);
    }

    private float SlowFactor => slowTimer > 0f ? 1f - slowAmount : 1f;

    public void TakeDamage(float damage)
    {
        if (isDead || damage <= 0f)
        {
            return;
        }

        health -= damage;
        flashTimer = 0.08f;
        if (health <= 0f)
        {
            Die();
        }
    }

    void Update()
    {
        if (isDead)
        {
            return;
        }

        flashTimer -= Time.deltaTime;
        slowTimer -= Time.deltaTime;
        attackTimer -= Time.deltaTime;
        UpdateColor();

        if (dashState == DashState.Warning)
        {
            UpdateWarning();
            return;
        }

        if (dashState == DashState.Dashing)
        {
            UpdateDash();
            return;
        }

        dashTimer -= Time.deltaTime;
        float speed = Mathf.Max(0f, moveSpeed) * SlowFactor;
        if (isRanged)
        {
            UpdateRanged(speed);
            return;
        }

        Vector3 movement = Vector3.zero;

        if (followTarget != null)
        {
            Vector3 toTarget = followTarget.transform.position - transform.position;
            toTarget.z = 0f;
            float distanceToTarget = toTarget.magnitude;
            float desiredDistance = Mathf.Max(0f, stoppingDistance);

            if (canDash && dashTimer <= 0f && distanceToTarget <= dashTriggerDistance &&
                distanceToTarget > desiredDistance + attackRangePadding)
            {
                StartWarning(toTarget / distanceToTarget);
                return;
            }

            if (distanceToTarget > desiredDistance)
            {
                float step = Mathf.Min(speed * Time.deltaTime, distanceToTarget - desiredDistance);
                movement += toTarget / distanceToTarget * step;
            }

            if (distanceToTarget <= desiredDistance + attackRangePadding && attackTimer <= 0f)
            {
                Attack();
            }
        }

        movement += GetSeparation() * speed * separationStrength * Time.deltaTime;
        transform.position += movement;
    }

    private void UpdateColor()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        Color color = slowTimer > 0f ? Color.Lerp(baseColor, baseColor * slowedTint, 0.8f) : baseColor;
        if ((dashState == DashState.Warning || windupLeft > 0f) && Mathf.Repeat(Time.time * 10f, 1f) < 0.5f)
        {
            color = Color.Lerp(color, new Color(1f, 0.35f, 0.3f), 0.6f); // blink red while winding up
        }

        if (flashTimer > 0f)
        {
            color = hitFlashColor;
        }

        spriteRenderer.color = color;
    }

    // Stays between Keep Distance and Throw Range, stops to wind up, then throws an ornament.
    private void UpdateRanged(float speed)
    {
        Vector3 movement = Vector3.zero;
        if (followTarget != null)
        {
            Vector3 toTarget = followTarget.transform.position - transform.position;
            toTarget.z = 0f;
            float distance = toTarget.magnitude;
            Vector3 direction = distance > 0.0001f ? toTarget / distance : Vector3.right;

            if (windupLeft > 0f)
            {
                windupLeft -= Time.deltaTime;
                if (windupLeft <= 0f)
                {
                    ThrowOrnament(direction);
                }
            }
            else
            {
                if (distance > throwRange * 0.85f)
                {
                    movement += direction * speed * Time.deltaTime;
                }
                else if (distance < keepDistance)
                {
                    movement -= direction * speed * 0.8f * Time.deltaTime;
                }

                if (distance <= throwRange && attackTimer <= 0f)
                {
                    windupLeft = throwWindup;
                    if (windupLeft <= 0f)
                    {
                        ThrowOrnament(direction);
                    }
                }
            }
        }

        movement += GetSeparation() * speed * separationStrength * Time.deltaTime;
        Vector3 position = transform.position + movement;

        // Backing away must not leave the map.
        if (CameraFit.TryGetMapBounds(out Bounds map))
        {
            position.x = Mathf.Clamp(position.x, map.min.x + 0.5f, map.max.x - 0.5f);
            position.y = Mathf.Clamp(position.y, map.min.y + 0.5f, map.max.y - 0.5f);
        }

        transform.position = position;
    }

    private void ThrowOrnament(Vector3 direction)
    {
        windupLeft = -1f;
        attackTimer = attackCooldown;
        GameAudio.Play(Sound.Throw);
        Vector2 hand = transform.position + direction * 0.35f * Mathf.Abs(transform.localScale.x) + Vector3.up * 0.25f;
        EnemyProjectile.Spawn(hand, direction, projectileSpeed, attackDamage, throwRange * 1.6f, projectileSize, followTarget);
        if (enemyAnimation != null)
        {
            enemyAnimation.PlayAttack();
        }
    }

    // Stop, lock the direction and show the '!' above the head.
    private void StartWarning(Vector3 direction)
    {
        dashState = DashState.Warning;
        dashTimer = dashWarning;
        dashDirection = direction;
        ShowAlert(true);
    }

    private void UpdateWarning()
    {
        dashTimer -= Time.deltaTime;
        if (alert != null)
        {
            float pulse = 1f + 0.2f * Mathf.Sin(Time.time * 25f);
            alert.transform.localScale = alertBaseScale * pulse;
        }

        if (dashTimer > 0f)
        {
            return;
        }

        ShowAlert(false);
        dashState = DashState.Dashing;
        dashLeft = dashDistance;
        dashHit = false;
        GameAudio.Play(Sound.ElfAttack);
    }

    private void UpdateDash()
    {
        float step = Mathf.Min(dashSpeed * SlowFactor * Time.deltaTime, dashLeft);
        dashLeft -= step;
        Vector3 position = transform.position + dashDirection * step;

        // Stop at the map edge.
        if (CameraFit.TryGetMapBounds(out Bounds map))
        {
            Vector3 clamped = new Vector3(
                Mathf.Clamp(position.x, map.min.x + 0.5f, map.max.x - 0.5f),
                Mathf.Clamp(position.y, map.min.y + 0.5f, map.max.y - 0.5f),
                position.z);
            if (clamped != position)
            {
                dashLeft = 0f;
            }

            position = clamped;
        }

        transform.position = position;

        // Hit the player once if the dash passes through them.
        if (!dashHit && followTarget != null &&
            Vector2.Distance(followTarget.transform.position, position) <= HitRadius + 0.45f)
        {
            dashHit = true;
            HitTarget(dashDamage);
        }

        if (dashLeft <= 0f)
        {
            dashState = DashState.None;
            dashTimer = dashCooldown;
            attackTimer = Mathf.Max(attackTimer, 0.4f);
        }
    }

    private Vector3 alertBaseScale = Vector3.one;

    private void ShowAlert(bool show)
    {
        if (alert == null)
        {
            if (!show)
            {
                return;
            }

            GameObject go = new GameObject("Dash Alert");
            go.transform.SetParent(transform, false);
            alert = go.AddComponent<SpriteRenderer>();
            alert.sprite = SpriteUtil.Exclamation;
            alert.sortingOrder = 30;

            // About 0.6 world units tall, just above the head, whatever the enemy's size.
            float parentScale = Mathf.Max(0.01f, Mathf.Abs(transform.localScale.x));
            float spriteHeight = Mathf.Max(0.0001f, alert.sprite.bounds.size.y);
            alertBaseScale = Vector3.one * (0.6f / spriteHeight / parentScale);
            float top = spriteRenderer != null && spriteRenderer.sprite != null ? spriteRenderer.sprite.bounds.max.y : 0.8f;
            go.transform.localPosition = new Vector3(0f, top + 0.4f / parentScale, 0f);
            go.transform.localScale = alertBaseScale;
        }

        alert.gameObject.SetActive(show);
    }

    private void HitTarget(float damage)
    {
        if (cachedTarget != followTarget)
        {
            cachedTarget = followTarget;
            targetHealth = followTarget.GetComponent<PlayerHealth>();
        }

        if (targetHealth != null)
        {
            targetHealth.TakeDamage(damage);
        }
    }

    private void Attack()
    {
        attackTimer = attackCooldown;
        GameAudio.Play(Sound.ElfAttack);
        HitTarget(attackDamage);

        if (enemyAnimation != null)
        {
            enemyAnimation.PlayAttack();
        }
    }

    // Push away from enemies that are too close. Closer enemies push harder.
    private Vector3 GetSeparation()
    {
        if (separationDistance <= 0f)
        {
            return Vector3.zero;
        }

        Vector3 push = Vector3.zero;
        Vector3 myPosition = transform.position;

        foreach (Enemy other in allEnemies)
        {
            if (other == this || other.isDead)
            {
                continue;
            }

            Vector3 away = myPosition - other.transform.position;
            away.z = 0f;
            float distance = away.magnitude;
            float minDistance = Mathf.Max(separationDistance, other.separationDistance);
            if (distance >= minDistance)
            {
                continue;
            }

            // Two enemies on the exact same spot: pick a random direction to split them.
            Vector3 direction = distance > 0.0001f ? away / distance : (Vector3)Random.insideUnitCircle.normalized;
            push += direction * (1f - distance / minDistance);
        }

        return Vector3.ClampMagnitude(push, 1f);
    }

    // Removes the enemy without dropping snowballs (used when a wave ends).
    public void Despawn()
    {
        if (!isDead)
        {
            isDead = true;
            Destroy(gameObject);
        }
    }

    private void Die()
    {
        isDead = true;
        GameAudio.Play(isBoss ? Sound.Santa : Sound.ElfHurt);
        Killed?.Invoke(this);

        if (Random.Range(0f, 100f) < coinDropChance)
        {
            if (coinPrefab == null)
            {
                Debug.LogWarning("Coin drop chance triggered, but no coin prefab is assigned.", this);
            }
            else
            {
                for (int i = 0; i < coinDropCount; i++)
                {
                    Vector3 offset = coinDropCount > 1 ? (Vector3)(Random.insideUnitCircle * 0.8f) : Vector3.zero;
                    Instantiate(coinPrefab, transform.position + offset, Quaternion.identity);
                }
            }
        }

        Destroy(gameObject);
    }
}
