using UnityEngine;
using System;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Score")]
    public int score = 0;
    public Action onScoreChanged;

    [Header("Checkpoint")]
    public Transform currentCheckpoint;
    private Checkpoint lastCheckpoint;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void AddScore(int amount)
    {
        score += amount;
        onScoreChanged?.Invoke();
    }

    public void ResetScore()
    {
        score = 0;
        onScoreChanged?.Invoke();
    }

    public void SetCheckpoint(Transform checkpointTransform)
    {
        Checkpoint newCheckpoint = checkpointTransform.GetComponent<Checkpoint>();

        if (lastCheckpoint != null)
        {
            lastCheckpoint.Deactivate();
        }

        lastCheckpoint = newCheckpoint;
        currentCheckpoint = checkpointTransform;

        Debug.Log("Checkpoint terbaru: " + checkpointTransform.name);
    }

    public void RespawnPlayer(GameObject player)
    {
        if (currentCheckpoint != null)
        {
            player.transform.position = currentCheckpoint.position;
        }
        else
        {
            Debug.LogWarning("Belum ada checkpoint aktif!");
        }
    }
}