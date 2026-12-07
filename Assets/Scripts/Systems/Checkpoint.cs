using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    private bool isActivated = false;
    private SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") && !isActivated)
        {
            if (GameManager.instance != null)
            {
                GameManager.instance.SetCheckpoint(transform);
            }

            Activate();
        }
    }

    void Activate()
    {
        isActivated = true;

        Debug.Log("Checkpoint aktif: " + gameObject.name);

    }

    public void Deactivate()
    {
        isActivated = false;

    }
}