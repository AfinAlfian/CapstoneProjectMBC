using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Main Panels")]
    public GameObject mainMenuPanel;
    public GameObject hudPanel;
    public GameObject powerUpPanel;
    public GameObject gameOverPanel;

    [Header("In-Game HUD")]
    public Slider playerHealthBar;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI roundText;
    [Tooltip("Tombol Exit di pojok kanan atas HUD (otomatis disembunyikan saat Power-Up Panel terbuka).")]
    public Button exitHUDButton;

    [Header("Boss HUD")]
    [Tooltip("Parent GameObject yang berisi bossNameText dan bossHealthBar (tersembunyi secara default).")]
    public GameObject bossHPGroup;
    public TextMeshProUGUI bossNameText;
    public Slider bossHealthBar;

    [Header("Power-Up Selection Panel")]
    public Button[] powerUpCards = new Button[3];
    public TextMeshProUGUI[] cardTitles = new TextMeshProUGUI[3];
    public TextMeshProUGUI[] cardDescriptions = new TextMeshProUGUI[3];
    public Button discardButton;

    [Header("Game Over Panel")]
    public TextMeshProUGUI finalScoreText;

    [Header("Settings")]
    [Tooltip("Jika aktif, game mulai dari Main Menu (Time.timeScale = 0f) dan hanya mainMenuPanel yang aktif.")]
    public bool startAtMainMenu = true;

    [Header("Events (Hooks untuk Sistem Gameplay / Audio / Power-Up)")]
    public UnityEvent OnGameStarted;
    public UnityEvent OnGameOverShown;
    public UnityEvent<int> OnPowerUpCardSelected;
    public UnityEvent OnPowerUpDiscarded;

    public event Action<int> OnPowerUpSelectedAction;
    public event Action OnPowerUpDiscardedAction;

    private static bool skipMainMenuOnNextLoad;
    private static bool forceMainMenuOnNextLoad;

    private void Start()
    {
        SetBossBarActive(false);
        SetPanelActive(powerUpPanel, false);

        if (forceMainMenuOnNextLoad)
        {
            forceMainMenuOnNextLoad = false;
            skipMainMenuOnNextLoad = false;
            ShowMainMenu();
            return;
        }

        if (skipMainMenuOnNextLoad)
        {
            skipMainMenuOnNextLoad = false;
            ShowHUD();
            return;
        }

        if (startAtMainMenu)
            ShowMainMenu();
        else
            ShowHUD();
    }

    public void ShowMainMenu()
    {
        if (PowerUpManager.Instance != null)
            PowerUpManager.Instance.ForceCloseSelection(false);

        SetPanelActive(powerUpPanel, false);
        SetPanelActive(gameOverPanel, false);
        SetPanelActive(hudPanel, false);
        SetBossBarActive(false);
        SetExitHUDButtonActive(false);
        SetPanelActive(mainMenuPanel, true);
        Time.timeScale = 0f;
        if (SoundManager.instance != null)
            SoundManager.instance.PlayMenuBGM();
    }

    public void ShowHUD()
    {
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(powerUpPanel, false);
        SetPanelActive(gameOverPanel, false);
        SetPanelActive(hudPanel, true);
        SetExitHUDButtonActive(true);
        Time.timeScale = 1f;
        if (SoundManager.instance != null)
            SoundManager.instance.PlayGameBGM();
        OnGameStarted?.Invoke();
    }

    public void ShowGameOver(int finalScore)
    {
        if (PowerUpManager.Instance != null)
            PowerUpManager.Instance.ForceCloseSelection(false);

        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(hudPanel, false);
        SetPanelActive(powerUpPanel, false);
        SetPanelActive(gameOverPanel, true);
        SetBossBarActive(false);
        SetExitHUDButtonActive(false);

        if (finalScoreText != null)
            finalScoreText.text = "SCORE : " + finalScore;

        Time.timeScale = 0f;
        if (SoundManager.instance != null)
            SoundManager.instance.PlayMenuBGM();
        OnGameOverShown?.Invoke();
    }

    public void UpdatePlayerHealth(int currentHealth, int maxHealth)
    {
        if (playerHealthBar == null)
            return;

        playerHealthBar.maxValue = Mathf.Max(1, maxHealth);
        playerHealthBar.value = Mathf.Clamp(currentHealth, 0, maxHealth);
    }

    public void UpdateScore(int score)
    {
        if (scoreText == null)
            return;

        scoreText.text = "SCORE : " + score;
    }

    public void UpdateRound(int round)
    {
        if (roundText == null)
            return;

        roundText.text = "ROUND " + round;
    }

    public void SetBossBarActive(bool active)
    {
        GameObject target = bossHPGroup != null
            ? bossHPGroup
            : (bossHealthBar != null ? bossHealthBar.gameObject : null);

        if (target != null)
            target.SetActive(active);
    }

    public void SetBossName(string rawBossName)
    {
        if (bossNameText == null)
            return;

        bossNameText.text = CleanBossName(rawBossName);
    }

    public void UpdateBossHealth(int currentHealth, int maxHealth)
    {
        if (bossHealthBar == null)
            return;

        bossHealthBar.maxValue = Mathf.Max(1, maxHealth);
        bossHealthBar.value = Mathf.Clamp(currentHealth, 0, maxHealth);
    }

    public void SetExitHUDButtonActive(bool active)
    {
        if (exitHUDButton == null)
            return;

        exitHUDButton.gameObject.SetActive(active);
        exitHUDButton.interactable = active;
    }

    public void ShowPowerUpSelection()
    {
        SetExitHUDButtonActive(false);
        SetPanelActive(powerUpPanel, true);

        if (discardButton != null)
        {
            discardButton.gameObject.SetActive(true);
            discardButton.interactable = true;
        }

        Time.timeScale = 0f;
    }

    public void ShowPowerUpSelection(string[] titles, string[] descriptions)
    {
        int cardCount = powerUpCards != null ? powerUpCards.Length : 0;
        for (int i = 0; i < cardCount; i++)
        {
            string title = (titles != null && i < titles.Length) ? titles[i] : string.Empty;
            string description = (descriptions != null && i < descriptions.Length) ? descriptions[i] : string.Empty;
            SetPowerUpCardContent(i, title, description);
        }

        ShowPowerUpSelection();
    }

    public void SetPowerUpCardContent(int index, string title, string description)
    {
        if (index < 0)
            return;

        if (cardTitles != null && index < cardTitles.Length && cardTitles[index] != null)
            cardTitles[index].text = title;

        if (cardDescriptions != null && index < cardDescriptions.Length && cardDescriptions[index] != null)
            cardDescriptions[index].text = description;
    }

    public void OnSelectPowerUpCard(int index)
    {
        SetPanelActive(powerUpPanel, false);
        SetExitHUDButtonActive(true);
        Time.timeScale = 1f;
        OnPowerUpCardSelected?.Invoke(index);
        OnPowerUpSelectedAction?.Invoke(index);
    }

    public void OnDiscardPowerUpClicked()
    {
        SetPanelActive(powerUpPanel, false);
        SetExitHUDButtonActive(true);
        Time.timeScale = 1f;
        OnPowerUpDiscarded?.Invoke();
        OnPowerUpDiscardedAction?.Invoke();
    }

    public void OnPlayButtonClicked()
    {
        ShowHUD();
    }

    public void OnExitHUDButtonClicked()
    {
        OnMainMenuButtonClicked();
    }

    public void OnRestartButtonClicked()
    {
        PrepareForSceneReload(showMainMenuAfterLoad: false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OnMainMenuButtonClicked()
    {
        PrepareForSceneReload(showMainMenuAfterLoad: true);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void PrepareForSceneReload(bool showMainMenuAfterLoad)
    {
        if (PowerUpManager.Instance != null)
            PowerUpManager.Instance.ForceCloseSelection(false);

        if (GameManager.instance != null)
            GameManager.instance.ResetScore();

        SetPanelActive(powerUpPanel, false);
        SetPanelActive(gameOverPanel, false);
        SetPanelActive(hudPanel, false);
        SetBossBarActive(false);

        forceMainMenuOnNextLoad = showMainMenuAfterLoad;
        skipMainMenuOnNextLoad = !showMainMenuAfterLoad;
        Time.timeScale = showMainMenuAfterLoad ? 0f : 1f;
    }

    public void OnQuitButtonClicked()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public static string CleanBossName(string rawName)
    {
        if (string.IsNullOrEmpty(rawName))
            return string.Empty;

        return rawName.Replace("(Clone)", string.Empty).Trim();
    }

    private static void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
            panel.SetActive(active);
    }
}
