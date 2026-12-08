using UnityEngine;

public enum ProjectileType
{
    Standard,
    Shotgun,
    TripleBarrel,
    Laser,
    Boomerang,
    CircleShot,
    HalfCircleShot
}

public class PlayerAttack : MonoBehaviour
{
    public GameObject projectilePrefab;
    public Transform firePoint;
    [Min(0.01f)] public float attackInterval = 0.5f;
    [Min(0.1f)] public float projectileSpeed = 10f;
    [Min(0.05f)] public float projectileLifetime = 3f;
    [Min(1)] public int projectileDamage = 1;
    [SerializeField] private ProjectileType currentProjectileType = ProjectileType.Standard;

    [Header("Projectile Sprites")]
    public Sprite standardProjectileSprite;
    public Sprite shotgunProjectileSprite;
    public Sprite tripleBarrelProjectileSprite;
    public Sprite boomerangSprite;
    public Sprite circleShotProjectileSprite;
    public Sprite halfCircleShotProjectileSprite;

    [Header("Shotgun")]
    [Min(1)] public int shotgunProjectileCount = 5;
    [Range(1f, 180f)] public float shotgunSpreadAngle = 70f;
    [Min(1)] public int shotgunDamage = 1;
    [Min(0.1f)] public float shotgunSpeed = 16f;
    [Min(0.1f)] public float shotgunRange = 4f;

    [Header("Triple Barrel")]
    [Min(1)] public int tripleBarrelProjectileCount = 3;
    [Min(0f)] public float tripleBarrelSpacing = 0.25f;
    [Min(1)] public int tripleBarrelDamage = 1;
    [Min(0.1f)] public float tripleBarrelSpeed = 12f;
    [Min(0.1f)] public float tripleBarrelRange = 8f;

    [Header("Laser")]
    [Min(0.1f)] public float laserRange = 12f;
    [Min(0.01f)] public float laserWidth = 0.12f;
    [Min(1)] public int laserDamage = 1;
    [Min(0.01f)] public float laserDamageInterval = 0.2f;
    public Material laserMaterial;
    public Color laserColor = Color.cyan;

    [Header("Boomerang")]
    [Min(1)] public int boomerangDamage = 1;
    [Min(0.1f)] public float boomerangSpeed = 10f;
    [Min(0.1f)] public float boomerangDistance = 5f;

    [Header("Circle Shot")]
    [Min(1)] public int circleShotProjectileCount = 16;
    [Min(1)] public int circleShotDamage = 1;
    [Min(0.1f)] public float circleShotSpeed = 10f;
    [Min(0.1f)] public float circleShotRange = 7f;

    [Header("Half-Circle Shot")]
    [Min(1)] public int halfCircleProjectileCount = 11;
    [Min(1)] public int halfCircleDamage = 1;
    [Min(0.1f)] public float halfCircleSpeed = 10f;
    [Min(0.1f)] public float halfCircleRange = 7f;

    private Camera aimCamera;
    private float nextAttackTime;
    private float projectileSpeedBonus;
    private int projectileDamageBonus;
    private LaserBeam laserBeam;

    public ProjectileType CurrentProjectileType => currentProjectileType;

    private void Start()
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
            return;
        }

        if (currentProjectileType == ProjectileType.Laser)
            ConfigureLaser();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            if (laserBeam != null)
                laserBeam.PauseBeam();
            return;
        }

        if (!TryGetAimDirection(out Vector2 direction, out Transform spawnPoint))
            return;

        if (currentProjectileType == ProjectileType.Laser)
        {
            if (laserBeam == null)
                ConfigureLaser();
            laserBeam.SetAimDirection(direction);
            return;
        }

        if (laserBeam != null)
            laserBeam.StopBeam();

        if (Time.time < nextAttackTime)
            return;

        Fire(direction, spawnPoint);
        nextAttackTime = Time.time + Mathf.Max(attackInterval, 0.01f);
    }

    public void SetProjectileType(ProjectileType projectileType)
    {
        if (!System.Enum.IsDefined(typeof(ProjectileType), projectileType))
        {
            Debug.LogError("The requested projectile type is not supported.", this);
            return;
        }

        currentProjectileType = projectileType;
        if (currentProjectileType == ProjectileType.Laser)
            ConfigureLaser();
        else if (laserBeam != null)
            laserBeam.StopBeam();
    }

    public void UpgradeFireRate(float intervalReduction)
    {
        float reduction = Mathf.Max(0f, intervalReduction);
        attackInterval = Mathf.Max(0.05f, attackInterval - reduction);
        laserDamageInterval = Mathf.Max(0.05f, laserDamageInterval - reduction);
        if (currentProjectileType == ProjectileType.Laser)
            ConfigureLaser();
    }

    public void UpgradeProjectileSpeed(float speedIncrease)
    {
        projectileSpeedBonus += Mathf.Max(0f, speedIncrease);
    }

    public void UpgradeProjectileDamage(int damageIncrease)
    {
        projectileDamageBonus += Mathf.Max(0, damageIncrease);
        if (currentProjectileType == ProjectileType.Laser)
            ConfigureLaser();
    }

    private bool TryGetAimDirection(out Vector2 direction, out Transform spawnPoint)
    {
        spawnPoint = firePoint != null ? firePoint : transform;
        direction = Vector2.zero;

        if (aimCamera == null)
            return false;

        Ray mouseRay = aimCamera.ScreenPointToRay(Input.mousePosition);
        Plane aimPlane = new Plane(Vector3.forward, spawnPoint.position);
        if (!aimPlane.Raycast(mouseRay, out float distance))
            return false;

        direction = ((Vector2)mouseRay.GetPoint(distance) - (Vector2)spawnPoint.position).normalized;
        return direction != Vector2.zero;
    }

    private void Fire(Vector2 direction, Transform spawnPoint)
    {
        switch (currentProjectileType)
        {
            case ProjectileType.Standard:
                ProjectilePatterns.FireSingle(
                    projectilePrefab,
                    spawnPoint.position,
                    direction,
                    GetSpeed(projectileSpeed),
                    projectileLifetime,
                    GetDamage(projectileDamage),
                    standardProjectileSprite
                );
                break;

            case ProjectileType.Shotgun:
                ProjectilePatterns.FireFan(
                    projectilePrefab,
                    spawnPoint.position,
                    direction,
                    shotgunProjectileCount,
                    shotgunSpreadAngle,
                    GetSpeed(shotgunSpeed),
                    shotgunRange,
                    GetDamage(shotgunDamage),
                    shotgunProjectileSprite
                );
                break;

            case ProjectileType.TripleBarrel:
                ProjectilePatterns.FireParallel(
                    projectilePrefab,
                    spawnPoint.position,
                    direction,
                    tripleBarrelProjectileCount,
                    tripleBarrelSpacing,
                    GetSpeed(tripleBarrelSpeed),
                    tripleBarrelRange,
                    GetDamage(tripleBarrelDamage),
                    tripleBarrelProjectileSprite
                );
                break;

            case ProjectileType.Boomerang:
                FireBoomerang(spawnPoint.position, direction);
                break;

            case ProjectileType.CircleShot:
                ProjectilePatterns.FireCircle(
                    projectilePrefab,
                    spawnPoint.position,
                    direction,
                    circleShotProjectileCount,
                    GetSpeed(circleShotSpeed),
                    circleShotRange,
                    GetDamage(circleShotDamage),
                    circleShotProjectileSprite
                );
                break;

            case ProjectileType.HalfCircleShot:
                ProjectilePatterns.FireFan(
                    projectilePrefab,
                    spawnPoint.position,
                    direction,
                    halfCircleProjectileCount,
                    180f,
                    GetSpeed(halfCircleSpeed),
                    halfCircleRange,
                    GetDamage(halfCircleDamage),
                    halfCircleShotProjectileSprite
                );
                break;
        }
    }

    private void FireBoomerang(Vector3 spawnPosition, Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        GameObject projectileObject = Instantiate(
            projectilePrefab,
            spawnPosition,
            Quaternion.Euler(0f, 0f, angle)
        );

        PlayerProjectile playerProjectile = projectileObject.GetComponent<PlayerProjectile>();
        playerProjectile.enabled = false;

        BoomerangProjectile boomerang = projectileObject.AddComponent<BoomerangProjectile>();
        boomerang.Launch(
            direction,
            GetSpeed(boomerangSpeed),
            boomerangDistance,
            GetDamage(boomerangDamage),
            transform,
            boomerangSprite
        );
    }

    private int GetDamage(int baseDamage)
    {
        return Mathf.Max(1, baseDamage + projectileDamageBonus);
    }

    private float GetSpeed(float baseSpeed)
    {
        return Mathf.Max(0.1f, baseSpeed + projectileSpeedBonus);
    }

    private void ConfigureLaser()
    {
        if (laserBeam == null)
            laserBeam = GetComponent<LaserBeam>() ?? gameObject.AddComponent<LaserBeam>();

        laserBeam.Configure(
            firePoint != null ? firePoint : transform,
            laserRange,
            laserWidth,
            GetDamage(laserDamage),
            laserDamageInterval,
            laserMaterial,
            laserColor
        );
    }

    private void OnDisable()
    {
        if (laserBeam != null)
            laserBeam.StopBeam();
    }
}
