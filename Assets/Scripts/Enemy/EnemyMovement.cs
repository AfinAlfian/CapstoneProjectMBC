using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody2D), typeof(NavMeshAgent))]
public class EnemyMovement : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Opsional: isi manual untuk testing. Jika kosong, otomatis mencari GameObject dengan Tag 'Player'.")]
    public Transform targetOverride;
    public string playerTag = "Player";
    [Min(0.1f)] public float targetSearchInterval = 0.5f;

    [Header("Movement Settings")]
    [Min(0f)] public float moveSpeed = 3f;
    [Min(0.1f)] public float runAnimationSpeedThreshold = 3.5f;
    [Min(0.01f)] public float navMeshAgentRadius = 0.3f;
    [Min(0.1f)] public float navMeshAgentAcceleration = 20f;
    [Min(0.1f)] public float navMeshSampleDistance = 1.5f;
    [Min(0.01f)] public float destinationUpdateInterval = 0.15f;
    [Min(0f)] public float destinationUpdateThreshold = 0.25f;
    [Tooltip("Jarak maksimal untuk mengejar Player. Nilai 0 berarti tidak terbatas.")]
    [Min(0f)] public float chaseRange = 15f;
    [Tooltip("Jarak berhenti saat mengejar Player (disinkronkan dengan jarak serang masing-masing tipe enemy).")]
    [Min(0f)] public float stopDistance = 1.2f;
    [Tooltip("Jika > 0, enemy akan mundur saat Player lebih dekat dari jarak ini (cocok untuk Ranged Enemy).")]
    [Min(0f)] public float retreatDistance = 0f;
    [Min(0.1f)] public float retreatSpeedMultiplier = 0.85f;
    public bool freezeZRotation = true;

    [Header("Obstacle Avoidance")]
    public LayerMask obstacleLayers = Physics2D.DefaultRaycastLayers;
    [Min(0f)] public float obstacleLookAhead = 0.8f;

    [Header("Visual Facing (Optional)")]
    [Tooltip("Flip localScale.x mengikuti arah gerakan horizontal (cocok untuk sprite 2D).")]
    public bool flipXToFaceTarget = true;

    [Header("Events (Animator / VFX / SFX Hooks)")]
    public UnityEvent<bool> OnMovingChanged;

    private Rigidbody2D rb;
    private NavMeshAgent navMeshAgent;
    private EnemyHealth health;
    private Animator animator;
    private Transform target;
    private float nextSearchTime;
    private readonly RaycastHit2D[] obstacleHits = new RaycastHit2D[16];
    private float nextNavMeshSampleTime;
    private float nextDestinationUpdateTime;
    private Vector3 lastDestination;
    private bool hasRequestedDestination;
    private bool hasWarnedMissingNavMesh;

    private bool wasMoving;
    private bool isMovementPaused;
    private bool hasVelocityOverride;
    private Vector2 velocityOverride;

    public Transform Target => target;
    public bool HasTarget => target != null && target.gameObject.activeInHierarchy;
    public float DistanceToTarget => HasTarget ? Vector2.Distance(CurrentPosition, (Vector2)target.position) : float.PositiveInfinity;
    public bool IsWithinChaseRange => HasTarget && (chaseRange <= 0f || DistanceToTarget <= chaseRange);
    public Vector2 DirectionToTarget => HasTarget ? ((Vector2)target.position - CurrentPosition).normalized : Vector2.zero;
    public bool IsMoving => hasVelocityOverride
        ? rb != null && rb.linearVelocity.sqrMagnitude > 0.001f
        : navMeshAgent != null && navMeshAgent.isOnNavMesh
        ? navMeshAgent.velocity.sqrMagnitude > 0.001f
        : rb != null && rb.linearVelocity.sqrMagnitude > 0.001f;
    public Vector2 CurrentVelocity => hasVelocityOverride
        ? rb != null ? rb.linearVelocity : Vector2.zero
        : navMeshAgent != null && navMeshAgent.isOnNavMesh
        ? new Vector2(navMeshAgent.velocity.x, navMeshAgent.velocity.y)
        : rb != null ? rb.linearVelocity : Vector2.zero;

    private Vector2 CurrentPosition => rb != null ? rb.position : (Vector2)transform.position;

    protected virtual void Awake()
    {
        if (GetComponent<PlayerMovement>() != null || CompareTag("Player"))
        {
            Debug.LogError("EnemyMovement tidak boleh dipasang pada GameObject Player.", this);
            enabled = false;
            return;
        }

        rb = GetComponent<Rigidbody2D>();
        navMeshAgent = GetComponent<NavMeshAgent>();
        if (navMeshAgent == null)
            navMeshAgent = gameObject.AddComponent<NavMeshAgent>();

        rb.gravityScale = 0f;

        if (freezeZRotation)
            rb.constraints |= RigidbodyConstraints2D.FreezeRotation;

        ConfigureNavMeshAgent();
        health = GetComponent<EnemyHealth>();
        animator = GetComponent<Animator>();
    }

    protected virtual void OnEnable()
    {
        ResolveTarget();
    }

    protected virtual void Start()
    {
        ResolveTarget();
        TryInitializeNavMeshAgent();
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

        if (flipXToFaceTarget && IsMoving)
            UpdateFacingX(CurrentVelocity.x);
    }

    protected virtual void FixedUpdate()
    {
        if (health != null && health.IsDead)
        {
            StopNavMeshAgent();
            ApplyVelocity(Vector2.zero);
            return;
        }

        if (isMovementPaused)
        {
            StopNavMeshAgent();
            ApplyVelocity(Vector2.zero);
            return;
        }

        if (hasVelocityOverride)
        {
            StopNavMeshAgent();
            if (navMeshAgent.isOnNavMesh)
                navMeshAgent.nextPosition = transform.position;
            ApplyVelocity(velocityOverride);
            return;
        }

        if (!IsWithinChaseRange)
        {
            StopNavMeshAgent();
            ApplyVelocity(Vector2.zero);
            return;
        }

        if (TryInitializeNavMeshAgent())
        {
            MoveWithNavMeshAgent();
            return;
        }

        MoveWithRigidbody();
    }

    private void MoveWithNavMeshAgent()
    {
        Vector2 toTarget = (Vector2)target.position - CurrentPosition;
        float distance = toTarget.magnitude;
        Vector2 direction = distance > 0.0001f ? toTarget / distance : Vector2.zero;

        if (retreatDistance > 0f && distance < retreatDistance)
        {
            Vector2 retreatDirection = direction.sqrMagnitude > 0.0001f ? -direction : Vector2.right;
            Vector2 retreatDestination = CurrentPosition + retreatDirection * (retreatDistance - distance + 1f);
            navMeshAgent.stoppingDistance = 0.05f;
            navMeshAgent.speed = moveSpeed * retreatSpeedMultiplier;

            if (NavMesh.SamplePosition(retreatDestination, out NavMeshHit hit, Mathf.Max(1f, retreatDistance), navMeshAgent.areaMask))
                UpdateAgentDestination(hit.position);
            else
            {
                StopNavMeshAgent();
                ApplyVelocity(Vector2.zero);
                return;
            }
        }
        else
        {
            navMeshAgent.stoppingDistance = stopDistance;
            navMeshAgent.speed = moveSpeed;
            UpdateAgentDestination(target.position);
        }

        navMeshAgent.isStopped = false;
        ApplyVelocity(new Vector2(navMeshAgent.velocity.x, navMeshAgent.velocity.y));
    }

    private void MoveWithRigidbody()
    {
        Vector2 toTarget = (Vector2)target.position - CurrentPosition;
        float distance = toTarget.magnitude;
        Vector2 direction = distance > 0.0001f ? toTarget / distance : Vector2.zero;

        if (retreatDistance > 0f && distance < retreatDistance)
        {
            ApplyVelocity(GetAvoidanceDirection(-direction) * (moveSpeed * retreatSpeedMultiplier));
        }
        else if (distance > stopDistance)
        {
            ApplyVelocity(GetAvoidanceDirection(direction) * moveSpeed);
        }
        else
        {
            ApplyVelocity(Vector2.zero);
        }
    }

    private void ConfigureNavMeshAgent()
    {
        navMeshAgent.updatePosition = false;
        navMeshAgent.updateRotation = false;
        navMeshAgent.updateUpAxis = false;
        navMeshAgent.baseOffset = 0f;
        navMeshAgent.radius = navMeshAgentRadius;
        navMeshAgent.speed = moveSpeed;
        navMeshAgent.acceleration = navMeshAgentAcceleration;
        navMeshAgent.stoppingDistance = stopDistance;
        navMeshAgent.autoBraking = true;
        navMeshAgent.autoRepath = true;
        int notWalkableArea = NavMesh.GetAreaFromName("Not Walkable");
        navMeshAgent.areaMask = notWalkableArea >= 0
            ? NavMesh.AllAreas & ~(1 << notWalkableArea)
            : NavMesh.AllAreas;
    }

    private bool TryInitializeNavMeshAgent()
    {
        if (navMeshAgent == null || !navMeshAgent.enabled)
            return false;

        if (navMeshAgent.isOnNavMesh)
            return true;

        if (Time.time < nextNavMeshSampleTime)
            return false;

        nextNavMeshSampleTime = Time.time + 0.5f;
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, navMeshSampleDistance, navMeshAgent.areaMask)
            && navMeshAgent.Warp(hit.position))
        {
            rb.position = new Vector2(hit.position.x, hit.position.y);
            hasRequestedDestination = false;
            return true;
        }

        if (!hasWarnedMissingNavMesh)
        {
            Debug.LogWarning(
                "Enemy tidak menemukan NavMesh di dekat posisinya. Movement memakai fallback Rigidbody2D sampai NavMesh tersedia.",
                this);
            hasWarnedMissingNavMesh = true;
        }

        return false;
    }

    private void UpdateAgentDestination(Vector3 destination)
    {
        bool targetMoved = !hasRequestedDestination
            || (destination - lastDestination).sqrMagnitude >= destinationUpdateThreshold * destinationUpdateThreshold;

        if (!targetMoved && Time.time < nextDestinationUpdateTime)
            return;

        if (navMeshAgent.SetDestination(destination))
        {
            lastDestination = destination;
            hasRequestedDestination = true;
        }

        nextDestinationUpdateTime = Time.time + destinationUpdateInterval;
    }

    private void StopNavMeshAgent()
    {
        if (navMeshAgent != null && navMeshAgent.isOnNavMesh)
            navMeshAgent.isStopped = true;

        hasRequestedDestination = false;
        UpdateMovingState(Vector2.zero);
    }

    private void UpdateMovingState(Vector2 velocity)
    {
        bool movingNow = velocity.sqrMagnitude > 0.001f;
        bool runningNow = movingNow && velocity.magnitude >= runAnimationSpeedThreshold;
        if (animator != null)
        {
            animator.SetFloat("Speed", moveSpeed > 0f ? velocity.magnitude / moveSpeed : 0f);
            animator.SetBool("IsWalking", movingNow && !runningNow);
            animator.SetBool("IsRunning", runningNow);
        }

        if (movingNow != wasMoving)
        {
            wasMoving = movingNow;
            OnMovingChanged?.Invoke(movingNow);
        }
    }

    public void ConfigureDistances(float newStopDistance, float newRetreatDistance = 0f)
    {
        stopDistance = Mathf.Max(0f, newStopDistance);
        retreatDistance = Mathf.Clamp(newRetreatDistance, 0f, stopDistance);
        if (navMeshAgent != null)
            navMeshAgent.stoppingDistance = stopDistance;
    }

    public void SetMovementPaused(bool paused)
    {
        isMovementPaused = paused;
        if (paused)
        {
            StopNavMeshAgent();
        }
        else if (navMeshAgent != null && navMeshAgent.isOnNavMesh)
        {
            navMeshAgent.isStopped = false;
            hasRequestedDestination = false;
        }

        if (paused && rb != null)
            ApplyVelocity(Vector2.zero);
    }

    public void SetVelocityOverride(Vector2 velocity)
    {
        hasVelocityOverride = true;
        velocityOverride = velocity;
        StopNavMeshAgent();
    }

    public void ClearVelocityOverride()
    {
        hasVelocityOverride = false;
        velocityOverride = Vector2.zero;
        hasRequestedDestination = false;
        if (navMeshAgent != null && navMeshAgent.isOnNavMesh)
            navMeshAgent.isStopped = false;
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
        UpdateMovingState(velocity);
    }

    private Vector2 GetAvoidanceDirection(Vector2 desiredDirection)
    {
        if (!TryGetBlockingHit(desiredDirection, out RaycastHit2D blockingHit))
            return desiredDirection;

        Vector2 bestDirection = Vector2.zero;
        float bestAlignment = float.NegativeInfinity;
        for (int angle = 45; angle <= 135; angle += 45)
        {
            Vector2 clockwise = Rotate(desiredDirection, angle);
            Vector2 counterClockwise = Rotate(desiredDirection, -angle);
            EvaluateAvoidanceDirection(clockwise, desiredDirection, ref bestDirection, ref bestAlignment);
            EvaluateAvoidanceDirection(counterClockwise, desiredDirection, ref bestDirection, ref bestAlignment);
        }

        if (bestDirection != Vector2.zero)
            return bestDirection;

        Vector2 slideDirection = new Vector2(-blockingHit.normal.y, blockingHit.normal.x);
        if (Vector2.Dot(-slideDirection, desiredDirection) > Vector2.Dot(slideDirection, desiredDirection))
            slideDirection = -slideDirection;

        return (slideDirection + blockingHit.normal * 0.25f).normalized;
    }

    private void EvaluateAvoidanceDirection(
        Vector2 candidate,
        Vector2 desiredDirection,
        ref Vector2 bestDirection,
        ref float bestAlignment)
    {
        if (TryGetBlockingHit(candidate, out _))
            return;

        float alignment = Vector2.Dot(candidate, desiredDirection);
        if (alignment <= bestAlignment)
            return;

        bestAlignment = alignment;
        bestDirection = candidate;
    }

    private bool TryGetBlockingHit(Vector2 direction, out RaycastHit2D blockingHit)
    {
        blockingHit = default(RaycastHit2D);
        if (obstacleLookAhead <= 0f || direction.sqrMagnitude <= 0.0001f)
            return false;

        int hitCount = rb.Cast(direction, obstacleHits, obstacleLookAhead);
        float nearestDistance = float.PositiveInfinity;
        bool foundBlockingHit = false;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = obstacleHits[i];
            if (!IsBlockingObstacle(hit.collider) || hit.distance >= nearestDistance)
                continue;

            blockingHit = hit;
            nearestDistance = hit.distance;
            foundBlockingHit = true;
        }

        return foundBlockingHit;
    }

    private bool IsBlockingObstacle(Collider2D candidate)
    {
        if (candidate == null || candidate.isTrigger || candidate.attachedRigidbody == rb)
            return false;

        if ((obstacleLayers.value & (1 << candidate.gameObject.layer)) == 0)
            return false;

        if (HasTarget && (candidate.transform == target || candidate.transform.IsChildOf(target)))
            return false;

        return candidate.GetComponentInParent<PlayerHealth>() == null
            && candidate.GetComponentInParent<EnemyMovement>() == null
            && candidate.GetComponentInParent<EnemyHealth>() == null;
    }

    private static Vector2 Rotate(Vector2 direction, float angle)
    {
        return Quaternion.Euler(0f, 0f, angle) * direction;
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

        if (chaseRange > 0f)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, chaseRange);
        }

        if (retreatDistance > 0f)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, retreatDistance);
        }
    }
}
