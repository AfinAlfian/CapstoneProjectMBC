using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EnemyBossNecromancerAttack : EnemyAttackBase
{
    [Header("Default Attack (Dark Orb)")]
    [Tooltip("Prefab proyektil besar dengan komponen EnemyProjectile.")]
    public GameObject darkOrbPrefab;
    public Transform firePoint;
    [Min(1f)] public float attackRange = 11f;
    [Min(0.2f)] public float orbCooldown = 2.2f;
    [Tooltip("Kecepatan lebih lambat dari peluru biasa, namun ber-damage lebih besar.")]
    [Min(0.5f)] public float orbSpeed = 4.5f;
    [Min(1)] public int orbDamage = 2;
    [Min(0.5f)] public float orbLifetime = 5f;

    [Header("Summon Skill")]
    public GameObject meleeEnemyPrefab;
    public GameObject rangedEnemyPrefab;
    [Min(0.5f)] public float summonCooldown = 6f;
    [Tooltip("Jeda awal sebelum summon pertama setelah Boss aktif.")]
    [Min(0f)] public float initialSummonDelay = 3f;
    [Min(1)] public int summonsPerCast = 1;
    [Tooltip("Batas maksimal minion hidup hasil summon agar Boss tidak spam.")]
    [Min(1)] public int maxSummonedMinions = 4;
    [Min(0.5f)] public float minSummonOffset = 1.5f;
    [Min(0.5f)] public float maxSummonOffset = 2.8f;
    [Tooltip("Jeda berhenti singkat saat Boss melakukan animasi summon.")]
    [Min(0f)] public float summonCastPause = 0.35f;

    [Header("Movement Coordination")]
    [Min(0f)] public float safeDistance = 5f;
    public bool syncDistancesToMovement = true;
    [Range(0.5f, 1f)] public float preferredStopRangeRatio = 0.85f;

    [Header("Necromancer Events (Animator / VFX / SFX Hooks)")]
    public UnityEvent OnDarkOrbFired;
    public UnityEvent OnSummonCast;
    public UnityEvent<GameObject> OnMinionSummoned;

    private readonly List<GameObject> activeMinions = new List<GameObject>();
    private float nextOrbTime;
    private float nextSummonTime;
    private bool isSummoning;

    public int ActiveMinionCount
    {
        get
        {
            CleanupDeadMinions();
            return activeMinions.Count;
        }
    }

    protected virtual void Start()
    {
        if (darkOrbPrefab == null)
        {
            Debug.LogWarning("Assign a Dark Orb prefab with EnemyProjectile to EnemyBossNecromancerAttack.", this);
        }
        else if (darkOrbPrefab.GetComponent<EnemyProjectile>() == null)
        {
            Debug.LogError("Dark Orb prefab on EnemyBossNecromancerAttack must have an EnemyProjectile component.", this);
        }

        if (meleeEnemyPrefab == null && rangedEnemyPrefab == null)
        {
            Debug.LogWarning("Assign at least one minion prefab (meleeEnemyPrefab / rangedEnemyPrefab) to EnemyBossNecromancerAttack.", this);
        }

        if (syncDistancesToMovement && movement != null)
        {
            float stopDist = Mathf.Max(safeDistance, attackRange * preferredStopRangeRatio);
            movement.ConfigureDistances(stopDist, safeDistance);
        }

        nextSummonTime = Time.time + initialSummonDelay;
    }

    protected virtual void Update()
    {
        if (isSummoning || !CanAct())
            return;

        // Prioritaskan proyektil agar summon berulang tidak menahan serangan jarak jauh.
        if (darkOrbPrefab != null && Time.time >= nextOrbTime && movement.DistanceToTarget <= attackRange)
        {
            FireDarkOrb();
            nextOrbTime = Time.time + orbCooldown;
            return;
        }

        // Summon minion hanya jika slot tersedia dan cooldown summon siap.
        if (HasAnyMinionPrefab() && Time.time >= nextSummonTime)
        {
            CleanupDeadMinions();
            if (activeMinions.Count < maxSummonedMinions)
            {
                StartCoroutine(PerformSummonRoutine());
                return;
            }
        }
    }

    private void FireDarkOrb()
    {
        Transform spawnPoint = firePoint != null ? firePoint : transform;
        Vector2 direction = ((Vector2)movement.Target.position - (Vector2)spawnPoint.position).normalized;
        if (direction == Vector2.zero)
            direction = Vector2.right;

        EnemyProjectile orb = SpawnProjectile(
            darkOrbPrefab,
            spawnPoint.position,
            direction,
            orbSpeed,
            orbDamage,
            orbLifetime
        );

        if (orb != null)
        {
            NotifyAttack();
            OnDarkOrbFired?.Invoke();
        }
    }

    private IEnumerator PerformSummonRoutine()
    {
        isSummoning = true;
        nextSummonTime = Time.time + summonCooldown;

        if (summonCastPause > 0f)
            movement.SetMovementPaused(true);

        if (animator != null)
            animator.SetTrigger("Attack2");

        OnSummonCast?.Invoke();

        if (summonCastPause > 0f)
            yield return new WaitForSeconds(summonCastPause);

        if (summonCastPause > 0f && movement != null)
            movement.SetMovementPaused(false);

        if (health == null || !health.IsDead)
        {
            CleanupDeadMinions();
            int slotsAvailable = Mathf.Max(0, maxSummonedMinions - activeMinions.Count);
            int toSpawn = Mathf.Min(summonsPerCast, slotsAvailable);

            for (int i = 0; i < toSpawn; i++)
            {
                SpawnRandomMinion();
            }
        }

        isSummoning = false;
    }

    private void SpawnRandomMinion()
    {
        GameObject prefab = PickRandomMinionPrefab();
        if (prefab == null)
            return;

        float minOffset = Mathf.Min(minSummonOffset, maxSummonOffset);
        float maxOffset = Mathf.Max(minSummonOffset, maxSummonOffset);
        float angleRad = Random.Range(0f, Mathf.PI * 2f);
        float radius = Random.Range(minOffset, maxOffset);
        Vector3 offset = new Vector3(Mathf.Cos(angleRad) * radius, Mathf.Sin(angleRad) * radius, 0f);

        GameObject minion = Instantiate(prefab, transform.position + offset, Quaternion.identity);
        activeMinions.Add(minion);
        OnMinionSummoned?.Invoke(minion);
    }

    private bool HasAnyMinionPrefab()
    {
        return meleeEnemyPrefab != null || rangedEnemyPrefab != null;
    }

    private GameObject PickRandomMinionPrefab()
    {
        if (meleeEnemyPrefab != null && rangedEnemyPrefab != null)
            return Random.value < 0.5f ? meleeEnemyPrefab : rangedEnemyPrefab;

        return meleeEnemyPrefab != null ? meleeEnemyPrefab : rangedEnemyPrefab;
    }

    private void CleanupDeadMinions()
    {
        for (int i = activeMinions.Count - 1; i >= 0; i--)
        {
            GameObject minion = activeMinions[i];
            if (minion == null)
            {
                activeMinions.RemoveAt(i);
                continue;
            }

            EnemyHealth minionHealth = minion.GetComponent<EnemyHealth>();
            if (minionHealth != null && minionHealth.IsDead)
            {
                activeMinions.RemoveAt(i);
            }
        }
    }

    private void OnDisable()
    {
        isSummoning = false;
        if (movement != null)
            movement.SetMovementPaused(false);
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

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, Mathf.Max(minSummonOffset, maxSummonOffset));
    }
}
