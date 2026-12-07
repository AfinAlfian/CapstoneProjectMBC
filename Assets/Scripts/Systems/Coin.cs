using UnityEngine;

public class Coin : MonoBehaviour
{
    public int value = 1;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            GameManager.instance.AddScore(value);

            if (SoundManager.instance != null)
                SoundManager.instance.PlaySound(SoundManager.instance.coinSound);

            Destroy(gameObject);
        }
    }
}