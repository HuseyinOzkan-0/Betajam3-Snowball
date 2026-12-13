using UnityEngine;

// An ornament thrown by a ranged enemy. Flies straight, spins, and hurts the player on touch.
public class EnemyProjectile : MonoBehaviour
{
    private Vector2 velocity;
    private float damage;
    private float distanceLeft;
    private float radius;
    private float spin;
    private Transform target;
    private PlayerHealth targetHealth;

    public static EnemyProjectile Spawn(Vector2 position, Vector2 direction, float speed, float damage, float range, float size, GameObject target)
    {
        GameObject go = new GameObject("Ornament");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * size;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteUtil.Ornament;
        sr.sortingOrder = 10;

        EnemyProjectile projectile = go.AddComponent<EnemyProjectile>();
        projectile.velocity = direction.normalized * speed;
        projectile.damage = damage;
        projectile.distanceLeft = range;
        projectile.radius = size * 0.4f;
        projectile.spin = (direction.x >= 0f ? -1f : 1f) * 540f;
        if (target != null)
        {
            projectile.target = target.transform;
            projectile.targetHealth = target.GetComponent<PlayerHealth>();
        }

        return projectile;
    }

    void Update()
    {
        Vector2 step = velocity * Time.deltaTime;
        transform.position += (Vector3)step;
        transform.Rotate(0f, 0f, spin * Time.deltaTime);
        distanceLeft -= step.magnitude;

        if (target != null && Vector2.Distance(target.position, transform.position) <= radius + 0.35f)
        {
            if (targetHealth != null)
            {
                targetHealth.TakeDamage(damage);
            }

            Destroy(gameObject);
            return;
        }

        bool outside = CameraFit.TryGetMapBounds(out Bounds map) && !map.Contains(new Vector3(transform.position.x, transform.position.y, map.center.z));
        if (distanceLeft <= 0f || outside)
        {
            Destroy(gameObject);
        }
    }
}
