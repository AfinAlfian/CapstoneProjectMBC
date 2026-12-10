using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [Min(1)] public int maxHealth = 3;
    [Min(0f)] public float invincibleDuration = 0f;

    [Header("Boss & Score Settings")]
    [Tooltip("Centang true HANYA pada prefab Boss agar memicu Boss Health Bar di UI.")]
    public bool isBoss = false;
    [Tooltip("Skor yang diberikan saat musuh/Boss ini mati.")]
    [Min(0)] public int scoreValue = 100;

    [Header("Player Projectile Integration")]
    [Tooltip("Damage diterima saat terkena PlayerProjectile.")]
    [Min(1)] public int playerProjectileDamage = 1;
    [Tooltip("Otomatis deteksi PlayerProjectile lewat Trigger2D dan Collision2D.")]
    public bool detectPlayerProjectiles = true;

    [Header("Death Settings")]
    public bool destroyOnDeath = true;
    [Min(0f)] public float deathDestroyDelay = 0f;
    public bool disableCollidersOnDeath = true;

    [Header("Events (Animator / VFX / SFX Hooks)")]
    public UnityEvent OnTakeDamage;
    public UnityEvent OnDeath;
    public UnityEvent<int, int> OnHealthChanged;

    public static event Action<EnemyHealth> OnAnyEnemySpawned;
    public static event Action<EnemyHealth, int, int> OnAnyEnemyHealthChanged;
    public static event Action<EnemyHealth> OnAnyEnemyDied;

    private int currentHealth;
    private bool isDead;
    private float invincibleUntil;
    private readonly HashSet<EntityId> processedProjectiles = new HashSet<EntityId>();

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;
    public float HealthNormalized => maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;

    protected virtual void Awake()
    {
        currentHealth = maxHealth;
    }

    protected virtual void Start()
    {
        OnAnyEnemySpawned?.Invoke(this);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnAnyEnemyHealthChanged?.Invoke(this, currentHealth, maxHealth);
    }

    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        if (invincibleDuration > 0f && Time.time < invincibleUntil)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);

        if (invincibleDuration > 0f)
            invincibleUntil = Time.time + invincibleDuration;

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnAnyEnemyHealthChanged?.Invoke(this, currentHealth, maxHealth);
        OnTakeDamage?.Invoke();
        OnDamagedHook(damage);

        if (currentHealth <= 0)
            Die();
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0)
            return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnAnyEnemyHealthChanged?.Invoke(this, currentHealth, maxHealth);
    }

    public void ResetHealth()
    {
        isDead = false;
        invincibleUntil = 0f;
        processedProjectiles.Clear();
        currentHealth = maxHealth;

        if (disableCollidersOnDeath)
        {
            foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
                col.enabled = true;
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnAnyEnemyHealthChanged?.Invoke(this, currentHealth, maxHealth);
    }

    public void InitializeSpawnHealth(int spawnMaxHealth)
    {
        maxHealth = Mathf.Max(1, spawnMaxHealth);
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnAnyEnemyHealthChanged?.Invoke(this, currentHealth, maxHealth);
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        if (disableCollidersOnDeath)
        {
            foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
                col.enabled = false;
        }

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        PowerUpManager powerUpManager = PowerUpManager.Instance;
        if (powerUpManager == null)
            Debug.LogWarning("No PowerUpManager is present; this enemy cannot drop a reward.", this);
        else
            powerUpManager.DropFromEnemy(transform.position, GetComponent<EnemyBossAttack>() != null);

        OnDeath?.Invoke();
        OnAnyEnemyDied?.Invoke(this);
        OnDeathHook();

        if (destroyOnDeath)
            Destroy(gameObject, deathDestroyDelay);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!detectPlayerProjectiles || isDead)
            return;

        TryHandlePlayerProjectile(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!detectPlayerProjectiles || isDead)
            return;

        TryHandlePlayerProjectile(collision.collider);
    }

    private void TryHandlePlayerProjectile(Collider2D hitCollider)
    {
        if (hitCollider == null)
            return;

        PlayerProjectile projectile = hitCollider.GetComponent<PlayerProjectile>();
        if (projectile == null)
            projectile = hitCollider.GetComponentInParent<PlayerProjectile>();

        if (projectile == null)
            return;

        HandlePlayerProjectile(projectile);
    }

    public void HandlePlayerProjectile(PlayerProjectile projectile)
    {
        if (!detectPlayerProjectiles || isDead || projectile == null || !projectile.TryRegisterHit())
            return;

        EntityId projectileId = projectile.GetEntityId();
        if (!processedProjectiles.Add(projectileId))
            return;

        int damage = projectile.Damage > 0 ? projectile.Damage : playerProjectileDamage;
        TakeDamage(damage);
    }

    // Hook opsional untuk subclass jika ingin custom behavior tanpa mengubah logika inti
    protected virtual void OnDamagedHook(int damage) { }
    protected virtual void OnDeathHook() { }
}
