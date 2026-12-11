using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EnemySpawner : MonoBehaviour
{
    [Header("Regular Enemy Spawn")]
    [Tooltip("Daftar prefab musuh biasa yang akan di-spawn secara acak (misal Enemy_Ranged dan Enemy_Melee).")]
    public GameObject[] regularEnemyPrefabs;
    [Tooltip("Daftar titik muncul untuk musuh biasa.")]
    public Transform[] spawnPoints;
    [Min(0.1f)] public float spawnInterval = 3f;
    [Min(1)] public int maxActiveEnemies = 10;
    [Tooltip("Jika aktif, musuh pertama langsung muncul saat Start tanpa menunggu interval pertama.")]
    public bool spawnImmediatelyOnStart = false;

    [Header("Difficulty Scaling")]
    [Tooltip("Setiap interval ini, enemy baru mendapat peningkatan statistik.")]
    [Min(1f)] public float difficultyIncreaseInterval = 60f;
    [Min(0)] public int maxDifficultyLevel = 10;
    [Min(0)] public int healthIncreasePerLevel = 1;
    [Min(0)] public int damageIncreasePerLevel = 1;
    [Min(0f)] public float moveSpeedIncreasePerLevel = 0.25f;

    [Header("Boss Spawn (Timer Trigger)")]
    [Tooltip("Prefab Enemy_Boss yang akan dimunculkan saat timer habis.")]
    public GameObject bossPrefab;
    [Tooltip("Titik spawn khusus Boss. Jika kosong, akan memilih acak dari spawnPoints.")]
    public Transform bossSpawnPoint;
    [Tooltip("Waktu hitung mundur dalam detik sebelum Boss muncul (misal 30 atau 60 detik).")]
    [Min(0f)] public float bossSpawnTime = 30f;
    [Tooltip("Jumlah total kemunculan Boss. Boss berikutnya menunggu Boss aktif dikalahkan.")]
    [Min(0)] public int maxBossSpawns = 1;
    [Tooltip("Waktu tunggu sebelum Boss berikutnya muncul setelah Boss sebelumnya dikalahkan.")]
    [Min(0f)] public float bossRespawnInterval = 30f;
    [Tooltip("Jika aktif, spawn musuh biasa akan berhenti otomatis begitu Boss muncul.")]
    public bool stopRegularSpawnOnBoss = true;

    [Header("Events (UI / VFX / SFX Hooks)")]
    public UnityEvent<GameObject> OnEnemySpawned;
    public UnityEvent<GameObject> OnBossSpawned;
    public UnityEvent OnBossDefeated;

    private readonly List<GameObject> activeRegularEnemies = new List<GameObject>();
    private float nextRegularSpawnTime;
    private float bossTimerRemaining;
    private int bossSpawnCount;
    private bool bossActive;
    private GameObject spawnedBoss;

    public int ActiveRegularEnemyCount
    {
        get
        {
            CleanupActiveEnemies();
            return activeRegularEnemies.Count;
        }
    }

    public bool HasBossSpawned => bossSpawnCount > 0;
    public int BossSpawnCount => bossSpawnCount;
    public float BossSpawnTimeRemaining => Mathf.Max(0f, bossTimerRemaining);
    public GameObject SpawnedBoss => spawnedBoss;

    private void Start()
    {
        bossTimerRemaining = bossSpawnTime;
        nextRegularSpawnTime = spawnImmediatelyOnStart ? Time.time : Time.time + spawnInterval;
    }

    private void Update()
    {
        UpdateBossTimer();
        UpdateRegularSpawn();
    }

    private void UpdateBossTimer()
    {
        if (bossActive && spawnedBoss == null)
        {
            bossActive = false;
            if (bossSpawnCount < Mathf.Max(0, maxBossSpawns))
                bossTimerRemaining = Mathf.Max(0f, bossRespawnInterval);
        }

        if (bossActive || bossPrefab == null || bossSpawnCount >= Mathf.Max(0, maxBossSpawns))
            return;

        bossTimerRemaining -= Time.deltaTime;
        if (bossTimerRemaining <= 0f)
        {
            bossTimerRemaining = 0f;
            SpawnBoss();
        }
    }

    private void UpdateRegularSpawn()
    {
        if (HasBossSpawned && stopRegularSpawnOnBoss)
            return;

        if (Time.time < nextRegularSpawnTime)
            return;

        CleanupActiveEnemies();

        if (activeRegularEnemies.Count < maxActiveEnemies)
        {
            SpawnRandomRegularEnemy();
        }

        nextRegularSpawnTime = Time.time + spawnInterval;
    }

    public GameObject SpawnRandomRegularEnemy()
    {
        GameObject prefab = GetRandomValidPrefab(regularEnemyPrefabs);
        if (prefab == null)
            return null;

        Transform point = GetRandomValidSpawnPoint(spawnPoints);
        Vector3 spawnPos = point != null ? point.position : transform.position;
        Quaternion spawnRot = point != null ? point.rotation : Quaternion.identity;

        GameObject enemy = Instantiate(prefab, spawnPos, spawnRot);
        ApplyDifficulty(enemy);
        activeRegularEnemies.Add(enemy);
        OnEnemySpawned?.Invoke(enemy);
        return enemy;
    }

    public GameObject SpawnBoss()
    {
        if (bossActive || bossPrefab == null || bossSpawnCount >= Mathf.Max(0, maxBossSpawns))
            return null;

        Transform point = bossSpawnPoint != null ? bossSpawnPoint : GetRandomValidSpawnPoint(spawnPoints);
        Vector3 spawnPos = point != null ? point.position : transform.position;
        Quaternion spawnRot = point != null ? point.rotation : Quaternion.identity;

        spawnedBoss = Instantiate(bossPrefab, spawnPos, spawnRot);
        ApplyDifficulty(spawnedBoss);
        bossSpawnCount++;
        bossActive = true;

        EnemyHealth bossHealth = spawnedBoss.GetComponent<EnemyHealth>();
        if (bossHealth != null)
        {
            bossHealth.isBoss = true;
            bossHealth.OnDeath.AddListener(HandleBossDeath);
        }
        else
            Debug.LogWarning("The boss prefab should have an EnemyHealth component to track its defeat.", spawnedBoss);

        OnBossSpawned?.Invoke(spawnedBoss);
        return spawnedBoss;
    }

    private void HandleBossDeath()
    {
        bossActive = false;
        if (bossSpawnCount < Mathf.Max(0, maxBossSpawns))
            bossTimerRemaining = Mathf.Max(0f, bossRespawnInterval);

        OnBossDefeated?.Invoke();
    }

    private void ApplyDifficulty(GameObject enemy)
    {
        if (enemy == null)
            return;

        int level = Mathf.Min(
            Mathf.FloorToInt(Time.timeSinceLevelLoad / Mathf.Max(1f, difficultyIncreaseInterval)),
            Mathf.Max(0, maxDifficultyLevel)
        );
        if (level <= 0)
            return;

        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health != null)
        {
            health.InitializeSpawnHealth(
                AddPerLevel(health.MaxHealth, healthIncreasePerLevel, level)
            );
        }

        EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
        if (movement != null)
            movement.moveSpeed += moveSpeedIncreasePerLevel * level;

        Enemy contactDamage = enemy.GetComponent<Enemy>();
        if (contactDamage != null)
            contactDamage.damage = AddPerLevel(contactDamage.damage, damageIncreasePerLevel, level);

        EnemyMeleeAttack meleeAttack = enemy.GetComponent<EnemyMeleeAttack>();
        if (meleeAttack != null)
            meleeAttack.meleeDamage = AddPerLevel(meleeAttack.meleeDamage, damageIncreasePerLevel, level);

        EnemyRangedAttack rangedAttack = enemy.GetComponent<EnemyRangedAttack>();
        if (rangedAttack != null)
            rangedAttack.projectileDamage = AddPerLevel(rangedAttack.projectileDamage, damageIncreasePerLevel, level);

        EnemyBossAttack bossAttack = enemy.GetComponent<EnemyBossAttack>();
        if (bossAttack != null)
        {
            bossAttack.meleeDamage = AddPerLevel(bossAttack.meleeDamage, damageIncreasePerLevel, level);
            bossAttack.projectileDamage = AddPerLevel(bossAttack.projectileDamage, damageIncreasePerLevel, level);
        }
    }

    private int AddPerLevel(int baseValue, int increase, int level)
    {
        long scaledValue = (long)baseValue + (long)increase * level;
        return (int)System.Math.Min(int.MaxValue, System.Math.Max(1L, scaledValue));
    }

    private void CleanupActiveEnemies()
    {
        for (int i = activeRegularEnemies.Count - 1; i >= 0; i--)
        {
            GameObject enemy = activeRegularEnemies[i];
            if (enemy == null)
            {
                activeRegularEnemies.RemoveAt(i);
                continue;
            }

            EnemyHealth health = enemy.GetComponent<EnemyHealth>();
            if (health != null && health.IsDead)
            {
                activeRegularEnemies.RemoveAt(i);
            }
        }
    }

    private static GameObject GetRandomValidPrefab(GameObject[] prefabs)
    {
        if (prefabs == null || prefabs.Length == 0)
            return null;

        int validCount = 0;
        for (int i = 0; i < prefabs.Length; i++)
        {
            if (prefabs[i] != null)
                validCount++;
        }

        if (validCount == 0)
            return null;

        int targetIndex = Random.Range(0, validCount);
        for (int i = 0; i < prefabs.Length; i++)
        {
            if (prefabs[i] == null)
                continue;

            if (targetIndex == 0)
                return prefabs[i];

            targetIndex--;
        }

        return null;
    }

    private static Transform GetRandomValidSpawnPoint(Transform[] points)
    {
        if (points == null || points.Length == 0)
            return null;

        int validCount = 0;
        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] != null)
                validCount++;
        }

        if (validCount == 0)
            return null;

        int targetIndex = Random.Range(0, validCount);
        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null)
                continue;

            if (targetIndex == 0)
                return points[i];

            targetIndex--;
        }

        return null;
    }

    private void OnDrawGizmosSelected()
    {
        if (spawnPoints != null)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] != null)
                    Gizmos.DrawWireSphere(spawnPoints[i].position, 0.4f);
            }
        }

        if (bossSpawnPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(bossSpawnPoint.position, 0.7f);
        }
    }
}
