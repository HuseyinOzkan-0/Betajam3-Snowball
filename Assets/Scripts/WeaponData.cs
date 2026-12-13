using System;
using UnityEngine;

// One weapon's stats. Edit them on the Player's "Player Weapons" component.
[Serializable]
public class WeaponDefinition
{
    public string displayName = "Weapon";
    [TextArea]
    public string description;
    [Tooltip("Offered as a choice at the start of the game.")]
    public bool isStarter;

    [Header("Stats")]
    public float damage = 10f;
    [Tooltip("Shots per second.")]
    public float fireRate = 2f;
    [Tooltip("Projectiles fired per shot (shotgun pellets).")]
    [Min(1)]
    public int projectilesPerShot = 1;
    [Tooltip("Total cone, in degrees, the projectiles of one shot are spread over. 360 = a ring in every direction.")]
    public float spreadAngle = 0f;
    [Tooltip("Random aim error, in degrees, added to every projectile. Lower = more accurate.")]
    public float inaccuracy = 0f;
    public float projectileSpeed = 14f;
    [Tooltip("How far projectiles fly. Auto-aim only targets enemies inside this range.")]
    public float range = 9f;
    [Tooltip("How many extra enemies a projectile passes through.")]
    [Min(0)]
    public int pierce = 0;

    [Header("Special")]
    [Tooltip("Degrees per second a projectile turns toward the nearest enemy. 0 = flies straight.")]
    [Min(0f)]
    public float homing = 0f;
    [Tooltip("Explodes where it hits (or lands at the end of its range), hurting every enemy in this radius. 0 = no explosion.")]
    [Min(0f)]
    public float explosionRadius = 0f;
    [Tooltip("Damage to the other enemies in the explosion, compared to the direct hit (0.6 = 60%).")]
    [Range(0f, 1f)]
    public float explosionDamage = 0.6f;

    [Header("Look")]
    public float projectileSize = 0.25f;
    public Color projectileColor = Color.white;
    [Tooltip("Leave empty to use a plain snowball circle.")]
    public Sprite projectileSprite;
    public Sprite icon;

    [Header("Leveling (weapon upgrade cards)")]
    [Min(1)]
    public int maxLevel = 5;
    [Tooltip("Extra damage per level above 1 (0.25 = +25%).")]
    public float damagePerLevel = 0.25f;
    [Tooltip("Extra fire rate per level above 1 (0.1 = +10%).")]
    public float fireRatePerLevel = 0.1f;

    public float DamageAtLevel(int level) => damage * (1f + damagePerLevel * (level - 1));
    public float FireRateAtLevel(int level) => fireRate * (1f + fireRatePerLevel * (level - 1));

    // Rough damage per second that actually lands, for balancing: inaccurate shots and
    // shotgun pellets miss some of the time, piercing shots often hit more than one enemy.
    public float EstimatedDps(int level, float damageMultiplier, float fireRateMultiplier, int extraPierce = 0)
    {
        float hit = IsRing ? 0.3f
                  : homing > 0f ? 0.9f
                  : projectilesPerShot > 1 ? 0.6f
                  : Mathf.Max(0.4f, 1f - inaccuracy / 20f);
        float splash = explosionRadius > 0f ? 1f + 1.3f * explosionDamage : 1f; // about 1-2 extra enemies caught
        return DamageAtLevel(level) * damageMultiplier * FireRateAtLevel(level) * fireRateMultiplier *
               projectilesPerShot * hit * (1f + 0.25f * (pierce + extraPierce)) * splash;
    }

    // Fires in every direction instead of a cone.
    public bool IsRing => spreadAngle >= 359f && projectilesPerShot > 1;

    // Copies the gameplay numbers (not the look) from another weapon. Used when the balance changes.
    public void CopyBalanceFrom(WeaponDefinition d)
    {
        description = d.description; isStarter = d.isStarter;
        damage = d.damage; fireRate = d.fireRate; projectilesPerShot = d.projectilesPerShot; spreadAngle = d.spreadAngle;
        inaccuracy = d.inaccuracy; projectileSpeed = d.projectileSpeed; range = d.range; pierce = d.pierce;
        homing = d.homing; explosionRadius = d.explosionRadius; explosionDamage = d.explosionDamage;
        maxLevel = d.maxLevel; damagePerLevel = d.damagePerLevel; fireRatePerLevel = d.fireRatePerLevel;
    }

    public string AccuracyLabel => inaccuracy <= 2f ? "High" : inaccuracy <= 5f ? "Medium" : "Low";

    public static WeaponDefinition[] Defaults()
    {
        return new[]
        {
            new WeaponDefinition
            {
                displayName = "Pistol",
                description = "Precise, hard-hitting shots with long range.",
                isStarter = true,
                damage = 26f, fireRate = 2.2f, inaccuracy = 1.5f,
                projectileSpeed = 18f, range = 11f, pierce = 1,
                projectileSize = 0.28f,
            },
            new WeaponDefinition
            {
                displayName = "Auto Rifle",
                description = "Sprays fast, weak shots. Best up close.",
                isStarter = true,
                damage = 9f, fireRate = 8f, inaccuracy = 7f,
                projectileSpeed = 15f, range = 8f, pierce = 0,
                projectileSize = 0.18f,
            },
            new WeaponDefinition
            {
                displayName = "Snow Shotgun",
                description = "6 pellets in a cone. Devastating up close.",
                damage = 9f, fireRate = 1.3f, projectilesPerShot = 6, spreadAngle = 30f, inaccuracy = 3f,
                projectileSpeed = 14f, range = 6f, pierce = 0,
                projectileSize = 0.16f, projectileColor = new Color(0.85f, 0.95f, 1f),
            },
            new WeaponDefinition
            {
                displayName = "Snow Cannon",
                description = "Huge, slow snowballs that plow through enemies.",
                damage = 45f, fireRate = 0.7f, inaccuracy = 1f,
                projectileSpeed = 9f, range = 10f, pierce = 4,
                projectileSize = 0.6f, projectileColor = new Color(0.8f, 0.9f, 1f),
            },
            new WeaponDefinition
            {
                displayName = "Icicle Sniper",
                description = "A razor-sharp icicle with huge range. Slow reload.",
                damage = 45f, fireRate = 0.75f, inaccuracy = 0.5f,
                projectileSpeed = 26f, range = 14f, pierce = 3,
                projectileSize = 0.22f, projectileColor = new Color(0.6f, 0.9f, 1f),
            },
            new WeaponDefinition
            {
                displayName = "Snow Bomb",
                description = "Bursts on impact and hits every enemy around it.",
                damage = 32f, fireRate = 0.8f, inaccuracy = 2f,
                projectileSpeed = 8f, range = 8f, pierce = 0,
                explosionRadius = 1.6f, explosionDamage = 0.6f,
                projectileSize = 0.45f, projectileColor = new Color(0.75f, 0.85f, 1f),
            },
            new WeaponDefinition
            {
                displayName = "Snowflake Seekers",
                description = "3 snowflakes that curve toward enemies.",
                damage = 13f, fireRate = 1.2f, projectilesPerShot = 3, spreadAngle = 50f, inaccuracy = 4f,
                projectileSpeed = 9f, range = 9f, pierce = 0, homing = 300f,
                projectileSize = 0.2f, projectileColor = new Color(0.55f, 0.8f, 1f),
            },
            new WeaponDefinition
            {
                displayName = "Frost Nova",
                description = "Snowballs burst out in every direction.",
                damage = 14f, fireRate = 0.9f, projectilesPerShot = 10, spreadAngle = 360f,
                projectileSpeed = 10f, range = 5f, pierce = 1,
                projectileSize = 0.2f, projectileColor = new Color(0.85f, 0.95f, 1f),
            },
        };
    }
}
