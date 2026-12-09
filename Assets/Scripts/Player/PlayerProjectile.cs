using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerProjectile : MonoBehaviour
{
    private static Sprite defaultSprite;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private int damage;
    private bool hasHit;

    public int Damage => damage;

    public bool TryRegisterHit()
    {
        if (hasHit || !isActiveAndEnabled)
            return false;

        hasHit = true;
        return true;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            if (spriteRenderer.sprite == null)
                spriteRenderer.sprite = CreateDefaultSprite();
            spriteRenderer.sortingOrder = 20;
        }
    }

    public void Launch(Vector2 direction, float speed, float lifetime, int projectileDamage, Sprite projectileSprite = null)
    {
        damage = Mathf.Max(0, projectileDamage);
        if (projectileSprite != null && spriteRenderer != null)
            spriteRenderer.sprite = projectileSprite;

        rb.linearVelocity = direction.normalized * speed;
        Destroy(gameObject, Mathf.Max(lifetime, 0.05f));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject, other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHit(
            collision.rigidbody != null ? collision.rigidbody.gameObject : collision.gameObject,
            collision.collider
        );
    }

    private void HandleHit(GameObject other, Collider2D hitCollider)
    {
        if (hitCollider.GetComponentInParent<PlayerProjectile>() != null)
            return;

        if (other.CompareTag("Player") || hitCollider.CompareTag("Player"))
            return;

        ShieldOrb shieldOrb = hitCollider.GetComponent<ShieldOrb>();
        if (shieldOrb == null)
            shieldOrb = hitCollider.GetComponentInParent<ShieldOrb>();
        if (shieldOrb != null)
            return;

        EnemyHealth enemyHealth = hitCollider.GetComponent<EnemyHealth>();
        if (enemyHealth == null)
            enemyHealth = hitCollider.GetComponentInParent<EnemyHealth>();
        if (enemyHealth == null)
            enemyHealth = other.GetComponent<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.HandlePlayerProjectile(this);
            Destroy(gameObject);
            return;
        }

        if (!TryRegisterHit())
            return;

        if (other.CompareTag("Enemy"))
            Destroy(other);

        Destroy(gameObject);
    }

    private static Sprite CreateDefaultSprite()
    {
        if (defaultSprite != null)
            return defaultSprite;

        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Default Player Projectile";
        texture.filterMode = FilterMode.Point;

        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                texture.SetPixel(x, y, distance <= 6f
                    ? (distance >= 4.5f ? new Color(1f, 0.55f, 0.12f) : new Color(1f, 0.95f, 0.45f))
                    : Color.clear);
            }
        }

        texture.Apply();
        defaultSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return defaultSprite;
    }
}
