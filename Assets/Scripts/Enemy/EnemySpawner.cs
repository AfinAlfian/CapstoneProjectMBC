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

    [Header("Boss Spawn (Timer Trigger)")]
    [Tooltip("Prefab Enemy_Boss yang akan dimunculkan satu kali saat timer habis.")]
    public GameObject bossPrefab;
    [Tooltip("Titik spawn khusus Boss. Jika kosong, akan memilih acak dari spawnPoints.")]
    public Transform bossSpawnPoint;
    [Tooltip("Waktu hitung mundur dalam detik sebelum Boss muncul (misal 30 atau 60 detik).")]
    [Min(0f)] public float bossSpawnTime = 30f;
    [Tooltip("Jika aktif, spawn musuh biasa akan berhenti otomatis begitu Boss muncul.")]
    public bool stopRegularSpawnOnBoss = true;

    [Header("Events (UI / VFX / SFX Hooks)")]
    public UnityEvent<GameObject> OnEnemySpawned;
    public UnityEvent<GameObject> OnBossSpawned;
    public UnityEvent OnBossDefeated;

    private readonly List<GameObject> activeRegularEnemies = new List<GameObject>();
    private float nextRegularSpawnTime;
    private float bossTimerRemaining;
    private bool bossSpawned;
    private GameObject spawnedBoss;

    public int ActiveRegularEnemyCount
    {
        get
        {
            CleanupActiveEnemies();
            return activeRegularEnemies.Count;
        }
    }

    public bool HasBossSpawned => bossSpawned;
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
        if (bossSpawned || bossPrefab == null)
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
        if (bossSpawned && stopRegularSpawnOnBoss)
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
        activeRegularEnemies.Add(enemy);
        OnEnemySpawned?.Invoke(enemy);
        return enemy;
    }

    public GameObject SpawnBoss()
    {
        if (bossSpawned || bossPrefab == null)
            return null;

        bossSpawned = true;

        Transform point = bossSpawnPoint != null ? bossSpawnPoint : GetRandomValidSpawnPoint(spawnPoints);
        Vector3 spawnPos = point != null ? point.position : transform.position;
        Quaternion spawnRot = point != null ? point.rotation : Quaternion.identity;

        spawnedBoss = Instantiate(bossPrefab, spawnPos, spawnRot);

        EnemyHealth bossHealth = spawnedBoss.GetComponent<EnemyHealth>();
        if (bossHealth != null)
            bossHealth.OnDeath.AddListener(HandleBossDeath);

        OnBossSpawned?.Invoke(spawnedBoss);
        return spawnedBoss;
    }

    private void HandleBossDeath()
    {
        OnBossDefeated?.Invoke();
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
