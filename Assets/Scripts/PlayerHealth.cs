using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    [Tooltip("After being hit, the player can't be hit again for this long.")]
    public float invulnerableTime = 0.4f;
    public Color hurtColor = new Color(1f, 0.35f, 0.35f);

    [Header("Upgrade stats")]
    [Tooltip("Warm Scarf upgrade: health healed every second.")]
    [Min(0f)]
    public float regenPerSecond = 0f;
    [Tooltip("Ice Armor upgrade: share of every hit that is blocked (0.15 = 15% less damage).")]
    [Range(0f, 0.9f)]
    public float damageReduction = 0f;
    [Tooltip("Snow Angel upgrade: health healed for every enemy defeated.")]
    [Min(0f)]
    public float healOnKill = 0f;

    public float Current { get; private set; }
    public bool IsDead { get; private set; }
    public float Fraction => maxHealth > 0f ? Current / maxHealth : 0f;

    public event Action OnDied;

    private SpriteRenderer spriteRenderer;
    private float invulnerableTimer;

    void Awake()
    {
        Current = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        Enemy.Killed += OnEnemyKilled;
    }

    void OnDisable()
    {
        Enemy.Killed -= OnEnemyKilled;
    }

    private void OnEnemyKilled(Enemy enemy)
    {
        if (healOnKill > 0f)
        {
            Heal(healOnKill);
        }
    }

    void Update()
    {
        if (regenPerSecond > 0f && Current < maxHealth)
        {
            Heal(regenPerSecond * Time.deltaTime);
        }

        if (invulnerableTimer > 0f)
        {
            invulnerableTimer -= Time.deltaTime;
        }

        if (spriteRenderer != null)
        {
            // Blink while invulnerable.
            bool flash = invulnerableTimer > 0f && Mathf.Repeat(invulnerableTimer, 0.1f) > 0.05f;
            spriteRenderer.color = flash ? hurtColor : Color.white;
        }
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f || invulnerableTimer > 0f)
        {
            return;
        }

        Current = Mathf.Max(0f, Current - amount * (1f - Mathf.Clamp01(damageReduction)));
        invulnerableTimer = invulnerableTime;
        GameAudio.Play(Sound.PenguinHurt);

        if (Current <= 0f)
        {
            IsDead = true;
            OnDied?.Invoke();
        }
    }

    public void Heal(float amount)
    {
        if (!IsDead)
        {
            Current = Mathf.Min(maxHealth, Current + amount);
        }
    }

    public void IncreaseMaxHealth(float amount)
    {
        maxHealth += amount;
        Heal(amount);
    }
}
