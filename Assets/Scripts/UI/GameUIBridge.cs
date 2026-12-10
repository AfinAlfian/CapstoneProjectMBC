using System.Collections;
using UnityEngine;

public class GameUIBridge : MonoBehaviour
{
    [Header("References (Auto-Find if Empty)")]
    public UIManager uiManager;
    public PlayerHealth playerHealth;
    public EnemySpawner enemySpawner;

    [Header("Score Settings")]
    [Tooltip("Skor cadangan jika EnemyHealth.scoreValue bernilai 0 pada musuh biasa.")]
    [Min(0)] public int defaultRegularEnemyScore = 100;
    [Tooltip("Skor cadangan jika EnemyHealth.scoreValue bernilai 0 pada Boss.")]
    [Min(0)] public int defaultBossScore = 500;
    [Tooltip("Sinkronkan skor dengan GameManager.instance jika ada di scene.")]
    public bool syncWithGameManager = true;

    [Header("Round Settings")]
    [Min(1)] public int startingRound = 1;
    [Tooltip("Otomatis naik ronde saat Boss dikalahkan.")]
    public bool advanceRoundOnBossDefeated = true;

    [Header("Boss Room Detection")]
    [Tooltip("Interval cek Boss yang baru aktif di ruangan Boss (misal setelah Player diteleport).")]
    [Min(0.05f)] public float bossActiveCheckInterval = 0.25f;

    [Header("Game Over Settings")]
    [Tooltip("Jeda (real-time detik) sebelum panel Game Over muncul setelah Player mati (0 = langsung muncul).")]
    [Min(0f)] public float gameOverDelay = 0f;

    private int currentScore;
    private int currentRound;
    private EnemyHealth activeBossHealth;
    private float nextBossCheckTime;
    private bool gameOverTriggered;

    public int CurrentScore => currentScore;
    public int CurrentRound => currentRound;

    private void Awake()
    {
        if (uiManager == null)
            uiManager = GetComponent<UIManager>();

        if (uiManager == null)
            uiManager = FindFirstObjectByType<UIManager>();

        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (enemySpawner == null)
            enemySpawner = FindFirstObjectByType<EnemySpawner>();
    }

    private void OnEnable()
    {
        EnemyHealth.OnAnyEnemySpawned += HandleEnemySpawned;
        EnemyHealth.OnAnyEnemyHealthChanged += HandleEnemyHealthChanged;
        EnemyHealth.OnAnyEnemyDied += HandleEnemyDied;

        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += HandlePlayerHealthChanged;
            playerHealth.OnPlayerDied += HandlePlayerDied;
        }
    }

    private void OnDisable()
    {
        EnemyHealth.OnAnyEnemySpawned -= HandleEnemySpawned;
        EnemyHealth.OnAnyEnemyHealthChanged -= HandleEnemyHealthChanged;
        EnemyHealth.OnAnyEnemyDied -= HandleEnemyDied;

        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= HandlePlayerHealthChanged;
            playerHealth.OnPlayerDied -= HandlePlayerDied;
        }

        activeBossHealth = null;
    }

    private void Start()
    {
        gameOverTriggered = false;
        activeBossHealth = null;
        nextBossCheckTime = 0f;
        currentRound = Mathf.Max(1, startingRound);
        currentScore = 0;

        if (syncWithGameManager && GameManager.instance != null)
            GameManager.instance.ResetScore();

        if (uiManager != null)
        {
            uiManager.UpdateScore(currentScore);
            uiManager.UpdateRound(currentRound);

            if (playerHealth != null)
                uiManager.UpdatePlayerHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        DetectActiveBossInScene();
    }

    private void Update()
    {
        if (gameOverTriggered)
            return;

        // Jika Boss yang sedang dipantau hilang / dinonaktifkan, sembunyikan Boss Bar
        if (activeBossHealth != null && (!activeBossHealth.gameObject.activeInHierarchy || activeBossHealth.IsDead))
        {
            EnemyHealth previousBoss = activeBossHealth;
            activeBossHealth = null;
            if (!TryBindAnotherAliveBoss(previousBoss) && uiManager != null)
                uiManager.SetBossBarActive(false);
        }

        // Cek berkala jika Boss di ruangan Boss baru diaktifkan (SetActive(true)) setelah Player diteleport
        if (activeBossHealth == null && Time.time >= nextBossCheckTime)
        {
            nextBossCheckTime = Time.time + bossActiveCheckInterval;
            DetectActiveBossInScene();
        }
    }

    public void AddScore(int amount)
    {
        if (amount <= 0)
            return;

        currentScore += amount;

        if (syncWithGameManager && GameManager.instance != null)
            GameManager.instance.AddScore(amount);

        if (uiManager != null)
            uiManager.UpdateScore(currentScore);
    }

    public void ResetScore()
    {
        currentScore = 0;

        if (syncWithGameManager && GameManager.instance != null)
            GameManager.instance.ResetScore();

        if (uiManager != null)
            uiManager.UpdateScore(currentScore);
    }

    public void NextRound()
    {
        currentRound++;
        if (uiManager != null)
            uiManager.UpdateRound(currentRound);
    }

    public void SetRound(int round)
    {
        currentRound = Mathf.Max(1, round);
        if (uiManager != null)
            uiManager.UpdateRound(currentRound);
    }

    private void DetectActiveBossInScene()
    {
        EnemyHealth[] existingEnemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        for (int i = 0; i < existingEnemies.Length; i++)
        {
            EnemyHealth enemy = existingEnemies[i];
            if (enemy != null && enemy.isBoss && !enemy.IsDead && enemy.gameObject.activeInHierarchy)
            {
                BindBossBar(enemy);
                return;
            }
        }

        if (uiManager != null)
            uiManager.SetBossBarActive(false);
    }

    private void HandlePlayerHealthChanged(int currentHealth, int maxHealth)
    {
        if (uiManager != null)
            uiManager.UpdatePlayerHealth(currentHealth, maxHealth);
    }

    private void HandlePlayerDied()
    {
        if (gameOverTriggered || uiManager == null)
            return;

        gameOverTriggered = true;

        if (gameOverDelay > 0f)
            StartCoroutine(ShowGameOverAfterDelay());
        else
            uiManager.ShowGameOver(currentScore);
    }

    private IEnumerator ShowGameOverAfterDelay()
    {
        yield return new WaitForSecondsRealtime(gameOverDelay);
        if (uiManager != null)
            uiManager.ShowGameOver(currentScore);
    }

    private void HandleEnemySpawned(EnemyHealth enemy)
    {
        if (enemy == null || !enemy.isBoss || enemy.IsDead)
            return;

        BindBossBar(enemy);
    }

    private void HandleEnemyHealthChanged(EnemyHealth enemy, int currentHealth, int maxHealth)
    {
        if (enemy == null || !enemy.isBoss)
            return;

        if (enemy.IsDead || currentHealth <= 0)
            return;

        if (activeBossHealth != enemy)
            BindBossBar(enemy);
        else if (uiManager != null)
        {
            uiManager.SetBossBarActive(true);
            uiManager.UpdateBossHealth(currentHealth, maxHealth);
        }
    }

    private void HandleEnemyDied(EnemyHealth enemy)
    {
        if (enemy == null)
            return;

        int points = enemy.scoreValue > 0
            ? enemy.scoreValue
            : (enemy.isBoss ? defaultBossScore : defaultRegularEnemyScore);
        AddScore(points);

        if (!enemy.isBoss)
            return;

        if (activeBossHealth == enemy)
            activeBossHealth = null;

        if (!TryBindAnotherAliveBoss(enemy) && uiManager != null)
            uiManager.SetBossBarActive(false);

        if (advanceRoundOnBossDefeated)
            NextRound();
    }

    private void BindBossBar(EnemyHealth boss)
    {
        activeBossHealth = boss;
        if (uiManager == null || boss == null)
            return;

        uiManager.SetBossBarActive(true);
        uiManager.SetBossName(boss.gameObject.name);
        uiManager.UpdateBossHealth(boss.CurrentHealth, boss.MaxHealth);
    }

    private bool TryBindAnotherAliveBoss(EnemyHealth excludedBoss)
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyHealth candidate = enemies[i];
            if (candidate != null && candidate != excludedBoss && candidate.isBoss && !candidate.IsDead && candidate.gameObject.activeInHierarchy)
            {
                BindBossBar(candidate);
                return true;
            }
        }

        return false;
    }
}
