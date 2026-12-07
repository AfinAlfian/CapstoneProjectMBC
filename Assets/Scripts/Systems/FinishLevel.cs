using UnityEngine;

public class FinishLevel : MonoBehaviour
{
    public LevelCompleteUI levelCompleteUI;

    private bool isFinished = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isFinished) return;

        if (collision.CompareTag("Player"))
        {
            isFinished = true;

            // 🛑 Freeze game langsung
            Time.timeScale = 0f;

            // 🚫 Stop movement player (biar tidak slide)
            PlayerMovement player = collision.GetComponent<PlayerMovement>();
            if (player != null)
                player.enabled = false;

            Finish();
        }
    }

    void Finish()
    {
        Debug.Log("LEVEL COMPLETE!");

        if (levelCompleteUI != null)
        {
            levelCompleteUI.Show();
        }
        else
        {
            Debug.LogError("LevelCompleteUI belum di-assign!");
        }
    }
}