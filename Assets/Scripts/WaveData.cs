using System;
using System.Collections.Generic;
using UnityEngine;

// An enemy variant. All types use the Enemy prefab; the stats, size and tint differ.
// Give each its own art later by swapping sprites/animators per type.
[Serializable]
public class EnemyType
{
    public string name = "Elf";
    public float health = 30f;
    public float moveSpeed = 2.4f;
    public float damage = 6f;
    [Min(0.05f)]
    public float attackCooldown = 1f;
    public float scale = 1f;
    public Color tint = Color.white;
    [Range(0f, 100f)]
    public float coinDropChance = 60f;
    [Min(1)]
    public int coinDropCount = 1;
    [Tooltip("Shows a big health bar at the top of the screen.")]
    public bool isBoss;
    [Tooltip("How much room this enemy takes in the wave's Max Alive. Normal enemies 1; tougher ones more, so fewer enemies are on screen while they are alive.")]
    [Min(0f)]
    public float crowdWeight = 1f;

    [Header("Own art (optional, otherwise the Enemy prefab's elf)")]
    public Sprite sprite;
    public RuntimeAnimatorController animator;
    [Tooltip("Tick if this art faces left.")]
    public bool artFacesLeft;
    [Tooltip("How close shots must get to hit it, before scaling. 0 = use the Enemy prefab's value.")]
    public float hitRadius;

    [Header("Dash (optional)")]
    [Tooltip("When the player comes within Dash Trigger Distance: stop, show a '!' alert, then charge in a straight line.")]
    public bool canDash;
    public float dashTriggerDistance = 5f;
    [Tooltip("Seconds the '!' alert shows before the dash. The direction is locked when the alert appears, so the player can sidestep.")]
    public float dashWarning = 0.75f;
    public float dashSpeed = 12f;
    public float dashDistance = 6.5f;
    public float dashDamage = 15f;
    [Tooltip("Seconds after a dash before it can dash again.")]
    public float dashCooldown = 3f;

    [Header("Ranged (optional)")]
    [Tooltip("Keeps its distance and throws ornaments (Damage, every Attack Cooldown seconds) instead of hitting up close.")]
    public bool isRanged;
    [Tooltip("Throws when the player is this close.")]
    public float throwRange = 7f;
    [Tooltip("Backs away when the player is closer than this.")]
    public float keepDistance = 4.5f;
    public float projectileSpeed = 6f;
    [Tooltip("Ornament size in world units.")]
    public float projectileSize = 0.45f;
    [Tooltip("Seconds it stands still and blinks before each throw.")]
    public float throwWindup = 0.35f;

    // Copies the gameplay numbers (not the art) from another type. Used when the balance changes.
    public void CopyBalanceFrom(EnemyType d)
    {
        health = d.health; moveSpeed = d.moveSpeed; damage = d.damage; attackCooldown = d.attackCooldown;
        scale = d.scale; coinDropChance = d.coinDropChance; coinDropCount = d.coinDropCount; isBoss = d.isBoss;
        crowdWeight = d.crowdWeight; if (d.hitRadius > 0f) hitRadius = d.hitRadius;
        canDash = d.canDash; dashTriggerDistance = d.dashTriggerDistance; dashWarning = d.dashWarning;
        dashSpeed = d.dashSpeed; dashDistance = d.dashDistance; dashDamage = d.dashDamage; dashCooldown = d.dashCooldown;
        isRanged = d.isRanged; throwRange = d.throwRange; keepDistance = d.keepDistance;
        projectileSpeed = d.projectileSpeed; projectileSize = d.projectileSize; throwWindup = d.throwWindup;
    }
}

[Serializable]
public class WaveSpawn
{
    [Tooltip("Must match an Enemy Type name.")]
    public string enemyType;
    [Tooltip("How many of this type in every round of spawns. The wave keeps repeating its mix until the snowman is finished. Bosses spawn only once.")]
    [Min(0)]
    public int count;
}

[Serializable]
public class WaveDefinition
{
    public string title = "Wave";
    [Tooltip("Snowballs the snowman needs this wave. The wave lasts until it is finished.")]
    [Min(1)]
    public int snowballsToFinish = 10;
    public List<WaveSpawn> spawns = new List<WaveSpawn>();
    [Tooltip("Seconds between spawns.")]
    [Min(0.05f)]
    public float spawnInterval = 1f;
    [Tooltip("Every non-boss enemy of this wave has this much more health (1.5 = +50%).")]
    [Min(0.1f)]
    public float healthMultiplier = 1f;
    [Tooltip("Every non-boss enemy of this wave hits this much harder (melee, dash and ornaments). Brotato-style: grows every wave.")]
    [Min(0.1f)]
    public float damageMultiplier = 1f;
    [Tooltip("Vampire Survivors-style floor: while less than this much crowd room is filled, enemies spawn right away " +
             "instead of waiting for the interval. Killing fast no longer empties the screen.")]
    [Min(0f)]
    public float minAlive = 3f;
    [Tooltip("Damage per second an average player has in this wave (Pistol alone = about 66). " +
             "With Adaptive Difficulty on, stronger players get slightly more and tougher enemies, weaker players fewer.")]
    [Min(1f)]
    public float expectedPlayerDps = 66f;
    [Tooltip("Room for enemies alive at the same time. Each enemy takes its type's Crowd Weight (normal 1, tougher ones more), so the more special enemies are alive, the fewer enemies in total.")]
    [Min(1)]
    public int maxAlive = 10;
}

public static class DefaultWaveData
{
    public static List<EnemyType> EnemyTypes()
    {
        return new List<EnemyType>
        {
            new EnemyType { name = "Elf", health = 24f, moveSpeed = 2.3f, damage = 6f, coinDropChance = 60f },
            new EnemyType { name = "Sprinter Elf", health = 16f, moveSpeed = 3.6f, damage = 4f, attackCooldown = 0.8f, scale = 0.8f,
                            tint = new Color(1f, 0.95f, 0.55f), coinDropChance = 50f },
            new EnemyType { name = "Brute Elf", health = 130f, moveSpeed = 1.5f, damage = 14f, attackCooldown = 1.4f, scale = 1.4f,
                            tint = new Color(0.85f, 0.55f, 0.55f), coinDropChance = 100f, coinDropCount = 2, crowdWeight = 2f },
            Gingerbread(),
            OrnamentThief(),
            // Art (Santa walk) is assigned by Tools > Set Up Game Art.
            // About 40 s for an average wave-5 build that also has to deal with the adds.
            new EnemyType { name = "Evil Santa", health = 4200f, moveSpeed = 2f, damage = 26f, attackCooldown = 1.3f, scale = 1.6f,
                            coinDropChance = 100f, coinDropCount = 10, isBoss = true, hitRadius = 0.65f, crowdWeight = 4f },
        };
    }

    // Slow spearman that stops, shows a '!' and then dashes at the player. Art from Tools > Set Up Game Art.
    public static EnemyType Gingerbread()
    {
        return new EnemyType
        {
            name = "Gingerbread", health = 60f, moveSpeed = 1.4f, damage = 8f, attackCooldown = 1.1f, scale = 1f,
            coinDropChance = 80f, coinDropCount = 1, crowdWeight = 2f,
            canDash = true, dashTriggerDistance = 5f, dashWarning = 0.75f, dashSpeed = 12f, dashDistance = 6.5f,
            dashDamage = 15f, dashCooldown = 3f,
        };
    }

    // Keeps away from the player and throws ornaments. Art from Tools > Set Up Game Art.
    public static EnemyType OrnamentThief()
    {
        return new EnemyType
        {
            name = "Ornament Thief", health = 36f, moveSpeed = 2f, damage = 9f, attackCooldown = 2.4f, scale = 1f,
            coinDropChance = 80f, coinDropCount = 1, crowdWeight = 2f,
            isRanged = true, throwRange = 7f, keepDistance = 4.5f, projectileSpeed = 6f, projectileSize = 0.45f, throwWindup = 0.35f,
        };
    }

    // Each wave adds one new enemy type, gets denser and needs more snowballs.
    // The counts are the mix per round; the wave repeats it until the snowman is done.
    public static List<WaveDefinition> Waves()
    {
        return new List<WaveDefinition>
        {
            // Survivors-genre balance (Brotato / Vampire Survivors rules of thumb):
            //  - enemy health grows with the player's expected damage, so time-to-kill stays about the same
            //    and upgrades are needed just to keep up (Brotato: linear HP and damage growth every wave);
            //  - enemy health arriving per second is 60% of the expected player damage in wave 1, rising to 80-85%:
            //    an average build only just keeps up, a weak one gets swarmed;
            //  - a minimum crowd is always kept on screen (Vampire Survivors), so fast killing doesn't empty it;
            //  - waves last longer each time: about 25, 30, 35, 40, 40 seconds of spawning (Brotato: 20 s + 5 s per wave).
            //   title     snowballs interval health damage player dps room min
            // (Eased ~18% after playtesting: fewer snowballs, slower spawns, less health and damage growth.)
            Wave("Wave 1", 22, 0.7f,  1.0f,  1.0f,   66f,  8, 3, ("Elf", 1)),
            Wave("Wave 2", 30, 0.54f, 1.7f,  1.2f,  115f, 10, 4, ("Elf", 3), ("Sprinter Elf", 2)),
            Wave("Wave 3", 32, 0.78f, 1.9f,  1.4f,  140f, 11, 5, ("Elf", 3), ("Sprinter Elf", 2), ("Brute Elf", 1), ("Ornament Thief", 1)),
            Wave("Wave 4", 34, 0.86f, 2.3f,  1.6f,  170f, 12, 6, ("Elf", 2), ("Sprinter Elf", 2), ("Brute Elf", 1), ("Gingerbread", 2), ("Ornament Thief", 1)),
            Wave("Wave 5", 34, 0.92f, 3.0f,  1.8f,  225f, 13, 7, ("Evil Santa", 1), ("Elf", 2), ("Sprinter Elf", 2), ("Brute Elf", 1), ("Gingerbread", 2), ("Ornament Thief", 2)),
        };
    }

    private static WaveDefinition Wave(string title, int snowballs, float interval, float health, float damage, float playerDps,
                                       int maxAlive, float minAlive, params (string type, int count)[] spawns)
    {
        WaveDefinition wave = new WaveDefinition
        {
            title = title, snowballsToFinish = snowballs, spawnInterval = interval, maxAlive = maxAlive, minAlive = minAlive,
            healthMultiplier = health, damageMultiplier = damage, expectedPlayerDps = playerDps,
        };
        foreach ((string type, int count) in spawns)
        {
            wave.spawns.Add(new WaveSpawn { enemyType = type, count = count });
        }

        return wave;
    }
}
