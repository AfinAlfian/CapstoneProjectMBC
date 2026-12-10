using UnityEngine;
using UnityEngine.Events;

public class EnemyBossRangedAttack : EnemyAttackBase
{
    [Header("Spread Shot Settings")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    [Min(0.5f)] public float attackRange = 10f;
    [Tooltip("Jarak aman minimum agar Boss Ranged menjaga jarak dari Player.")]
    [Min(0f)] public float safeDistance = 4.5f;
    [Min(0.1f)] public float attackCooldown = 2f;

    [Header("Spread Pattern")]
    [Tooltip("Jumlah proyektil yang ditembakkan sekaligus dalam satu pola kipas (misal 3-5).")]
    [Min(2)] public int projectileCount = 5;
    [Tooltip("Total sudut sebaran kipas dalam derajat.")]
    [Range(10f, 360f)] public float spreadAngle = 60f;

    [Header("Projectile Stats")]
    [Min(0.5f)] public float projectileSpeed = 8f;
    [Min(1)] public int projectileDamage = 1;
    [Min(0.1f)] public float projectileLifetime = 3.5f;

    [Header("Movement Coordination")]
    public bool syncDistancesToMovement = true;
    [Range(0.5f, 1f)] public float preferredStopRangeRatio = 0.85f;

    [Header("Boss Ranged Events (Animator / VFX / SFX Hooks)")]
    public UnityEvent OnSpreadShotFired;

    private float nextAttackTime;

    protected virtual void Start()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning("Assign a projectile prefab with EnemyProjectile to EnemyBossRangedAttack.", this);
        }
        else if (projectilePrefab.GetComponent<EnemyProjectile>() == null)
        {
            Debug.LogError("Projectile prefab on EnemyBossRangedAttack must have an EnemyProjectile component.", this);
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

        FireSpreadShot();
        nextAttackTime = Time.time + attackCooldown;
    }

    private void FireSpreadShot()
    {
        Transform spawnPoint = firePoint != null ? firePoint : transform;
        Vector2 centerDirection = ((Vector2)movement.Target.position - (Vector2)spawnPoint.position).normalized;
        if (centerDirection == Vector2.zero)
            centerDirection = Vector2.right;

        int count = Mathf.Max(1, projectileCount);
        bool fullCircle = spreadAngle >= 360f;
        float stepAngle = count > 1
            ? (fullCircle ? 360f / count : spreadAngle / (count - 1))
            : 0f;
        float startAngle = fullCircle || count == 1 ? 0f : -spreadAngle * 0.5f;

        bool spawnedAny = false;
        for (int i = 0; i < count; i++)
        {
            float angleOffset = startAngle + (stepAngle * i);
            Vector2 shotDirection = RotateVector(centerDirection, angleOffset);

            EnemyProjectile projectile = SpawnProjectile(
                projectilePrefab,
                spawnPoint.position,
                shotDirection,
                projectileSpeed,
                projectileDamage,
                projectileLifetime
            );

            if (projectile != null)
                spawnedAny = true;
        }

        if (spawnedAny)
        {
            NotifyAttack();
            OnSpreadShotFired?.Invoke();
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
