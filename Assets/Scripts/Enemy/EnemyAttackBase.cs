using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(EnemyMovement))]
public abstract class EnemyAttackBase : MonoBehaviour
{
    [Header("Common Attack Events (Animator / VFX / SFX Hooks)")]
    public UnityEvent OnAttack;

    protected EnemyMovement movement;
    protected EnemyHealth health;
    protected Animator animator;

    protected virtual void Awake()
    {
        movement = GetComponent<EnemyMovement>();
        health = GetComponent<EnemyHealth>();
        animator = GetComponent<Animator>();
    }

    protected bool CanAct()
    {
        if (health != null && health.IsDead)
            return false;

        return movement != null && movement.IsWithinChaseRange;
    }

    protected void NotifyAttack()
    {
        if (animator != null)
            animator.SetTrigger("Attack");

        OnAttack?.Invoke();
        OnAttackHook();
    }

    protected EnemyProjectile SpawnProjectile(
        GameObject prefab,
        Vector3 spawnPosition,
        Vector2 direction,
        float speed,
        int damage,
        float lifetime)
    {
        if (prefab == null)
            return null;

        Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        GameObject projectileObj = Instantiate(
            prefab,
            spawnPosition,
            Quaternion.Euler(0f, 0f, angle)
        );

        EnemyProjectile projectile = projectileObj.GetComponent<EnemyProjectile>();
        if (projectile == null)
        {
            Debug.LogError("Projectile prefab must have an EnemyProjectile component.", this);
            Destroy(projectileObj);
            return null;
        }

        projectile.Launch(dir, speed, damage, lifetime, gameObject);
        return projectile;
    }

    protected static Vector2 RotateVector(Vector2 vector, float angleDegrees)
    {
        float radians = angleDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        return new Vector2(
            vector.x * cos - vector.y * sin,
            vector.x * sin + vector.y * cos
        ).normalized;
    }

    // Hook opsional untuk subclass
    protected virtual void OnAttackHook() { }
}
