using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerProjectile : MonoBehaviour
{
    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
    }

    public void Launch(Vector2 direction, float speed, float lifetime)
    {
        rb.linearVelocity = direction.normalized * speed;
        Destroy(gameObject, Mathf.Max(lifetime, 0.05f));
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHit(collision.rigidbody != null ? collision.rigidbody.gameObject : collision.gameObject);
    }

    void HandleHit(GameObject other)
    {
        if (other.CompareTag("Player"))
            return;

        if (other.CompareTag("Enemy"))
            Destroy(other);

        Destroy(gameObject);
    }
}
