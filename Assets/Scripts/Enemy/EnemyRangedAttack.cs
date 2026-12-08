using UnityEngine;
using UnityEngine.Events;

public class EnemyRangedAttack : EnemyAttackBase
{
    [Header("Ranged Attack Settings")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    [Min(0.5f)] public float attackRange = 7f;
    [Tooltip("Jarak aman minimum. Jika Player lebih dekat dari ini, enemy akan mundur menjaga jarak.")]
    [Min(0f)] public float safeDistance = 4f;
    [Min(0.1f)] public float attackCooldown = 1.5f;

    [Header("Projectile Stats")]
    [Min(0.5f)] public float projectileSpeed = 8f;
    [Min(1)] public int projectileDamage = 1;
    [Min(0.1f)] public float projectileLifetime = 3f;

    [Header("Movement Coordination")]
    [Tooltip("Otomatis mengatur stopDistance dan retreatDistance pada EnemyMovement saat Start.")]
    public bool syncDistancesToMovement = true;
    [Range(0.5f, 1f)] public float preferredStopRangeRatio = 0.85f;

    [Header("Ranged Events (Animator / VFX / SFX Hooks)")]
    public UnityEvent OnProjectileFired;

    private float nextAttackTime;

    protected virtual void Start()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning("Assign a projectile prefab with EnemyProjectile to EnemyRangedAttack.", this);
        }
        else if (projectilePrefab.GetComponent<EnemyProjectile>() == null)
        {
            Debug.LogError("Projectile prefab on EnemyRangedAttack must have an EnemyProjectile component.", this);
        }

        if (syncDistancesToMovement && movement != null)
        {
            float stopDist = Mathf.Max(safeDistance, attackRange * preferredStopRangeRatio);
            movement.ConfigureDistances(stopDist, safeDistance);
        }
    }

    protected virtual void Update()
    {
        if (!CanAct() || projectilePrefab == null)
            return;

        if (Time.time < nextAttackTime)
            return;

        if (movement.DistanceToTarget > attackRange)
            return;

        FireAtTarget();
        nextAttackTime = Time.time + attackCooldown;
    }

    private void FireAtTarget()
    {
        Transform spawnPoint = firePoint != null ? firePoint : transform;
        Vector2 direction = ((Vector2)movement.Target.position - (Vector2)spawnPoint.position).normalized;
        if (direction == Vector2.zero)
            direction = Vector2.right;

        EnemyProjectile projectile = SpawnProjectile(
            projectilePrefab,
            spawnPoint.position,
            direction,
            projectileSpeed,
            projectileDamage,
            projectileLifetime
        );

        if (projectile != null)
        {
            NotifyAttack();
            OnProjectileFired?.Invoke();
        }
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (safeDistance > 0f)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(transform.position, safeDistance);
        }
    }
}
