using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Tilemaps;

[DefaultExecutionOrder(-200)]
public class TilemapNavMeshBuilder2D : MonoBehaviour
{
    [Header("Tilemaps")]
    public Tilemap floorTilemap;
    public Tilemap wallTilemap;

    [Header("NavMesh")]
    [Min(0)] public int agentTypeId;
    [Min(0.01f)] public float agentRadius = 0.3f;
    [Min(0f)] public float minRegionArea = 0.5f;
    [Min(0.01f)] public float floorThickness = 0.05f;
    [Min(0.1f)] public float wallModifierDepth = 2f;

    private NavMeshData navMeshData;
    private NavMeshDataInstance navMeshDataInstance;

    public bool HasUsableNavMesh { get; private set; }

    private void Awake()
    {
        if (floorTilemap == null)
            floorTilemap = transform.Find("Floor")?.GetComponent<Tilemap>();
        if (wallTilemap == null)
            wallTilemap = transform.Find("Wall")?.GetComponent<Tilemap>();
    }

    private void Start()
    {
        if (!HasUsableNavMesh)
            BuildNavMesh();
    }

    private void OnDestroy()
    {
        if (navMeshDataInstance.valid)
            navMeshDataInstance.Remove();

        if (navMeshData != null)
            Destroy(navMeshData);

        HasUsableNavMesh = false;
    }

    public void RebuildNavMesh()
    {
        if (navMeshDataInstance.valid)
            navMeshDataInstance.Remove();

        if (navMeshData != null)
            Destroy(navMeshData);

        navMeshData = null;
        HasUsableNavMesh = false;
        BuildNavMesh();
    }

    private void BuildNavMesh()
    {
        HasUsableNavMesh = false;
        if (floorTilemap == null || wallTilemap == null)
        {
            Debug.LogError("TilemapNavMeshBuilder2D memerlukan Tilemap Floor dan Wall.", this);
            return;
        }

        int walkableArea = NavMesh.GetAreaFromName("Walkable");
        int notWalkableArea = NavMesh.GetAreaFromName("Not Walkable");
        if (walkableArea < 0 || notWalkableArea < 0)
        {
            Debug.LogError("Area NavMesh Walkable atau Not Walkable tidak ditemukan.", this);
            return;
        }

        NavMeshBuildSettings buildSettings = NavMesh.GetSettingsByID(agentTypeId);
        if (buildSettings.agentTypeID < 0)
        {
            Debug.LogError("Agent Type NavMesh yang dipilih tidak ditemukan.", this);
            return;
        }

        buildSettings.agentRadius = agentRadius;
        buildSettings.minRegionArea = minRegionArea;

        var sources = new List<NavMeshBuildSource>();
        int floorSourceCount = AddTileSources(floorTilemap, NavMeshBuildSourceShape.Box, walkableArea, floorThickness, true, sources);
        if (floorSourceCount == 0)
        {
            Debug.LogError("Tilemap Floor tidak memiliki tile untuk dijadikan ground NavMesh.", floorTilemap);
            return;
        }

        AddTileSources(wallTilemap, NavMeshBuildSourceShape.ModifierBox, notWalkableArea, wallModifierDepth, false, sources);

        Vector3 navMeshPosition = floorTilemap.transform.position;
        Quaternion navMeshRotation = floorTilemap.transform.rotation * Quaternion.Euler(90f, 0f, 0f);
        Bounds localBounds = CalculateLocalBounds(sources, navMeshPosition, navMeshRotation);
        localBounds.Expand(agentRadius * 2f + 0.1f);

        navMeshData = NavMeshBuilder.BuildNavMeshData(
            buildSettings,
            sources,
            localBounds,
            navMeshPosition,
            navMeshRotation);

        if (navMeshData == null)
        {
            Debug.LogError("NavMeshBuilder gagal membuat NavMesh dari tilemap Floor dan Wall.", this);
            return;
        }

        navMeshData.name = $"{gameObject.name}_RuntimeNavMesh";
        navMeshDataInstance = NavMesh.AddNavMeshData(navMeshData, navMeshPosition, navMeshRotation);
        HasUsableNavMesh = navMeshDataInstance.valid && NavMesh.CalculateTriangulation().vertices.Length > 0;
        if (!HasUsableNavMesh)
            Debug.LogError("NavMesh berhasil dibuat tetapi tidak memiliki area jalan yang dapat digunakan.", this);
    }

    private int AddTileSources(
        Tilemap tilemap,
        NavMeshBuildSourceShape shape,
        int area,
        float depth,
        bool extendBelowSurface,
        List<NavMeshBuildSource> sources)
    {
        int count = 0;
        BoundsInt cells = tilemap.cellBounds;
        Vector3 normal = tilemap.transform.forward;

        for (int z = cells.min.z; z < cells.max.z; z++)
        {
            for (int y = cells.min.y; y < cells.max.y; y++)
            {
                for (int x = cells.min.x; x < cells.max.x; x++)
                {
                    var cell = new Vector3Int(x, y, z);
                    if (!tilemap.HasTile(cell))
                        continue;

                    Vector3 origin = tilemap.CellToWorld(cell);
                    float width = (tilemap.CellToWorld(cell + Vector3Int.right) - origin).magnitude;
                    float height = (tilemap.CellToWorld(cell + Vector3Int.up) - origin).magnitude;
                    Vector3 center = tilemap.GetCellCenterWorld(cell);
                    if (extendBelowSurface)
                        center -= normal * (depth * 0.5f);

                    var source = new NavMeshBuildSource
                    {
                        shape = shape,
                        transform = Matrix4x4.TRS(center, tilemap.transform.rotation, Vector3.one),
                        size = new Vector3(width, height, depth),
                        area = area
                    };
                    sources.Add(source);
                    count++;
                }
            }
        }

        return count;
    }

    private static Bounds CalculateLocalBounds(
        List<NavMeshBuildSource> sources,
        Vector3 navMeshPosition,
        Quaternion navMeshRotation)
    {
        Matrix4x4 worldToNavMesh = Matrix4x4.TRS(navMeshPosition, navMeshRotation, Vector3.one).inverse;
        Bounds localBounds = default(Bounds);
        bool hasBounds = false;

        for (int i = 0; i < sources.Count; i++)
        {
            NavMeshBuildSource source = sources[i];
            Matrix4x4 localTransform = worldToNavMesh * source.transform;
            Vector3 center = localTransform.MultiplyPoint3x4(Vector3.zero);
            Vector3 halfWidth = localTransform.MultiplyVector(Vector3.right * (source.size.x * 0.5f));
            Vector3 halfHeight = localTransform.MultiplyVector(Vector3.up * (source.size.y * 0.5f));
            Vector3 halfDepth = localTransform.MultiplyVector(Vector3.forward * (source.size.z * 0.5f));
            Vector3 extents = Abs(halfWidth) + Abs(halfHeight) + Abs(halfDepth);
            var sourceBounds = new Bounds(center, extents * 2f);

            if (hasBounds)
                localBounds.Encapsulate(sourceBounds);
            else
            {
                localBounds = sourceBounds;
                hasBounds = true;
            }
        }

        return localBounds;
    }

    private static Vector3 Abs(Vector3 value)
    {
        return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
    }
}
