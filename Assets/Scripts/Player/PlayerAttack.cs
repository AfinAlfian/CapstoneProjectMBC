using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    public GameObject projectilePrefab;
    public Transform firePoint;
    [Min(0.01f)] public float attackInterval = 0.5f;
    public float projectileSpeed = 10f;
    [Min(0.05f)] public float projectileLifetime = 3f;

    private Camera aimCamera;
    private float nextAttackTime;

    void Start()
    {
        if (projectilePrefab == null)
        {
            Debug.LogError("Assign a projectile prefab to PlayerAttack.", this);
            enabled = false;
            return;
        }

        if (projectilePrefab.GetComponent<PlayerProjectile>() == null)
        {
            Debug.LogError("The projectile prefab must have a PlayerProjectile component.", this);
            enabled = false;
            return;
        }

        aimCamera = Camera.main;
        if (aimCamera == null)
        {
            Debug.LogError("PlayerAttack requires a camera tagged MainCamera.", this);
            enabled = false;
        }
    }

    void Update()
    {
        if (Time.time < nextAttackTime)
            return;

        Fire();
        nextAttackTime = Time.time + Mathf.Max(attackInterval, 0.01f);
    }

    void Fire()
    {
        Transform spawnPoint = firePoint != null ? firePoint : transform;
        Ray mouseRay = aimCamera.ScreenPointToRay(Input.mousePosition);
        Plane aimPlane = new Plane(Vector3.forward, spawnPoint.position);
        if (!aimPlane.Raycast(mouseRay, out float distance))
            return;

        Vector2 direction = ((Vector2)mouseRay.GetPoint(distance) - (Vector2)spawnPoint.position).normalized;
        if (direction == Vector2.zero)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        GameObject projectileObject = Instantiate(
            projectilePrefab,
            spawnPoint.position,
            Quaternion.Euler(0f, 0f, angle)
        );

        projectileObject.GetComponent<PlayerProjectile>().Launch(
            direction,
            projectileSpeed,
            projectileLifetime
        );
    }
}
