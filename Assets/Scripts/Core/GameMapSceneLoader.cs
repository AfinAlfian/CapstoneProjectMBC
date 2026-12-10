using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class GameMapSceneLoader : MonoBehaviour
{
    [SerializeField] private string mapSceneName = "GameMap";

    private void Awake()
    {
        Scene mapScene = SceneManager.GetSceneByName(mapSceneName);
        if (mapScene.isLoaded)
        {
            ConfigureLoadedMap(mapScene);
            return;
        }

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(mapSceneName, LoadSceneMode.Additive);
        if (loadOperation == null)
        {
            Debug.LogError($"Unable to load map scene '{mapSceneName}'. Ensure it is enabled in Build Settings.", this);
            return;
        }

        loadOperation.completed += _ =>
        {
            if (this == null)
                return;

            mapScene = SceneManager.GetSceneByName(mapSceneName);
            if (!mapScene.IsValid() || !mapScene.isLoaded)
            {
                Debug.LogError($"Map scene '{mapSceneName}' finished loading but is not available.", this);
                return;
            }

            ConfigureLoadedMap(mapScene);
        };
    }

    private void ConfigureLoadedMap(Scene mapScene)
    {
        TilemapNavMeshBuilder2D navMeshBuilder = null;
        foreach (GameObject root in mapScene.GetRootGameObjects())
        {
            Camera[] cameras = root.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < cameras.Length; i++)
                cameras[i].enabled = false;

            AudioListener[] listeners = root.GetComponentsInChildren<AudioListener>(true);
            for (int i = 0; i < listeners.Length; i++)
                listeners[i].enabled = false;

            if (navMeshBuilder == null)
                navMeshBuilder = root.GetComponentInChildren<TilemapNavMeshBuilder2D>(true);
        }

        if (navMeshBuilder == null)
            navMeshBuilder = AddMissingNavMeshBuilder(mapScene);

        if (navMeshBuilder == null)
        {
            Debug.LogError($"Map scene '{mapSceneName}' does not contain a TilemapNavMeshBuilder2D.", this);
        }
        else if (!navMeshBuilder.HasUsableNavMesh)
        {
            navMeshBuilder.RebuildNavMesh();
            if (!navMeshBuilder.HasUsableNavMesh)
                Debug.LogError($"Map scene '{mapSceneName}' failed to build a usable NavMesh.", navMeshBuilder);
        }

        Scene gameplayScene = gameObject.scene;
        if (!gameplayScene.IsValid() || !gameplayScene.isLoaded)
        {
            Debug.LogWarning("The gameplay scene is not loaded; it cannot be selected as the active scene.", this);
        }
        else if (SceneManager.GetActiveScene() != gameplayScene && !SceneManager.SetActiveScene(gameplayScene))
        {
            Debug.LogWarning("Could not keep the gameplay scene active after loading the map.", this);
        }
    }

    private TilemapNavMeshBuilder2D AddMissingNavMeshBuilder(Scene mapScene)
    {
        foreach (GameObject root in mapScene.GetRootGameObjects())
        {
            Grid grid = root.GetComponentInChildren<Grid>(true);
            if (grid == null)
                continue;

            Tilemap floor = null;
            Tilemap wall = null;
            Tilemap[] tilemaps = grid.GetComponentsInChildren<Tilemap>(true);
            for (int i = 0; i < tilemaps.Length; i++)
            {
                if (tilemaps[i].name == "Floor")
                    floor = tilemaps[i];
                else if (tilemaps[i].name == "Wall")
                    wall = tilemaps[i];
            }

            if (floor == null || wall == null)
                continue;

            TilemapNavMeshBuilder2D builder = grid.GetComponent<TilemapNavMeshBuilder2D>();
            if (builder == null)
            {
                Debug.LogWarning(
                    $"Map scene '{mapSceneName}' was missing its NavMesh builder; adding one to Grid at runtime.",
                    grid);
                builder = grid.gameObject.AddComponent<TilemapNavMeshBuilder2D>();
            }

            builder.floorTilemap = floor;
            builder.wallTilemap = wall;
            return builder;
        }

        return null;
    }
}
