using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class EndlessRoundManager : MonoBehaviour
{
    [Header("Scene References")]
    public string mapSceneName = "GameMap";
    public PlayerHealth playerHealth;
    public UIManager uiManager;

    [Header("Regular Rounds")]
    [Min(1)] public int regularRoundsPerCycle = 3;
    public GameObject[] regularEnemyPrefabs;
    [Tooltip("Assign one empty GameObject Transform for each regular enemy spawn location.")]
    public Transform[] regularSpawnPoints;
    public Vector3 leftPlayerPosition = new Vector3(0.5f, 0.5f, 0f);

    [Header("Boss Round")]
    public GameObject[] bossPrefabs;
    [Tooltip("Set Size and assign one Transform per boss spawn location; one is chosen randomly per boss round.")]
    public Transform[] bossSpawnPoints;
    public Vector3 bossPlayerPosition = new Vector3(30.5f, 0.5f, 0f);
    [Min(0f)] public float bossDefeatTransitionDelay = 1f;

    [Header("Difficulty per Boss Cycle")]
    [Min(0)] public int healthIncreasePerCycle = 1;
    [Min(0)] public int damageIncreasePerCycle = 1;
    [Min(0f)] public float moveSpeedIncreasePerCycle = 0.25f;

    private readonly HashSet<EnemyHealth> activeRegularEnemies = new HashSet<EnemyHealth>();
    private readonly Dictionary<EnemyHealth, UnityAction> deathHandlers = new Dictionary<EnemyHealth, UnityAction>();
    private EnemyHealth activeBoss;
    private PowerUpManager powerUpManager;
    private Rigidbody2D playerRigidbody;
    private Coroutine startupRoutine;
    private Coroutine bossTransitionRoutine;
    private int currentRegularRound = 1;
    private int currentRound = 1;
    private int difficultyCycle;
    private bool startRequested;
    private bool runActive;
    private bool waitingForPowerUp;
    private bool bossRoundActive;

    public int CurrentCycle => difficultyCycle + 1;
    public int CurrentRound => currentRound;
    public bool IsRunActive => runActive;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (uiManager == null)
            uiManager = FindFirstObjectByType<UIManager>();

        if (playerHealth != null)
            playerRigidbody = playerHealth.GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        if (uiManager == null)
            uiManager = FindFirstObjectByType<UIManager>();
        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (uiManager != null)
            uiManager.OnGameStarted.AddListener(StartRun);
        if (playerHealth != null)
            playerHealth.OnPlayerDied += HandlePlayerDied;
    }

    private void Start()
    {
        if (uiManager == null || !uiManager.startAtMainMenu)
            StartRun();
    }

    private void OnDisable()
    {
        if (uiManager != null)
            uiManager.OnGameStarted.RemoveListener(StartRun);
        if (playerHealth != null)
            playerHealth.OnPlayerDied -= HandlePlayerDied;

        DetachAllDeathHandlers();
    }

    private void StartRun()
    {
        if (startRequested || runActive || playerHealth == null)
            return;

        startRequested = true;
        startupRoutine = StartCoroutine(WaitForMapAndStartRun());
    }

    private IEnumerator WaitForMapAndStartRun()
    {
        float timeout = Time.realtimeSinceStartup + 30f;
        Scene loadedMap = default(Scene);
        TilemapNavMeshBuilder2D navMeshBuilder = null;
        while (Time.realtimeSinceStartup < timeout)
        {
            loadedMap = SceneManager.GetSceneByName(mapSceneName);
            if (loadedMap.isLoaded)
            {
                navMeshBuilder = FindNavMeshBuilder(loadedMap);
                if (navMeshBuilder != null && navMeshBuilder.HasUsableNavMesh)
                    break;
            }

            yield return null;
        }

        if (!loadedMap.isLoaded || navMeshBuilder == null || !navMeshBuilder.HasUsableNavMesh)
        {
            Debug.LogError($"Map '{mapSceneName}' did not provide a usable Tilemap NavMesh; the endless run was not started.", this);
            startRequested = false;
            startupRoutine = null;
            yield break;
        }

        ClearExistingEnemies();
        powerUpManager = playerHealth.GetComponent<PowerUpManager>();
        if (powerUpManager == null)
        {
            Debug.LogError("EndlessRoundManager requires PowerUpManager on the Player.", playerHealth);
            startRequested = false;
            startupRoutine = null;
            yield break;
        }

        difficultyCycle = 0;
        currentRegularRound = 1;
        currentRound = 1;
        runActive = true;
        startupRoutine = null;
        MovePlayerTo(leftPlayerPosition);
        SpawnRegularRound();
    }

    private static TilemapNavMeshBuilder2D FindNavMeshBuilder(Scene mapScene)
    {
        GameObject[] roots = mapScene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            TilemapNavMeshBuilder2D builder = roots[i].GetComponentInChildren<TilemapNavMeshBuilder2D>(true);
            if (builder != null)
                return builder;
        }

        return null;
    }

    private void SpawnRegularRound()
    {
        if (!runActive || playerHealth.IsDead)
            return;

        bossRoundActive = false;
        waitingForPowerUp = false;
        activeRegularEnemies.Clear();
        if (uiManager != null)
            uiManager.UpdateRound(currentRound);

        if (regularSpawnPoints == null || regularSpawnPoints.Length == 0)
        {
            Debug.LogError("Configure at least one regular enemy spawn point.", this);
            return;
        }

        int spawnedCount = 0;
        for (int i = 0; i < regularSpawnPoints.Length; i++)
        {
            GameObject prefab = PickRandomPrefab(regularEnemyPrefabs);
            if (prefab == null)
            {
                Debug.LogError("Configure at least one regular enemy prefab.", this);
                return;
            }

            Transform spawnPoint = regularSpawnPoints[i];
            if (spawnPoint == null)
            {
                Debug.LogError($"Regular spawn point at index {i} is not assigned.", this);
                continue;
            }

            GameObject enemy = SpawnEnemy(prefab, spawnPoint.position, false);
            if (enemy != null)
                spawnedCount++;
        }

        if (spawnedCount == 0)
            Debug.LogError("No regular enemies could be spawned; the round will remain active.", this);
    }

    private void BeginPowerUpReward()
    {
        if (!runActive || waitingForPowerUp || bossRoundActive)
            return;

        waitingForPowerUp = true;
        if (powerUpManager == null || !powerUpManager.OpenRoundChoice(HandlePowerUpChoiceCompleted))
            Debug.LogError("Could not open the power-up reward after clearing the round.", this);
    }

    private void HandlePowerUpChoiceCompleted()
    {
        if (!runActive || !waitingForPowerUp)
            return;

        waitingForPowerUp = false;
        if (currentRegularRound < regularRoundsPerCycle)
        {
            currentRegularRound++;
            currentRound++;
            SpawnRegularRound();
        }
        else
        {
            currentRound++;
            SpawnBossRound();
        }
    }

    private void SpawnBossRound()
    {
        if (!runActive || playerHealth.IsDead)
            return;

        bossRoundActive = true;
        if (uiManager != null)
            uiManager.UpdateRound(currentRound);
        MovePlayerTo(bossPlayerPosition);

        GameObject prefab = PickRandomPrefab(bossPrefabs);
        if (prefab == null)
        {
            Debug.LogError("Configure at least one boss prefab.", this);
            return;
        }

        List<Transform> availableBossSpawnPoints = new List<Transform>();
        if (bossSpawnPoints != null)
        {
            for (int i = 0; i < bossSpawnPoints.Length; i++)
            {
                if (bossSpawnPoints[i] != null)
                    availableBossSpawnPoints.Add(bossSpawnPoints[i]);
            }
        }

        if (availableBossSpawnPoints.Count == 0)
        {
            Debug.LogError("Assign at least one boss spawn point.", this);
            return;
        }

        Transform bossSpawnPoint = availableBossSpawnPoints[Random.Range(0, availableBossSpawnPoints.Count)];
        Vector3 spawnPosition = bossSpawnPoint.position;
        GameObject boss = SpawnEnemy(prefab, spawnPosition, true);
        if (boss == null)
            return;

        activeBoss = boss.GetComponent<EnemyHealth>();
        EnemyBossNecromancerAttack necromancer = boss.GetComponent<EnemyBossNecromancerAttack>();
        if (necromancer != null)
            necromancer.OnMinionSummoned.AddListener(ApplyDifficultyToEnemy);
    }

    private GameObject SpawnEnemy(GameObject prefab, Vector3 position, bool isBoss)
    {
        float sampleDistance = isBoss ? 0.25f : 1.5f;
        if (!TrySampleWalkablePosition(position, out Vector3 sampledPosition, sampleDistance))
        {
            Debug.LogError(
                isBoss
                    ? $"Boss spawn point {position} must be on or within {sampleDistance} units of the NavMesh."
                    : $"Enemy spawn position {position} is not on the NavMesh.",
                this);
            return null;
        }

        Vector3 spawnPosition = isBoss ? position : sampledPosition;
        GameObject enemy = Instantiate(prefab, spawnPosition, Quaternion.identity);
        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health == null)
        {
            Debug.LogError($"Enemy prefab '{prefab.name}' requires EnemyHealth.", prefab);
            enemy.SetActive(false);
            Destroy(enemy);
            return null;
        }

        if (isBoss)
            health.isBoss = true;

        ApplyDifficultyToEnemy(enemy);
        RegisterDeathHandler(health, isBoss);
        if (!isBoss)
            activeRegularEnemies.Add(health);

        return enemy;
    }

    private void RegisterDeathHandler(EnemyHealth health, bool isBoss)
    {
        UnityAction handler = () => HandleEnemyDied(health, isBoss);
        health.OnDeath.AddListener(handler);
        deathHandlers.Add(health, handler);
    }

    private void HandleEnemyDied(EnemyHealth health, bool isBoss)
    {
        UnregisterDeathHandler(health);

        if (!runActive)
            return;

        if (isBoss)
        {
            if (activeBoss != health || !bossRoundActive)
                return;

            activeBoss = null;
            if (bossTransitionRoutine == null)
                bossTransitionRoutine = StartCoroutine(ReturnToLeftMapAfterBossDefeat());
            return;
        }

        if (bossRoundActive || !activeRegularEnemies.Remove(health))
            return;

        if (activeRegularEnemies.Count == 0)
            BeginPowerUpReward();
    }

    private IEnumerator ReturnToLeftMapAfterBossDefeat()
    {
        if (bossDefeatTransitionDelay > 0f)
            yield return new WaitForSecondsRealtime(bossDefeatTransitionDelay);

        bossTransitionRoutine = null;
        if (!runActive || playerHealth.IsDead)
            yield break;

        difficultyCycle++;
        currentRegularRound = 1;
        currentRound++;
        bossRoundActive = false;
        MovePlayerTo(leftPlayerPosition);
        SpawnRegularRound();
    }

    private void ApplyDifficultyToEnemy(GameObject enemy)
    {
        if (enemy == null || difficultyCycle <= 0)
            return;

        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health != null && health.MaxHealth > 0)
            health.InitializeSpawnHealth(IncreaseStat(health.MaxHealth, healthIncreasePerCycle));

        EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
        if (movement != null)
            movement.moveSpeed += moveSpeedIncreasePerCycle * difficultyCycle;

        Enemy contactEnemy = enemy.GetComponent<Enemy>();
        if (contactEnemy != null)
            contactEnemy.damage = IncreaseStat(contactEnemy.damage, damageIncreasePerCycle);

        EnemyMeleeAttack meleeAttack = enemy.GetComponent<EnemyMeleeAttack>();
        if (meleeAttack != null)
            meleeAttack.meleeDamage = IncreaseStat(meleeAttack.meleeDamage, damageIncreasePerCycle);

        EnemyRangedAttack rangedAttack = enemy.GetComponent<EnemyRangedAttack>();
        if (rangedAttack != null)
            rangedAttack.projectileDamage = IncreaseStat(rangedAttack.projectileDamage, damageIncreasePerCycle);

        EnemyBossAttack bossAttack = enemy.GetComponent<EnemyBossAttack>();
        if (bossAttack != null)
        {
            bossAttack.meleeDamage = IncreaseStat(bossAttack.meleeDamage, damageIncreasePerCycle);
            bossAttack.projectileDamage = IncreaseStat(bossAttack.projectileDamage, damageIncreasePerCycle);
        }

        EnemyBossMeleeAttack bossMeleeAttack = enemy.GetComponent<EnemyBossMeleeAttack>();
        if (bossMeleeAttack != null)
        {
            bossMeleeAttack.meleeDamage = IncreaseStat(bossMeleeAttack.meleeDamage, damageIncreasePerCycle);
            bossMeleeAttack.dashDamage = IncreaseStat(bossMeleeAttack.dashDamage, damageIncreasePerCycle);
        }

        EnemyBossNecromancerAttack necromancerAttack = enemy.GetComponent<EnemyBossNecromancerAttack>();
        if (necromancerAttack != null)
            necromancerAttack.orbDamage = IncreaseStat(necromancerAttack.orbDamage, damageIncreasePerCycle);

        EnemyBossRangedAttack bossRangedAttack = enemy.GetComponent<EnemyBossRangedAttack>();
        if (bossRangedAttack != null)
            bossRangedAttack.projectileDamage = IncreaseStat(bossRangedAttack.projectileDamage, damageIncreasePerCycle);
    }

    private int IncreaseStat(int baseValue, int increase)
    {
        long scaledValue = (long)baseValue + (long)increase * difficultyCycle;
        return (int)System.Math.Min(int.MaxValue, System.Math.Max(1L, scaledValue));
    }

    private void MovePlayerTo(Vector3 position)
    {
        if (playerHealth == null)
            return;

        if (!TrySampleWalkablePosition(position, out Vector3 destination))
        {
            Debug.LogError($"Player destination {position} is not on the NavMesh.", this);
            return;
        }

        if (playerRigidbody != null)
        {
            playerRigidbody.linearVelocity = Vector2.zero;
            playerRigidbody.position = destination;
        }

        playerHealth.transform.position = destination;
    }

    private static bool TrySampleWalkablePosition(
        Vector3 position,
        out Vector3 sampledPosition,
        float maxDistance = 1.5f)
    {
        int notWalkableArea = NavMesh.GetAreaFromName("Not Walkable");
        int areaMask = notWalkableArea >= 0
            ? NavMesh.AllAreas & ~(1 << notWalkableArea)
            : NavMesh.AllAreas;

        if (NavMesh.SamplePosition(position, out NavMeshHit hit, maxDistance, areaMask))
        {
            sampledPosition = hit.position;
            return true;
        }

        sampledPosition = position;
        return false;
    }

    private void ClearExistingEnemies()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null)
                continue;

            enemies[i].gameObject.SetActive(false);
            Destroy(enemies[i].gameObject);
        }
    }

    private void HandlePlayerDied()
    {
        runActive = false;
        waitingForPowerUp = false;
        bossRoundActive = false;

        if (startupRoutine != null)
        {
            StopCoroutine(startupRoutine);
            startupRoutine = null;
        }

        if (bossTransitionRoutine != null)
        {
            StopCoroutine(bossTransitionRoutine);
            bossTransitionRoutine = null;
        }
    }

    private void DetachAllDeathHandlers()
    {
        foreach (KeyValuePair<EnemyHealth, UnityAction> entry in deathHandlers)
        {
            if (entry.Key != null)
                entry.Key.OnDeath.RemoveListener(entry.Value);
        }

        deathHandlers.Clear();
    }

    private void UnregisterDeathHandler(EnemyHealth health)
    {
        if (health == null || !deathHandlers.TryGetValue(health, out UnityAction handler))
            return;

        health.OnDeath.RemoveListener(handler);
        deathHandlers.Remove(health);
    }

    private static GameObject PickRandomPrefab(GameObject[] prefabs)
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

        int selectedIndex = Random.Range(0, validCount);
        for (int i = 0; i < prefabs.Length; i++)
        {
            if (prefabs[i] == null)
                continue;

            if (selectedIndex-- == 0)
                return prefabs[i];
        }

        return null;
    }
}
