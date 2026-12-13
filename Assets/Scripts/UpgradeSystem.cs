using System;
using System.Collections.Generic;
using UnityEngine;

public enum CardKind
{
    Stat,
    NewWeapon,
    WeaponUpgrade,
}

public class UpgradeCard
{
    public CardKind kind;
    public string title;
    public string description;
    public Sprite icon;
    public Action apply;
}

// Builds the cards of the Gun Shop and the Upgrade Shop.
public static class UpgradeSystem
{
    // Gun Shop: every weapon you don't own yet (up to count).
    public static List<UpgradeCard> BuildGunShop(PlayerWeapons weapons, int count)
    {
        List<UpgradeCard> pool = new List<UpgradeCard>();
        foreach (WeaponDefinition def in weapons.weaponCatalog)
        {
            if (!weapons.Owns(def))
            {
                pool.Add(NewWeaponCard(weapons, def));
            }
        }

        List<UpgradeCard> picks = new List<UpgradeCard>();
        while (picks.Count < count && pool.Count > 0)
        {
            picks.Add(TakeRandom(pool));
        }

        return picks;
    }

    // Upgrade Shop: stat boosts and level-ups for weapons you own (at least one level-up if possible).
    public static List<UpgradeCard> BuildUpgradeShop(Character player, PlayerWeapons weapons, PlayerHealth health, int count)
    {
        List<UpgradeCard> levelUps = new List<UpgradeCard>();
        foreach (PlayerWeapons.OwnedWeapon owned in weapons.Owned)
        {
            if (!owned.IsMaxLevel)
            {
                levelUps.Add(WeaponUpgradeCard(weapons, owned));
            }
        }

        List<UpgradeCard> picks = new List<UpgradeCard>();
        if (levelUps.Count > 0)
        {
            picks.Add(TakeRandom(levelUps));
        }

        List<UpgradeCard> pool = StatCards(player, weapons, health);
        pool.AddRange(levelUps);
        while (picks.Count < count && pool.Count > 0)
        {
            picks.Add(TakeRandom(pool));
        }

        for (int i = picks.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (picks[i], picks[j]) = (picks[j], picks[i]);
        }

        return picks;
    }

    private static List<UpgradeCard> StatCards(Character player, PlayerWeapons weapons, PlayerHealth health)
    {
        List<UpgradeCard> cards = new List<UpgradeCard>
        {
            Stat("Swift Boots", "+15% movement speed", () => player.AddMovementSpeedMultiplier(0.15f)),
            Stat("Thick Coat", "+30 max health (and heals 30)", () => health.IncreaseMaxHealth(30f)),
            Stat("Sharp Ice", "+20% damage for all weapons", () => weapons.damageMultiplier += 0.2f),
            Stat("Trigger Finger", "+15% fire rate for all weapons", () => weapons.fireRateMultiplier += 0.15f),
            Stat("Snow Magnet", "Snowballs fly to you from 2.5 units further away", () => player.pickupRadius += 2.5f),
            Stat("Lucky Mitten", "+2 shop rerolls", () => GameManager.Instance?.AddRerolls(2)),
        };

        if (health.Current < health.maxHealth)
        {
            cards.Add(Stat("Hot Cocoa", "Heal 50 health", () => health.Heal(50f)));
        }

        if (weapons.extraShots < 1)
        {
            cards.Add(Stat("Double Shot", $"Every weapon throws twice per shot (second throw {weapons.extraShotDamage * 100f:0}% damage)", () => weapons.extraShots += 1));
        }

        if (weapons.slowOnHit < 0.6f)
        {
            cards.Add(Stat("Frostbite", $"Hits slow enemies by 15% for 2s (now {weapons.slowOnHit * 100f:0}%)",
                () => weapons.slowOnHit = Mathf.Min(0.6f, weapons.slowOnHit + 0.15f)));
        }

        // Each of these can be taken a few times, up to a cap.
        if (weapons.rangeMultiplier < 1.59f)
        {
            cards.Add(Stat("Long Throw", "+20% range and projectile speed for all weapons",
                () => weapons.rangeMultiplier += 0.2f));
        }

        if (weapons.extraPierce < 2)
        {
            cards.Add(Stat("Piercing Icicles", $"Every projectile passes through 1 more enemy (now +{weapons.extraPierce})",
                () => weapons.extraPierce += 1));
        }

        if (weapons.sizeMultiplier < 1.74f)
        {
            cards.Add(Stat("Big Snowballs", "+25% projectile size: easier to hit, and +10% damage",
                () => { weapons.sizeMultiplier += 0.25f; weapons.damageMultiplier += 0.1f; }));
        }

        if (weapons.critChance < 0.29f)
        {
            cards.Add(Stat("Lucky Snowflake", $"+10% chance for a shot to deal double damage (now {weapons.critChance * 100f:0}%)",
                () => weapons.critChance = Mathf.Min(0.3f, weapons.critChance + 0.1f)));
        }

        if (health.regenPerSecond < 2.9f)
        {
            cards.Add(Stat("Warm Scarf", $"Heal 1 health every second (now {health.regenPerSecond:0}/s)",
                () => health.regenPerSecond += 1f));
        }

        if (health.damageReduction < 0.44f)
        {
            cards.Add(Stat("Ice Armor", $"Take 15% less damage (now {health.damageReduction * 100f:0}%)",
                () => health.damageReduction = Mathf.Min(0.45f, health.damageReduction + 0.15f)));
        }

        if (health.healOnKill < 1.9f)
        {
            cards.Add(Stat("Snow Angel", $"Heal 1 health for every enemy you defeat (now {health.healOnKill:0})",
                () => health.healOnKill += 1f));
        }

        if (player.bonusSnowballChance < 0.49f)
        {
            cards.Add(Stat("Snowball Bag", $"25% chance to get an extra snowball on every pickup (now {player.bonusSnowballChance * 100f:0}%)",
                () => player.bonusSnowballChance = Mathf.Min(0.5f, player.bonusSnowballChance + 0.25f)));
        }

        return cards;
    }

    private static UpgradeCard Stat(string title, string description, Action apply)
    {
        return new UpgradeCard { kind = CardKind.Stat, title = title, description = description, apply = apply };
    }

    private static UpgradeCard NewWeaponCard(PlayerWeapons weapons, WeaponDefinition def)
    {
        return new UpgradeCard
        {
            kind = CardKind.NewWeapon,
            title = def.displayName,
            description = def.description + "\n\n" + WeaponStats(def, 1, weapons),
            icon = def.icon,
            apply = () => weapons.AddWeapon(def),
        };
    }

    private static UpgradeCard WeaponUpgradeCard(PlayerWeapons weapons, PlayerWeapons.OwnedWeapon owned)
    {
        WeaponDefinition def = owned.definition;
        int next = owned.level + 1;
        float damageNow = def.DamageAtLevel(owned.level) * weapons.damageMultiplier;
        float damageNext = def.DamageAtLevel(next) * weapons.damageMultiplier;
        float rateNow = def.FireRateAtLevel(owned.level) * weapons.fireRateMultiplier;
        float rateNext = def.FireRateAtLevel(next) * weapons.fireRateMultiplier;

        return new UpgradeCard
        {
            kind = CardKind.WeaponUpgrade,
            title = $"{def.displayName} Lv {next}",
            description = $"Damage {damageNow:0} → {damageNext:0}\nFire rate {rateNow:0.0} → {rateNext:0.0}/s",
            icon = def.icon,
            apply = () => weapons.LevelUp(owned),
        };
    }

    // Short stat sheet used on weapon cards.
    public static string WeaponStats(WeaponDefinition def, int level, PlayerWeapons weapons)
    {
        float damageMultiplier = weapons != null ? weapons.damageMultiplier : 1f;
        float rateMultiplier = weapons != null ? weapons.fireRateMultiplier : 1f;
        string damage = $"{def.DamageAtLevel(level) * damageMultiplier:0}";
        if (def.projectilesPerShot > 1)
        {
            damage += $" x{def.projectilesPerShot}";
        }

        // Compact: two stats per line, then one line of special traits.
        float range = def.range * (weapons != null ? weapons.rangeMultiplier : 1f);
        string text = $"Damage {damage} | {def.FireRateAtLevel(level) * rateMultiplier:0.0}/s\n" +
                      $"Range {range:0}" + (def.IsRing || def.homing > 0f ? "" : $" | Aim {def.AccuracyLabel}");

        List<string> traits = new List<string>();
        int pierce = def.pierce + (weapons != null ? weapons.extraPierce : 0);
        if (pierce > 0) traits.Add($"Pierce {pierce}");
        if (def.explosionRadius > 0f) traits.Add("Explodes");
        if (def.homing > 0f) traits.Add("Seeking");
        if (def.IsRing) traits.Add("All around");
        if (traits.Count > 0)
        {
            text += "\n" + string.Join(" | ", traits);
        }

        return text;
    }

    private static UpgradeCard TakeRandom(List<UpgradeCard> list)
    {
        int index = UnityEngine.Random.Range(0, list.Count);
        UpgradeCard card = list[index];
        list.RemoveAt(index);
        return card;
    }
}
