using UnityEngine;

public class Enemy : MonoBehaviour
{
    public int damage = 1;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerHealth player = collision.gameObject.GetComponent<PlayerHealth>();
            if (player == null)
                player = collision.gameObject.GetComponentInParent<PlayerHealth>();

            if (player != null && !player.TryParryEnemyAttack(transform))
                player.TakeDamage(damage);
        }
    }
}