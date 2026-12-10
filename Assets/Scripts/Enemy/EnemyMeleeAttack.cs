using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class EnemyMeleeAttack : EnemyAttackBase
{
    [Header("Melee Attack Settings")]
    [Min(0.2f)] public float meleeRange = 1.5f;
    [Min(1)] public int meleeDamage = 1;
    [Min(0.1f)] public float attackCooldown = 1.2f;
    [Tooltip("Delay sebelum damage masuk (0 = langsung kena, ubah nanti untuk sinkronisasi animasi swing).")]
    [Min(0f)] public float attackWindup = 0f;
    [Tooltip("Toleransi jarak tambahan saat windup selesai agar serangan tidak terlalu mudah miss.")]
    [Min(0f)] public float hitRangeTolerance = 0.25f;

    [Header("Movement Coordination")]
    public bool pauseMovementDuringWindup = true;
    public bool syncStopDistanceToMovement = true;
    [Range(0.4f, 1f)] public float stopDistanceRatio = 0.8f;

    [Header("Melee Events (Animator / VFX / SFX Hooks)")]
    public UnityEvent OnMeleeHit;

    private float nextAttackTime;
    private bool isAttacking;

    protected virtual void Start()
    {
        if (syncStopDistanceToMovement && movement != null)
        {
            movement.ConfigureDistances(meleeRange * stopDistanceRatio, 0f);
        }
    }

    protected virtual void Update()
    {
        if (isAttacking || !CanAct())
            return;

        if (Time.time < nextAttackTime)
            return;

        if (movement.DistanceToTarget > meleeRange)
            return;

        StartCoroutine(PerformMeleeRoutine());
    }

    private IEnumerator PerformMeleeRoutine()
    {
        isAttacking = true;
        nextAttackTime = Time.time + attackCooldown;

        if (pauseMovementDuringWindup && attackWindup > 0f)
            movement.SetMovementPaused(true);

        NotifyAttack();

        if (attackWindup > 0f)
            yield return new WaitForSeconds(attackWindup);

        if (pauseMovementDuringWindup && attackWindup > 0f && movement != null)
            movement.SetMovementPaused(false);

        if (health == null || !health.IsDead)
            TryApplyMeleeDamage();

        isAttacking = false;
    }

    private void TryApplyMeleeDamage()
    {
        if (movement == null || !movement.IsWithinChaseRange)
            return;

        if (movement.DistanceToTarget > meleeRange + hitRangeTolerance)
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

    private void OnDisable()
    {
        isAttacking = false;
        if (movement != null)
            movement.SetMovementPaused(false);
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeRange);
    }
}
