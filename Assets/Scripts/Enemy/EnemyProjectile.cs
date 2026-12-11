using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    [Header("Default Projectile Settings")]
    [Min(1)] public int damage = 1;
    [Min(0.05f)] public float lifetime = 3f;
    public bool ignoreOtherEnemies = true;
    [Tooltip("Jika aktif, proyektil melewati objek pada layer Wall.")]
    public bool pierceWalls;

    [Header("Events (VFX / SFX Hooks)")]
    public UnityEvent OnHitPlayer;
    public UnityEvent OnHitObstacle;

    private Rigidbody2D rb;
    private GameObject owner;
    private bool hasHit;
    private int wallLayer = -1;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        wallLayer = LayerMask.NameToLayer("Wall");
    }

    public void Launch(Vector2 direction, float speed, int projectileDamage, float projectileLifetime, GameObject projectileOwner = null)
    {
        Vector2 normalizedDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        damage = Mathf.Max(1, projectileDamage);
        lifetime = Mathf.Max(0.05f, projectileLifetime);
        owner = projectileOwner;

        float angle = Mathf.Atan2(normalizedDir.y, normalizedDir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        rb.linearVelocity = normalizedDir * speed;
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHit(collision.collider);
    }

    private void HandleHit(Collider2D hitCollider)
    {
        if (hasHit || hitCollider == null)
            return;

        GameObject hitObject = hitCollider.attachedRigidbody != null
            ? hitCollider.attachedRigidbody.gameObject
            : hitCollider.gameObject;

        if (owner != null && (hitObject == owner || hitCollider.transform.IsChildOf(owner.transform)))
            return;

        if (hitCollider.GetComponent<EnemyProjectile>() != null || hitObject.GetComponent<EnemyProjectile>() != null)
            return;

        if (ignoreOtherEnemies && (hitObject.GetComponent<EnemyHealth>() != null || hitObject.CompareTag("Enemy")))
            return;

        PlayerHealth playerHealth = hitObject.GetComponent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = hitCollider.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            hasHit = true;
            if (!playerHealth.TryParryEnemyAttack(transform))
            {
                playerHealth.TakeDamage(damage);
                OnHitPlayer?.Invoke();
            }
            Destroy(gameObject);
            return;
        }

        if (pierceWalls && wallLayer >= 0 &&
            (hitCollider.gameObject.layer == wallLayer || hitObject.layer == wallLayer))
            return;

        hasHit = true;
        OnHitObstacle?.Invoke();
        Destroy(gameObject);
    }
}
