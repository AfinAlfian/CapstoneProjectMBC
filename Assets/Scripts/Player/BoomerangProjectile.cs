using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BoomerangProjectile : MonoBehaviour
{
    private static Sprite defaultSprite;
    private readonly HashSet<EntityId> hitEnemies = new HashSet<EntityId>();
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Transform owner;
    private Vector2 outboundDirection;
    private float outboundDistance;
    private float speed;
    private int damage;
    private bool returning;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Launch(
        Vector2 direction,
        float projectileSpeed,
        float returnDistance,
        int projectileDamage,
        Transform projectileOwner,
        Sprite projectileSprite)
    {
        owner = projectileOwner;
        outboundDirection = direction.normalized;
        speed = Mathf.Max(0.1f, projectileSpeed);
        outboundDistance = Mathf.Max(0.1f, returnDistance);
        damage = Mathf.Max(1, projectileDamage);

        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = projectileSprite != null ? projectileSprite : CreateDefaultSprite();
            spriteRenderer.sortingOrder = 21;
        }

        rb.linearVelocity = outboundDirection * speed;
        Destroy(gameObject, outboundDistance * 2f / speed + 2f);
    }

    private void Update()
    {
        if (owner == null)
        {
            Destroy(gameObject);
            return;
        }

        if (!returning && Vector2.Distance(transform.position, owner.position) >= outboundDistance)
            returning = true;

        if (returning)
        {
            Vector2 towardOwner = ((Vector2)owner.position - (Vector2)transform.position).normalized;
            rb.linearVelocity = towardOwner * speed;

            if (Vector2.Distance(transform.position, owner.position) <= 0.25f)
                Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleEnemyHit(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleEnemyHit(collision.collider);
    }

    private void HandleEnemyHit(Collider2D other)
    {
        EnemyHealth enemy = other.GetComponent<EnemyHealth>();
        if (enemy == null)
            enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy == null || !hitEnemies.Add(enemy.GetEntityId()))
            return;

        enemy.TakeDamage(damage);
    }

    private static Sprite CreateDefaultSprite()
    {
        if (defaultSprite != null)
            return defaultSprite;

        const int size = 24;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Default Boomerang Projectile";
        texture.filterMode = FilterMode.Point;

        Vector2 left = new Vector2(3f, 4f);
        Vector2 corner = new Vector2(12f, 19f);
        Vector2 right = new Vector2(20f, 4f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 pixel = new Vector2(x, y);
                float distance = Mathf.Min(
                    DistanceToSegment(pixel, left, corner),
                    DistanceToSegment(pixel, corner, right)
                );
                texture.SetPixel(x, y, distance <= 2.5f
                    ? (distance >= 1.5f ? new Color(0.55f, 0.22f, 0.04f) : new Color(1f, 0.72f, 0.12f))
                    : Color.clear);
            }
        }

        texture.Apply();
        defaultSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return defaultSprite;
    }

    private static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
    {
        Vector2 segment = end - start;
        float lengthSquared = segment.sqrMagnitude;
        float projection = lengthSquared > 0f
            ? Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSquared)
            : 0f;
        return Vector2.Distance(point, start + segment * projection);
    }
}
