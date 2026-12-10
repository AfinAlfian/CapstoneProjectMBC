using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class EnemyBossAttack : EnemyAttackBase
{
    [Header("Melee Attack (Close Range)")]
    [Min(0.2f)] public float meleeRange = 2.0f;
    [Min(1)] public int meleeDamage = 1;
    [Min(0.1f)] public float meleeCooldown = 1.5f;
    [Min(0f)] public float meleeWindup = 0.15f;
    [Min(0f)] public float meleeHitTolerance = 0.35f;

    [Header("Ranged Attack (Spread / Burst)")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    [Min(1f)] public float rangedAttackRange = 10f;
    [Min(0.2f)] public float rangedCooldown = 2.5f;
    [Min(0.5f)] public float projectileSpeed = 7.5f;
    [Min(1)] public int projectileDamage = 1;
    [Min(0.1f)] public float projectileLifetime = 3.5f;

    [Header("Spread / Burst Pattern")]
    [Tooltip("Jumlah projectile dalam satu kali tembakan spread (lebih banyak dari Ranged Enemy biasa).")]
    [Min(2)] public int projectilesPerVolley = 5;
    [Tooltip("Total sudut sebaran fan dalam derajat (misal 60-90 derajat).")]
    [Range(10f, 360f)] public float spreadAngle = 60f;
    [Tooltip("Jumlah gelombang burst beruntun per satu kali serangan ranged.")]
    [Min(1)] public int burstCount = 2;
    [Min(0.05f)] public float burstInterval = 0.25f;
    [Tooltip("Jika aktif, setiap gelombang burst membidik ulang posisi Player terbaru.")]
    public bool reaimEachBurst = true;

    [Header("Movement Coordination")]
    public bool pauseMovementWhileAttacking = true;
    public bool syncStopDistanceToMovement = true;
    [Range(0.4f, 1f)] public float meleeStopDistanceRatio = 0.8f;

    [Header("Boss Events (Animator / VFX / SFX Hooks)")]
    public UnityEvent OnMeleeAttack;
    public UnityEvent OnMeleeHit;
    public UnityEvent OnRangedAttack;
    public UnityEvent OnBurstVolleyFired;

    private float nextMeleeTime;
    private float nextRangedTime;
    private bool isPerformingAction;

    protected virtual void Start()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning("Assign a projectile prefab with EnemyProjectile to EnemyBossAttack.", this);
        }
        else if (projectilePrefab.GetComponent<EnemyProjectile>() == null)
        {
            Debug.LogError("Projectile prefab on EnemyBossAttack must have an EnemyProjectile component.", this);
        }

        if (syncStopDistanceToMovement && movement != null)
        {
            movement.ConfigureDistances(meleeRange * meleeStopDistanceRatio, 0f);
        }
    }

    protected virtual void Update()
    {
        if (isPerformingAction || !CanAct())
            return;

        float distance = movement.DistanceToTarget;

        // Prioritas 1: Serangan melee saat Player berada sangat dekat
        if (distance <= meleeRange && Time.time >= nextMeleeTime)
        {
            StartCoroutine(PerformMeleeRoutine());
            return;
        }

        // Prioritas 2: Serangan jarak jauh pola spread/burst saat Player di luar melee tapi dalam jangkauan ranged
        if (projectilePrefab != null && distance > meleeRange && distance <= rangedAttackRange && Time.time >= nextRangedTime)
        {
            StartCoroutine(PerformSpreadBurstRoutine());
        }
    }

    private IEnumerator PerformMeleeRoutine()
    {
        isPerformingAction = true;
        nextMeleeTime = Time.time + meleeCooldown;

        if (pauseMovementWhileAttacking && meleeWindup > 0f)
            movement.SetMovementPaused(true);

        NotifyAttack();
        OnMeleeAttack?.Invoke();

        if (meleeWindup > 0f)
            yield return new WaitForSeconds(meleeWindup);

        if (pauseMovementWhileAttacking && movement != null)
            movement.SetMovementPaused(false);

        if (health == null || !health.IsDead)
            TryApplyMeleeDamage();

        isPerformingAction = false;
    }

    private void TryApplyMeleeDamage()
    {
        if (movement == null || !movement.IsWithinChaseRange)
            return;

        if (movement.DistanceToTarget > meleeRange + meleeHitTolerance)
            return;

        PlayerHealth playerHealth = movement.Target.GetComponent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = movement.Target.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            if (!playerHealth.TryParryEnemyAttack(transform))
            {
                playerHealth.TakeDamage(meleeDamage);
                OnMeleeHit?.Invoke();
            }
        }
    }

    private IEnumerator PerformSpreadBurstRoutine()
    {
        isPerformingAction = true;
        nextRangedTime = Time.time + rangedCooldown;

        if (pauseMovementWhileAttacking)
            movement.SetMovementPaused(true);

        NotifyAttack();
        OnRangedAttack?.Invoke();

        Vector2 lockedDirection = GetAimDirection();

        for (int burstIndex = 0; burstIndex < burstCount; burstIndex++)
        {
            if ((health != null && health.IsDead) || !movement.IsWithinChaseRange)
                break;

            Vector2 centerDir = reaimEachBurst ? GetAimDirection() : lockedDirection;
            FireSpreadVolley(centerDir);
            OnBurstVolleyFired?.Invoke();

            if (burstIndex < burstCount - 1)
                yield return new WaitForSeconds(burstInterval);
        }

        if (pauseMovementWhileAttacking && movement != null)
            movement.SetMovementPaused(false);

        isPerformingAction = false;
    }

    private void FireSpreadVolley(Vector2 centerDirection)
    {
        Transform spawnPoint = firePoint != null ? firePoint : transform;
        int count = Mathf.Max(1, projectilesPerVolley);

        if (count == 1)
        {
            SpawnProjectile(projectilePrefab, spawnPoint.position, centerDirection, projectileSpeed, projectileDamage, projectileLifetime);
            return;
        }

        bool fullCircle = spreadAngle >= 360f;
        float stepAngle = fullCircle ? 360f / count : spreadAngle / (count - 1);
        float startAngle = fullCircle ? 0f : -spreadAngle * 0.5f;

        for (int i = 0; i < count; i++)
        {
            float angleOffset = startAngle + (stepAngle * i);
            Vector2 shotDirection = RotateVector(centerDirection, angleOffset);
            SpawnProjectile(projectilePrefab, spawnPoint.position, shotDirection, projectileSpeed, projectileDamage, projectileLifetime);
        }
    }

    private Vector2 GetAimDirection()
    {
        if (movement == null || !movement.IsWithinChaseRange)
            return Vector2.right;

        Transform spawnPoint = firePoint != null ? firePoint : transform;
        Vector2 dir = ((Vector2)movement.Target.position - (Vector2)spawnPoint.position).normalized;
        return dir == Vector2.zero ? Vector2.right : dir;
    }

    private void OnDisable()
    {
        isPerformingAction = false;
        if (movement != null)
            movement.SetMovementPaused(false);
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeRange);

        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, rangedAttackRange);
    }
}
