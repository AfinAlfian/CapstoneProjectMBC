using UnityEngine;

public class GameOverUI : MonoBehaviour
{
    public static GameOverUI instance;

    public GameObject panel;

    private bool isGameOver = false;
    private float timer = 0f;
    private float inputDelay = 1f;

    private PlayerHealth player;

    void Awake()
    {
        instance = this;
    }

    void Update()
    {
        if (!isGameOver) return;

        // pakai unscaled karena game di-pause
        timer += Time.unscaledDeltaTime;

        // tunggu delay dulu
        if (timer > inputDelay)
        {
            if (Input.anyKeyDown)
            {
                ContinueGame();
            }
        }
    }

    public void Show(PlayerHealth playerHealth)
    {
        panel.SetActive(true);
        Time.timeScale = 0f;

        isGameOver = true;
        timer = 0f;

        player = playerHealth;
    }

    void ContinueGame()
    {
        Time.timeScale = 1f;

        panel.SetActive(false);
        isGameOver = false;

        if (player != null)
        {
            player.RespawnFromGameOver();
        }
    }
}