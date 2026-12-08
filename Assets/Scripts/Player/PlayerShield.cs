using System.Collections.Generic;
using UnityEngine;

public class PlayerShield : MonoBehaviour
{
    private static Sprite defaultOrbSprite;
    private readonly List<ShieldOrb> orbs = new List<ShieldOrb>();
    private int maxOrbs = 5;
    private int damage = 1;
    private float orbitRadius = 1.2f;
    private float orbitSpeed = 100f;
    private float orbScale = 0.35f;
    private float hitRadius = 0.25f;
    private Sprite orbSprite;

    public int CurrentOrbs => orbs.Count;

    public void Configure(
        int maximumOrbs,
        int orbDamage,
        float radius,
        float rotationSpeed,
        float scale,
        float colliderRadius,
        Sprite sprite)
    {
        maxOrbs = Mathf.Max(1, maximumOrbs);
        damage = Mathf.Max(1, orbDamage);
        orbitRadius = Mathf.Max(0.1f, radius);
        orbitSpeed = rotationSpeed;
        orbScale = Mathf.Max(0.1f, scale);
        hitRadius = Mathf.Max(0.05f, colliderRadius);
        orbSprite = sprite;
    }

    public void Refill()
    {
        orbs.RemoveAll(orb => orb == null);
        while (orbs.Count < maxOrbs)
            CreateOrb();
    }

    public void RemoveOrb(ShieldOrb orb)
    {
        orbs.Remove(orb);
    }

    private void Update()
    {
        orbs.RemoveAll(orb => orb == null);
        if (orbs.Count == 0)
            return;

        float baseAngle = Time.time * orbitSpeed;
        for (int i = 0; i < orbs.Count; i++)
        {
            float angle = (baseAngle + 360f * i / orbs.Count) * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * orbitRadius;
            orbs[i].transform.position = transform.position + offset;
        }
    }

    private void CreateOrb()
    {
        GameObject orbObject = new GameObject("Player Shield Orb");
        orbObject.transform.position = transform.position;

        GameObject visualObject = new GameObject("Shield Orb Visual");
        visualObject.transform.SetParent(orbObject.transform, false);
        visualObject.transform.localScale = Vector3.one * orbScale;
        SpriteRenderer spriteRenderer = visualObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = orbSprite != null ? orbSprite : CreateDefaultOrbSprite();
        spriteRenderer.sortingOrder = 22;

        Rigidbody2D rb = orbObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = true;

        CircleCollider2D orbCollider = orbObject.AddComponent<CircleCollider2D>();
        orbCollider.isTrigger = true;
        orbCollider.radius = hitRadius;

        ShieldOrb orb = orbObject.AddComponent<ShieldOrb>();
        orb.Initialize(this, damage);
        orbs.Add(orb);
    }

    private static Sprite CreateDefaultOrbSprite()
    {
        if (defaultOrbSprite != null)
            return defaultOrbSprite;

        const int size = 20;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Default Shield Orb";
        texture.filterMode = FilterMode.Point;

        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                texture.SetPixel(x, y, distance <= 8f
                    ? (distance >= 6f ? new Color(0.2f, 0.8f, 1f) : new Color(0.7f, 0.95f, 1f))
                    : Color.clear);
            }
        }

        texture.Apply();
        defaultOrbSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return defaultOrbSprite;
    }
}
