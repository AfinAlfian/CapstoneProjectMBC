using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyMovement : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Opsional: isi manual untuk testing. Jika kosong, otomatis mencari GameObject dengan Tag 'Player'.")]
    public Transform targetOverride;
    public string playerTag = "Player";
    [Min(0.1f)] public float targetSearchInterval = 0.5f;

    [Header("Movement Settings")]
    [Min(0f)] public float moveSpeed = 3f;
    [Tooltip("Jarak berhenti saat mengejar Player (disinkronkan dengan jarak serang masing-masing tipe enemy).")]
    [Min(0f)] public float stopDistance = 1.2f;
    [Tooltip("Jika > 0, enemy akan mundur saat Player lebih dekat dari jarak ini (cocok untuk Ranged Enemy).")]
    [Min(0f)] public float retreatDistance = 0f;
    [Min(0.1f)] public float retreatSpeedMultiplier = 0.85f;
    public bool freezeZRotation = true;

    [Header("Visual Facing (Optional)")]
    [Tooltip("Flip localScale.x mengikuti arah horizontal target (cocok untuk sprite 2D).")]
    public bool flipXToFaceTarget = false;

    [Header("Events (Animator / VFX / SFX Hooks)")]
    public UnityEvent<bool> OnMovingChanged;

    private Rigidbody2D rb;
    private EnemyHealth health;
    private Transform target;
    private float nextSearchTime;

    private bool wasMoving;
    private bool isMovementPaused;
    private bool hasVelocityOverride;
    private Vector2 velocityOverride;

    public Transform Target => target;
    public bool HasTarget => target != null && target.gameObject.activeInHierarchy;
    public float DistanceToTarget => HasTarget ? Vector2.Distance(rb.position, (Vector2)target.position) : float.PositiveInfinity;
    public Vector2 DirectionToTarget => HasTarget ? ((Vector2)target.position - rb.position).normalized : Vector2.zero;
    public bool IsMoving => rb != null && rb.linearVelocity.sqrMagnitude > 0.001f;
    public Vector2 CurrentVelocity => rb != null ? rb.linearVelocity : Vector2.zero;

    protected virtual void Awake()
    {
        if (GetComponent<PlayerMovement>() != null || CompareTag("Player"))
        {
            Debug.LogError("EnemyMovement tidak boleh dipasang pada GameObject Player.", this);
            enabled = false;
            return;
        }

        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;

        if (freezeZRotation)
            rb.constraints |= RigidbodyConstraints2D.FreezeRotation;

        health = GetComponent<EnemyHealth>();
    }

    protected virtual void OnEnable()
    {
        ResolveTarget();
    }

    protected virtual void Start()
    {
        ResolveTarget();
    }

    protected virtual void Update()
    {
        if (health != null && health.IsDead)
            return;

        if (!HasTarget && Time.time >= nextSearchTime)
        {
            ResolveTarget();
            nextSearchTime = Time.time + targetSearchInterval;
        }

        if (flipXToFaceTarget && HasTarget)
            UpdateFacingX(DirectionToTarget.x);
    }

    protected virtual void FixedUpdate()
    {
        if (health != null && health.IsDead)
        {
            ApplyVelocity(Vector2.zero);
            return;
        }

        if (isMovementPaused)
        {
            ApplyVelocity(Vector2.zero);
            return;
        }

        if (hasVelocityOverride)
        {
            ApplyVelocity(velocityOverride);
            return;
        }

        if (!HasTarget)
        {
            ApplyVelocity(Vector2.zero);
            return;
        }

        Vector2 toTarget = (Vector2)target.position - rb.position;
        float distance = toTarget.magnitude;
        Vector2 direction = distance > 0.0001f ? toTarget / distance : Vector2.zero;

        if (retreatDistance > 0f && distance < retreatDistance)
        {
            ApplyVelocity(-direction * (moveSpeed * retreatSpeedMultiplier));
        }
        else if (distance > stopDistance)
        {
            ApplyVelocity(direction * moveSpeed);
        }
        else
        {
            ApplyVelocity(Vector2.zero);
        }
    }

    public void ConfigureDistances(float newStopDistance, float newRetreatDistance = 0f)
    {
        stopDistance = Mathf.Max(0f, newStopDistance);
        retreatDistance = Mathf.Clamp(newRetreatDistance, 0f, stopDistance);
    }

    public void SetMovementPaused(bool paused)
    {
        isMovementPaused = paused;
        if (paused && rb != null)
            ApplyVelocity(Vector2.zero);
    }

    public void SetVelocityOverride(Vector2 velocity)
    {
        hasVelocityOverride = true;
        velocityOverride = velocity;
    }

    public void ClearVelocityOverride()
    {
        hasVelocityOverride = false;
        velocityOverride = Vector2.zero;
    }

    private void ResolveTarget()
    {
        if (targetOverride != null && targetOverride != transform)
        {
            target = targetOverride;
            return;
        }

        if (string.IsNullOrEmpty(playerTag))
            return;

        Transform foundTarget = GameObject.FindGameObjectWithTag(playerTag)?.transform;
        if (foundTarget != null && foundTarget != transform)
            target = foundTarget;
    }

    private void ApplyVelocity(Vector2 velocity)
    {
        rb.linearVelocity = velocity;
        bool movingNow = velocity.sqrMagnitude > 0.001f;
        if (movingNow != wasMoving)
        {
            wasMoving = movingNow;
            OnMovingChanged?.Invoke(movingNow);
        }
    }

    private void UpdateFacingX(float directionX)
    {
        if (Mathf.Abs(directionX) < 0.05f)
            return;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (directionX >= 0f ? 1f : -1f);
        transform.localScale = scale;
    }

    protected virtual void OnDrawGizmosSelected()
    {
        if (stopDistance > 0f)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, stopDistance);
        }

        if (retreatDistance > 0f)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, retreatDistance);
        }
    }
}
