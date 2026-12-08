using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaserBeam : MonoBehaviour
{
    private readonly RaycastHit2D[] raycastHits = new RaycastHit2D[32];
    private LineRenderer lineRenderer;
    private Transform origin;
    private Vector2 aimDirection = Vector2.right;
    private float range;
    private float damageInterval;
    private float nextDamageTime;
    private int damage;
    private bool isActive;
    private Material generatedMaterial;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
        lineRenderer.sortingOrder = 30;
        lineRenderer.enabled = false;
    }

    public void Configure(
        Transform beamOrigin,
        float beamRange,
        float width,
        int beamDamage,
        float tickInterval,
        Material beamMaterial,
        Color beamColor)
    {
        origin = beamOrigin;
        range = Mathf.Max(0.1f, beamRange);
        damage = Mathf.Max(1, beamDamage);
        damageInterval = Mathf.Max(0.01f, tickInterval);
        isActive = true;

        lineRenderer.startWidth = Mathf.Max(0.01f, width);
        lineRenderer.endWidth = Mathf.Max(0.01f, width);
        lineRenderer.startColor = beamColor;
        lineRenderer.endColor = beamColor;

        if (beamMaterial != null)
        {
            lineRenderer.sharedMaterial = beamMaterial;
        }
        else if (lineRenderer.sharedMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogError("A laser material is required because the default sprite shader was not found.", this);
                return;
            }

            generatedMaterial = new Material(shader);
            generatedMaterial.name = "Generated Laser Material";
            lineRenderer.sharedMaterial = generatedMaterial;
        }
    }

    public void SetAimDirection(Vector2 direction)
    {
        if (direction == Vector2.zero)
            return;

        aimDirection = direction.normalized;
        isActive = true;
    }

    public void PauseBeam()
    {
        if (lineRenderer != null)
            lineRenderer.enabled = false;
    }

    public void StopBeam()
    {
        isActive = false;
        if (lineRenderer != null)
            lineRenderer.enabled = false;
    }

    private void LateUpdate()
    {
        if (!isActive || origin == null || Time.timeScale <= 0f)
        {
            lineRenderer.enabled = false;
            return;
        }

        lineRenderer.enabled = true;
        Vector3 start = origin.position;
        Vector2 rayOrigin = start;
        float endDistance = range;
        EnemyHealth target = null;
        int hitCount = Physics2D.Raycast(
            rayOrigin,
            aimDirection,
            ContactFilter2D.noFilter,
            raycastHits,
            range
        );

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = raycastHits[i];
            if (hit.collider == null
                || hit.collider.transform == transform
                || hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.distance >= endDistance)
                continue;

            endDistance = hit.distance;
            target = hit.collider.GetComponent<EnemyHealth>();
            if (target == null)
                target = hit.collider.GetComponentInParent<EnemyHealth>();
        }

        Vector3 end = start + (Vector3)(aimDirection * endDistance);
        lineRenderer.SetPosition(0, start);
        lineRenderer.SetPosition(1, end);

        if (target != null && Time.time >= nextDamageTime)
        {
            target.TakeDamage(damage);
            nextDamageTime = Time.time + damageInterval;
        }
    }

    private void OnDestroy()
    {
        if (generatedMaterial != null)
            Destroy(generatedMaterial);
    }
}
