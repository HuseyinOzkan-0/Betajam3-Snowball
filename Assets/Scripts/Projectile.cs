using System.Collections.Generic;
using UnityEngine;

// A flying snowball. Hits enemies by distance, so enemies don't need colliders.
// Weapons can make it home in on enemies or explode where it hits.
public class Projectile : MonoBehaviour
{
    private const float HomingSearchRadius = 7f;

    private Vector2 velocity;
    private float damage;
    private float distanceLeft;
    private int pierceLeft;
    private float radius;
    private float homing;
    private float explosionRadius;
    private float explosionDamage;
    private float slow;          // Frostbite: how much a hit slows the enemy, and for how long
    private float slowDuration;
    private bool exploded;
    private readonly HashSet<Enemy> alreadyHit = new HashSet<Enemy>();

    public static Projectile Spawn(Vector2 position, Vector2 direction, WeaponDefinition weapon, float damage,
                                   PlayerWeapons owner, bool crit = false)
    {
        float rangeMultiplier = owner != null ? owner.rangeMultiplier : 1f;
        float size = weapon.projectileSize * (owner != null ? owner.sizeMultiplier : 1f) * (crit ? 1.3f : 1f);

        GameObject go = new GameObject("Projectile");
        go.transform.position = position;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = weapon.projectileSprite != null ? weapon.projectileSprite : SpriteUtil.Circle;
        sr.color = crit ? Color.Lerp(weapon.projectileColor, new Color(1f, 0.9f, 0.4f), 0.6f) : weapon.projectileColor;
        sr.sortingOrder = 10;

        float spriteWidth = Mathf.Max(0.0001f, sr.sprite.bounds.size.x);
        go.transform.localScale = Vector3.one * (size / spriteWidth);
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

        Projectile projectile = go.AddComponent<Projectile>();
        projectile.velocity = direction.normalized * weapon.projectileSpeed * rangeMultiplier;
        projectile.damage = damage;
        projectile.distanceLeft = weapon.range * rangeMultiplier;
        projectile.pierceLeft = weapon.pierce + (owner != null ? owner.extraPierce : 0);
        projectile.radius = size * 0.5f;
        projectile.homing = weapon.homing;
        projectile.explosionRadius = weapon.explosionRadius;
        projectile.explosionDamage = weapon.explosionDamage;
        if (owner != null)
        {
            projectile.slow = owner.slowOnHit;
            projectile.slowDuration = owner.slowDuration;
        }

        return projectile;
    }

    void Update()
    {
        if (homing > 0f)
        {
            Steer();
        }

        Vector2 step = velocity * Time.deltaTime;
        transform.position += (Vector3)step;
        distanceLeft -= step.magnitude;

        Vector2 position = transform.position;
        IReadOnlyList<Enemy> enemies = Enemy.All;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = enemies[i];
            if (enemy == null || enemy.IsDead || alreadyHit.Contains(enemy))
            {
                continue;
            }

            float hitDistance = radius + enemy.HitRadius;
            if (((Vector2)enemy.transform.position - position).sqrMagnitude > hitDistance * hitDistance)
            {
                continue;
            }

            alreadyHit.Add(enemy);
            enemy.ApplySlow(slow, slowDuration);
            enemy.TakeDamage(damage);
            if (explosionRadius > 0f)
            {
                Explode(position, enemy);
                return;
            }

            pierceLeft--;
            if (pierceLeft < 0)
            {
                Destroy(gameObject);
                return;
            }
        }

        if (distanceLeft <= 0f)
        {
            if (explosionRadius > 0f)
            {
                Explode(position, null); // a bomb that hits nothing still bursts where it lands
                return;
            }

            Destroy(gameObject);
        }
    }

    // Turns toward the nearest enemy it hasn't hit yet.
    private void Steer()
    {
        Vector2 position = transform.position;
        Enemy target = null;
        float best = HomingSearchRadius * HomingSearchRadius;
        foreach (Enemy enemy in Enemy.All)
        {
            if (enemy == null || enemy.IsDead || alreadyHit.Contains(enemy))
            {
                continue;
            }

            float distance = ((Vector2)enemy.transform.position - position).sqrMagnitude;
            if (distance < best)
            {
                best = distance;
                target = enemy;
            }
        }

        if (target == null)
        {
            return;
        }

        float speed = velocity.magnitude;
        float current = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
        Vector2 toTarget = (Vector2)target.transform.position - position;
        float wanted = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
        float angle = Mathf.MoveTowardsAngle(current, wanted, homing * Time.deltaTime);
        velocity = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * speed;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    // Hurts every other enemy in the blast and shows a snow burst.
    private void Explode(Vector2 position, Enemy directHit)
    {
        if (exploded)
        {
            return;
        }

        exploded = true;
        float splash = damage * explosionDamage;
        List<Enemy> caught = new List<Enemy>();
        foreach (Enemy enemy in Enemy.All)
        {
            if (enemy == null || enemy.IsDead || enemy == directHit)
            {
                continue;
            }

            float reach = explosionRadius + enemy.HitRadius * 0.5f;
            if (((Vector2)enemy.transform.position - position).sqrMagnitude <= reach * reach)
            {
                caught.Add(enemy); // damage after the loop: a dying enemy leaves Enemy.All
            }
        }

        foreach (Enemy enemy in caught)
        {
            enemy.ApplySlow(slow, slowDuration);
            enemy.TakeDamage(splash);
        }

        ThrowPuff.Spawn(position, Vector2.right, 0.35f, explosionRadius * 1.6f);
        GameAudio.Play(Sound.BarrierHit);
        Destroy(gameObject);
    }
}
