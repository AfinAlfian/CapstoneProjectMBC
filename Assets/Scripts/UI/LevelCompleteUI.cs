using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LevelCompleteUI : MonoBehaviour
{
    public GameObject panel;
    public TextMeshProUGUI scoreText;

    public string nextLevelName;
    public string mainMenuName = "MainMenu";

    public void Show()
    {
        panel.SetActive(true);
        Time.timeScale = 0f;

        if (GameManager.instance != null)
        {
            scoreText.text = "Score: " + GameManager.instance.score;
        }
    }

    public void NextLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextLevelName);
    }

    public void QuitToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuName);
    }
}