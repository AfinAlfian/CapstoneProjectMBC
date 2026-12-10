using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class EnemyBossMeleeAttack : EnemyAttackBase
{
    [Header("Heavy Melee Attack")]
    [Min(0.3f)] public float meleeRange = 2.0f;
    [Min(1)] public int meleeDamage = 2;
    [Min(0.1f)] public float meleeCooldown = 1.4f;
    [Min(0f)] public float meleeWindup = 0.15f;
    [Min(0f)] public float meleeHitTolerance = 0.35f;

    [Header("Berserker Dash / Lunge")]
    [Min(0.5f)] public float dashMinRange = 2.5f;
    [Min(1f)] public float dashMaxRange = 12f;
    [Min(0.5f)] public float dashCooldown = 4f;
    [Tooltip("Jeda singkat sebelum menerjang (telegraph animasi/VFX).")]
    [Min(0f)] public float dashWindup = 0.25f;
    [Min(0.05f)] public float dashDuration = 0.3f;
    [Min(1f)] public float dashSpeed = 14f;
    [Min(0.3f)] public float dashHitRadius = 1.5f;
    [Min(1)] public int dashDamage = 2;
    [Min(0f)] public float postDashRecovery = 0.2f;

    [Header("Movement Coordination")]
    public bool pauseMovementDuringWindup = true;
    public bool syncStopDistanceToMovement = true;
    [Range(0.4f, 1f)] public float stopDistanceRatio = 0.8f;

    [Header("Boss Melee Events (Animator / VFX / SFX Hooks)")]
    public UnityEvent OnMeleeAttack;
    public UnityEvent OnMeleeHit;
    public UnityEvent OnDashStart;
    public UnityEvent OnDashHit;
    public UnityEvent OnDashEnd;

    private float nextMeleeTime;
    private float nextDashTime;
    private bool isPerformingAction;

    protected virtual void Start()
    {
        if (syncStopDistanceToMovement && movement != null)
        {
            movement.ConfigureDistances(meleeRange * stopDistanceRatio, 0f);
        }
    }

    protected virtual void Update()
    {
        if (isPerformingAction || !CanAct())
            return;

        float distance = movement.DistanceToTarget;

        // Prioritas 1: Serangan melee berat jika Player sudah dalam jarak dekat
        if (distance <= meleeRange && Time.time >= nextMeleeTime)
        {
            StartCoroutine(PerformMeleeRoutine());
            return;
        }

        // Prioritas 2: Berserker dash/lunge cepat ke arah Player
        if (distance >= dashMinRange && distance <= dashMaxRange && Time.time >= nextDashTime)
        {
            StartCoroutine(PerformDashRoutine());
        }
    }

    private IEnumerator PerformMeleeRoutine()
    {
        isPerformingAction = true;
        nextMeleeTime = Time.time + meleeCooldown;

        if (pauseMovementDuringWindup && meleeWindup > 0f)
            movement.SetMovementPaused(true);

        NotifyAttack();
        OnMeleeAttack?.Invoke();

        if (meleeWindup > 0f)
            yield return new WaitForSeconds(meleeWindup);

        if (pauseMovementDuringWindup && movement != null)
            movement.SetMovementPaused(false);

        if (health == null || !health.IsDead)
            TryApplyDamageToTarget(meleeRange + meleeHitTolerance, meleeDamage, OnMeleeHit);

        isPerformingAction = false;
    }

    private IEnumerator PerformDashRoutine()
    {
        isPerformingAction = true;
        nextDashTime = Time.time + dashCooldown;

        Vector2 dashDirection = movement.DirectionToTarget;
        if (dashDirection == Vector2.zero)
            dashDirection = Vector2.right;

        if (pauseMovementDuringWindup && dashWindup > 0f)
        {
            movement.SetMovementPaused(true);
            yield return new WaitForSeconds(dashWindup);
            if (movement != null)
                movement.SetMovementPaused(false);
        }

        if (health != null && health.IsDead)
        {
            isPerformingAction = false;
            yield break;
        }

        // Perbarui arah dash tepat saat mulai menerjang jika target masih ada
        if (movement != null && movement.IsWithinChaseRange)
        {
            Vector2 updatedDir = movement.DirectionToTarget;
            if (updatedDir != Vector2.zero)
                dashDirection = updatedDir;
        }

        NotifyAttack();
        OnDashStart?.Invoke();

        movement.SetVelocityOverride(dashDirection * dashSpeed);

        float elapsed = 0f;
        bool hasHitDuringDash = false;
        while (elapsed < dashDuration && movement != null && movement.IsWithinChaseRange)
        {
            if (health != null && health.IsDead)
                break;

            if (!hasHitDuringDash && TryApplyDamageToTarget(dashHitRadius, dashDamage, OnDashHit))
                hasHitDuringDash = true;

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (movement != null)
            movement.ClearVelocityOverride();

        OnDashEnd?.Invoke();

        if (postDashRecovery > 0f && (health == null || !health.IsDead))
        {
            movement.SetMovementPaused(true);
            yield return new WaitForSeconds(postDashRecovery);
            if (movement != null)
                movement.SetMovementPaused(false);
        }

        isPerformingAction = false;
    }

    private bool TryApplyDamageToTarget(float maxDistance, int damageAmount, UnityEvent hitEvent)
    {
        if (movement == null || !movement.IsWithinChaseRange)
            return false;

        if (movement.DistanceToTarget > maxDistance)
            return false;

        PlayerHealth playerHealth = movement.Target.GetComponent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = movement.Target.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
            return false;

        if (playerHealth.TryParryEnemyAttack(transform))
            return true;

        playerHealth.TakeDamage(damageAmount);
        hitEvent?.Invoke();
        return true;
    }

    private void OnDisable()
    {
        isPerformingAction = false;
        if (movement != null)
        {
            movement.ClearVelocityOverride();
            movement.SetMovementPaused(false);
        }
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeRange);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, dashMaxRange);

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, dashHitRadius);
    }
}
