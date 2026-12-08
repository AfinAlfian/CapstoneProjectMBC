using UnityEngine;

public static class ProjectilePatterns
{
    public static void FireSingle(
        GameObject prefab,
        Vector3 position,
        Vector2 direction,
        float speed,
        float lifetime,
        int damage,
        Sprite sprite)
    {
        Spawn(prefab, position, direction, speed, lifetime, damage, sprite);
    }

    public static void FireFan(
        GameObject prefab,
        Vector3 position,
        Vector2 centerDirection,
        int projectileCount,
        float spreadAngle,
        float speed,
        float range,
        int damage,
        Sprite sprite)
    {
        int count = Mathf.Max(1, projectileCount);
        float startAngle = -spreadAngle * 0.5f;
        float stepAngle = count == 1 ? 0f : spreadAngle / (count - 1);

        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Rotate(centerDirection, startAngle + stepAngle * i);
            Spawn(prefab, position, direction, speed, GetLifetime(range, speed), damage, sprite);
        }
    }

    public static void FireParallel(
        GameObject prefab,
        Vector3 position,
        Vector2 direction,
        int projectileCount,
        float spacing,
        float speed,
        float range,
        int damage,
        Sprite sprite)
    {
        int count = Mathf.Max(1, projectileCount);
        Vector2 perpendicular = new Vector2(-direction.y, direction.x);
        float firstOffset = -0.5f * (count - 1) * spacing;

        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPosition = position + (Vector3)(perpendicular * (firstOffset + i * spacing));
            Spawn(prefab, spawnPosition, direction, speed, GetLifetime(range, speed), damage, sprite);
        }
    }

    public static void FireCircle(
        GameObject prefab,
        Vector3 position,
        Vector2 startingDirection,
        int projectileCount,
        float speed,
        float range,
        int damage,
        Sprite sprite)
    {
        int count = Mathf.Max(1, projectileCount);
        float startAngle = Mathf.Atan2(startingDirection.y, startingDirection.x) * Mathf.Rad2Deg;
        float stepAngle = 360f / count;

        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Rotate(Vector2.right, startAngle + stepAngle * i);
            Spawn(prefab, position, direction, speed, GetLifetime(range, speed), damage, sprite);
        }
    }

    private static void Spawn(
        GameObject prefab,
        Vector3 position,
        Vector2 direction,
        float speed,
        float lifetime,
        int damage,
        Sprite sprite)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        GameObject projectileObject = Object.Instantiate(
            prefab,
            position,
            Quaternion.Euler(0f, 0f, angle)
        );

        PlayerProjectile projectile = projectileObject.GetComponent<PlayerProjectile>();
        if (projectile == null)
        {
            Debug.LogError("Projectile prefab must have a PlayerProjectile component.", projectileObject);
            Object.Destroy(projectileObject);
            return;
        }

        projectile.Launch(direction, speed, lifetime, damage, sprite);
    }

    private static float GetLifetime(float range, float speed)
    {
        return Mathf.Max(0.05f, range / Mathf.Max(speed, 0.1f));
    }

    private static Vector2 Rotate(Vector2 direction, float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        float sin = Mathf.Sin(radians);
        float cos = Mathf.Cos(radians);
        return new Vector2(
            direction.x * cos - direction.y * sin,
            direction.x * sin + direction.y * cos
        ).normalized;
    }
}
