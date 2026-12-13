using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class Spawner : MonoBehaviour
{
    [Header("What to spawn")]
    public Enemy enemyPrefab;
    [Tooltip("Spawned enemies will follow this object (usually the Player).")]
    public GameObject followTarget;

    [Header("Where enemies appear")]
    [Tooltip("Spawn along the edges of what the camera shows, so enemies walk in from the sides. Always kept inside the map.")]
    public bool spawnAtScreenEdges = true;
    [Tooltip("How far inside the screen / map edge enemies appear.")]
    public float edgeInset = 0.8f;
    [Tooltip("Used when Spawn At Screen Edges is off: random spot in this box, centered on this object.")]
    public Vector2 areaSize = new Vector2(20f, 12f);
    [Tooltip("Enemies never appear closer than this to the follow target.")]
    [Min(0f)]
    public float minDistanceFromTarget = 4f;

    [Header("Spawn warning (snowflake)")]
    [Tooltip("Seconds the snowflake shows before the enemy appears. 0 = no warning.")]
    [Min(0f)]
    public float warningTime = 1f;
    [Tooltip("Leave empty to use a generated snowflake.")]
    public Sprite warningSprite;
    public Color warningColor = new Color(0.45f, 0.75f, 1f, 0.95f);
    [Tooltip("Snowflake size in world units (bigger enemies get a bigger snowflake).")]
    public float warningSize = 1.1f;
    [Tooltip("Turns per second.")]
    public float warningSpin = 0.5f;

    [Header("Timing and limits (only when Auto Spawn is on)")]
    [Tooltip("Turned off automatically when a Game Manager runs the waves.")]
    public bool autoSpawn = true;
    [Min(0.05f)]
    public float timeBetweenSpawns = 2f;
    [Min(0)]
    public int maxEnemyCount = 10;

    private readonly List<Enemy> aliveEnemies = new List<Enemy>();
    private readonly List<GameObject> activeWarnings = new List<GameObject>();
    private float spawnTimer;
    private int pendingAutoSpawns;
    private Enemy sceneTemplate;

    void Awake()
    {
        // If the slot holds an enemy placed in the scene (not the prefab file), keep a hidden
        // copy of it to spawn from. Otherwise killing that enemy would stop all spawning.
        if (enemyPrefab != null && enemyPrefab.gameObject.scene.IsValid())
        {
            Debug.LogWarning("Spawner: 'Enemy Prefab' is an enemy in the scene. Drag Assets/Entities/Enemy.prefab into it instead.", this);
            sceneTemplate = Instantiate(enemyPrefab);
            sceneTemplate.name = "Enemy Template (hidden)";
            sceneTemplate.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (!autoSpawn || enemyPrefab == null)
        {
            return;
        }

        // Destroyed enemies become null; drop them so they free up a slot.
        aliveEnemies.RemoveAll(enemy => enemy == null);

        spawnTimer += Time.deltaTime;
        if (spawnTimer < timeBetweenSpawns)
        {
            return;
        }

        spawnTimer = 0f;

        if (aliveEnemies.Count + pendingAutoSpawns < maxEnemyCount)
        {
            pendingAutoSpawns++;
            SpawnWithWarning(null, enemy =>
            {
                pendingAutoSpawns--;
                if (enemy != null)
                {
                    aliveEnemies.Add(enemy);
                }
            });
        }
    }

    // Shows a snowflake where the enemy will appear, then spawns it there.
    // onSpawned gets the new enemy (or null if the spawner is broken).
    public void SpawnWithWarning(EnemyType type, Action<Enemy> onSpawned)
    {
        Vector3 position = PickPosition();
        if (warningTime <= 0f)
        {
            onSpawned?.Invoke(SpawnAt(type, position));
            return;
        }

        StartCoroutine(WarnThenSpawn(type, position, onSpawned));
    }

    // Removes snowflakes that haven't turned into enemies yet (used when a wave ends).
    public void CancelPendingSpawns()
    {
        StopAllCoroutines();
        foreach (GameObject warning in activeWarnings)
        {
            if (warning != null)
            {
                Destroy(warning);
            }
        }

        activeWarnings.Clear();
        pendingAutoSpawns = 0;
    }

    // Spawns one enemy right away at a random spot. Pass a type to change its stats.
    public Enemy SpawnEnemy(EnemyType type)
    {
        return SpawnAt(type, PickPosition());
    }

    private IEnumerator WarnThenSpawn(EnemyType type, Vector3 position, Action<Enemy> onSpawned)
    {
        float size = warningSize * (type != null ? Mathf.Max(1f, type.scale) : 1f);
        GameObject warning = CreateWarning(position);
        activeWarnings.Add(warning);
        SpriteRenderer sr = warning.GetComponent<SpriteRenderer>();
        float spriteWidth = Mathf.Max(0.0001f, sr.sprite.bounds.size.x);

        float time = 0f;
        while (time < warningTime)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / warningTime);

            // Pop in, pulse, and spin faster just before the enemy arrives.
            float pop = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 4f));
            float pulse = 1f + 0.12f * Mathf.Sin(time * 14f);
            warning.transform.localScale = Vector3.one * (size / spriteWidth * pop * pulse);
            warning.transform.Rotate(0f, 0f, -360f * warningSpin * (1f + 2f * t) * Time.deltaTime);
            Color color = warningColor;
            color.a *= Mathf.Lerp(0.5f, 1f, t);
            sr.color = color;
            yield return null;
        }

        activeWarnings.Remove(warning);
        Destroy(warning);
        onSpawned?.Invoke(SpawnAt(type, position));
    }

    private GameObject CreateWarning(Vector3 position)
    {
        GameObject warning = new GameObject("Spawn Warning");
        warning.transform.position = position;
        warning.transform.localScale = Vector3.zero;
        SpriteRenderer sr = warning.AddComponent<SpriteRenderer>();
        sr.sprite = warningSprite != null ? warningSprite : SpriteUtil.Snowflake;
        sr.color = warningColor;
        sr.sortingOrder = -50; // above the map, below characters
        return warning;
    }

    private Enemy SpawnAt(EnemyType type, Vector3 position)
    {
        Enemy source = sceneTemplate != null ? sceneTemplate : enemyPrefab;
        if (source == null)
        {
            Debug.LogError("Spawner has no Enemy Prefab assigned.", this);
            return null;
        }

        Enemy enemy = Instantiate(source, position, Quaternion.identity);
        enemy.name = source == sceneTemplate ? "Enemy" : enemy.name;
        enemy.gameObject.SetActive(true);
        if (followTarget != null)
        {
            enemy.followTarget = followTarget;
        }

        if (type != null)
        {
            enemy.ApplyType(type);
        }

        GameAudio.Play(type != null && type.isBoss ? Sound.Santa : Sound.ElfSpawn);
        return enemy;
    }

    private Vector3 PickPosition()
    {
        Vector2 half = areaSize * 0.5f;
        Vector3 position = transform.position;
        Camera cam = Camera.main;
        bool useEdges = spawnAtScreenEdges && cam != null && cam.orthographic;
        bool hasMap = CameraFit.TryGetMapBounds(out Bounds map);

        // Try a few times to find a spot away from the player.
        for (int attempt = 0; attempt < 12; attempt++)
        {
            position = useEdges
                ? RandomPointOnScreenEdge(cam)
                : transform.position + new Vector3(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y), 0f);

            if (hasMap)
            {
                position.x = Mathf.Clamp(position.x, map.min.x + edgeInset, map.max.x - edgeInset);
                position.y = Mathf.Clamp(position.y, map.min.y + edgeInset, map.max.y - edgeInset);
            }

            position.z = 0f;
            if (followTarget == null ||
                Vector2.Distance(position, followTarget.transform.position) >= minDistanceFromTarget)
            {
                break;
            }
        }

        return position;
    }

    private Vector3 RandomPointOnScreenEdge(Camera cam)
    {
        float halfHeight = Mathf.Max(0.1f, cam.orthographicSize - edgeInset);
        float halfWidth = Mathf.Max(0.1f, cam.orthographicSize * cam.aspect - edgeInset);
        Vector2 center = cam.transform.position;

        // Pick a side weighted by its length, then a spot along it.
        float perimeter = 4f * (halfWidth + halfHeight);
        float t = Random.Range(0f, perimeter);
        Vector2 point;
        if (t < 2f * halfWidth) point = new Vector2(-halfWidth + t, halfHeight);
        else if ((t -= 2f * halfWidth) < 2f * halfWidth) point = new Vector2(-halfWidth + t, -halfHeight);
        else if ((t -= 2f * halfWidth) < 2f * halfHeight) point = new Vector2(-halfWidth, -halfHeight + t);
        else point = new Vector2(halfWidth, -halfHeight + (t - 2f * halfHeight));

        return center + point;
    }

    void OnDrawGizmos()
    {
        if (!spawnAtScreenEdges)
        {
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.8f);
            Gizmos.DrawWireCube(transform.position, new Vector3(areaSize.x, areaSize.y, 0f));
        }
    }
}
