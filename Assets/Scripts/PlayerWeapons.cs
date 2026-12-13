using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum AimMode
{
    AutoNearest,
    Crosshair,
}

// Holds the player's weapons and fires them.
// Auto aim: every weapon fires at the nearest enemy in its range.
// Crosshair: hold the left mouse button to fire at the mouse.
public class PlayerWeapons : MonoBehaviour
{
    private const string AimModeKey = "AimMode";

    [Tooltip("Every weapon in the game. Starters are offered at the start; the rest come from upgrade cards.")]
    public List<WeaponDefinition> weaponCatalog = new List<WeaponDefinition>(WeaponDefinition.Defaults());

    [Header("Global multipliers (stat upgrade cards)")]
    public float damageMultiplier = 1f;
    [Tooltip("Double Shot upgrade: every shot is fired this many extra times, right after the first.")]
    public int extraShots = 0;
    [Tooltip("Damage of each extra Double Shot throw, compared to the first (0.6 = 60%).")]
    [Range(0.1f, 1f)]
    public float extraShotDamage = 0.6f;
    [Tooltip("Frostbite upgrade: hit enemies move this much slower (0.15 = 15%).")]
    [Range(0f, 0.9f)]
    public float slowOnHit = 0f;
    public float slowDuration = 2f;
    public float fireRateMultiplier = 1f;
    [Tooltip("Long Throw upgrade: range and projectile speed of every weapon.")]
    public float rangeMultiplier = 1f;
    [Tooltip("Piercing Icicles upgrade: every projectile passes through this many more enemies.")]
    [Min(0)]
    public int extraPierce = 0;
    [Tooltip("Big Snowballs upgrade: projectile size (and so how easily they hit).")]
    public float sizeMultiplier = 1f;
    [Tooltip("Lucky Snowflake upgrade: chance for a projectile to deal double damage.")]
    [Range(0f, 1f)]
    public float critChance = 0f;

    [Tooltip("Where shots come from, relative to the player.")]
    public Vector2 muzzleOffset = new Vector2(0f, 0.1f);

    [Header("Throw puff")]
    [Tooltip("Width of the snow cloud when throwing, in world units.")]
    public float puffSize = 0.9f;
    [Tooltip("How far in front of the penguin the cloud appears.")]
    public float puffDistance = 0.45f;

    public class OwnedWeapon
    {
        public WeaponDefinition definition;
        public int level = 1;
        public float cooldown;
        public float puffReadyTime; // when this weapon may show its next throw puff

        public bool IsMaxLevel => level >= definition.maxLevel;
    }

    private readonly List<OwnedWeapon> owned = new List<OwnedWeapon>();
    public IReadOnlyList<OwnedWeapon> Owned => owned;

    // Saved between games and changed from the pause menu.
    public static AimMode Aim
    {
        get => (AimMode)PlayerPrefs.GetInt(AimModeKey, (int)AimMode.AutoNearest);
        set => PlayerPrefs.SetInt(AimModeKey, (int)value);
    }

    public bool Owns(WeaponDefinition weapon) => owned.Exists(w => w.definition == weapon);

    public void AddWeapon(WeaponDefinition weapon)
    {
        if (weapon != null && !Owns(weapon))
        {
            owned.Add(new OwnedWeapon { definition = weapon });
        }
    }

    public void LevelUp(OwnedWeapon weapon)
    {
        if (!weapon.IsMaxLevel)
        {
            weapon.level++;
        }
    }

    public float GetDamage(OwnedWeapon weapon) => weapon.definition.DamageAtLevel(weapon.level) * damageMultiplier;
    public float GetFireRate(OwnedWeapon weapon) => weapon.definition.FireRateAtLevel(weapon.level) * fireRateMultiplier;

    public List<WeaponDefinition> Starters() => weaponCatalog.FindAll(w => w.isStarter);

    // About how much damage per second the player deals right now (used by adaptive difficulty).
    public float EstimatedDps()
    {
        float total = 0f;
        foreach (OwnedWeapon weapon in owned)
        {
            total += weapon.definition.EstimatedDps(weapon.level, damageMultiplier, fireRateMultiplier, extraPierce);
        }

        return total * (1f + extraShots * extraShotDamage) * (1f + critChance);
    }

    // Bumped when the default weapon numbers change, so a saved Player gets them once (icons and looks are kept).
    private const int CurrentBalanceVersion = 3; // 3: shorter card descriptions
    [SerializeField, HideInInspector]
    private int balanceVersion;

#if UNITY_EDITOR
    void OnValidate()
    {
        if (balanceVersion >= CurrentBalanceVersion)
        {
            return;
        }

        // Existing weapons get the new numbers; weapons added since then join the catalog
        // and use the same snowball art as the others.
        WeaponDefinition art = weaponCatalog.Find(w => w.projectileSprite != null);
        foreach (WeaponDefinition fresh in WeaponDefinition.Defaults())
        {
            WeaponDefinition saved = weaponCatalog.Find(w => w.displayName == fresh.displayName);
            if (saved != null)
            {
                saved.CopyBalanceFrom(fresh);
            }
            else
            {
                if (art != null)
                {
                    fresh.projectileSprite = art.projectileSprite;
                }

                weaponCatalog.Add(fresh);
            }
        }

        balanceVersion = CurrentBalanceVersion;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif

    void Update()
    {
        if (Time.timeScale <= 0f || owned.Count == 0)
        {
            return;
        }

        Vector2 origin = (Vector2)transform.position + muzzleOffset;
        bool crosshair = Aim == AimMode.Crosshair;
        bool triggerHeld = false;
        Vector2 mouseWorld = origin;

        if (crosshair)
        {
            Mouse mouse = Mouse.current;
            Camera cam = Camera.main;
            if (mouse != null && cam != null)
            {
                triggerHeld = mouse.leftButton.isPressed;
                mouseWorld = cam.ScreenToWorldPoint(mouse.position.ReadValue());
            }
        }

        foreach (OwnedWeapon weapon in owned)
        {
            weapon.cooldown -= Time.deltaTime;
            if (weapon.cooldown > 0f)
            {
                continue;
            }

            Vector2 direction;
            if (crosshair)
            {
                if (!triggerHeld)
                {
                    continue;
                }

                direction = mouseWorld - origin;
            }
            else
            {
                Enemy target = FindNearestEnemy(origin, weapon.definition.range * rangeMultiplier);
                if (target == null)
                {
                    continue;
                }

                direction = (Vector2)target.transform.position - origin;
            }

            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector2.right;
            }

            Fire(weapon, origin, direction.normalized);
            for (int extra = 1; extra <= extraShots; extra++)
            {
                StartCoroutine(FireLater(weapon, direction.normalized, extra * 0.09f, extraShotDamage));
            }

            weapon.cooldown = 1f / Mathf.Max(0.01f, GetFireRate(weapon));
            ShowPuff(weapon, origin, direction.normalized);
        }
    }

    // The snow cloud plays over the time until the next shot, so it fits every weapon's speed.
    // Weapons faster than the shortest puff only show one when the last has finished.
    private void ShowPuff(OwnedWeapon weapon, Vector2 origin, Vector2 direction)
    {
        if (Time.time < weapon.puffReadyTime)
        {
            return;
        }

        float duration = ThrowPuff.DurationFor(weapon.cooldown);
        float size = puffSize * Mathf.Lerp(0.8f, 1.3f, Mathf.InverseLerp(0.15f, 0.6f, weapon.definition.projectileSize));
        if (ThrowPuff.Spawn(origin + direction * puffDistance, direction, duration, size))
        {
            weapon.puffReadyTime = Time.time + duration;
        }
    }

    // The extra Double Shot throw, a moment after the first one, from wherever the penguin is then.
    private System.Collections.IEnumerator FireLater(OwnedWeapon weapon, Vector2 direction, float delay, float damageScale)
    {
        yield return new WaitForSeconds(delay);
        Fire(weapon, (Vector2)transform.position + muzzleOffset, direction, damageScale);
    }

    private void Fire(OwnedWeapon weapon, Vector2 origin, Vector2 direction, float damageScale = 1f)
    {
        WeaponDefinition def = weapon.definition;
        float damage = GetDamage(weapon) * damageScale;
        GameAudio.Play(Sound.Throw);
        float baseAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        for (int i = 0; i < def.projectilesPerShot; i++)
        {
            float spreadOffset;
            if (def.IsRing)
            {
                spreadOffset = 360f * i / def.projectilesPerShot; // evenly all around
            }
            else if (def.projectilesPerShot > 1)
            {
                spreadOffset = Mathf.Lerp(-def.spreadAngle * 0.5f, def.spreadAngle * 0.5f, i / (float)(def.projectilesPerShot - 1));
            }
            else
            {
                spreadOffset = 0f;
            }

            float angle = (baseAngle + spreadOffset + Random.Range(-def.inaccuracy, def.inaccuracy)) * Mathf.Deg2Rad;
            bool crit = critChance > 0f && Random.value < critChance;
            Projectile.Spawn(origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), def, crit ? damage * 2f : damage, this, crit);
        }
    }

    public static Enemy FindNearestEnemy(Vector2 from, float maxRange)
    {
        Enemy nearest = null;
        float bestDistance = maxRange * maxRange;
        foreach (Enemy enemy in Enemy.All)
        {
            if (enemy == null || enemy.IsDead)
            {
                continue;
            }

            float distance = ((Vector2)enemy.transform.position - from).sqrMagnitude;
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                nearest = enemy;
            }
        }

        return nearest;
    }
}
