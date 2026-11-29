using UnityEngine;

public class PlayerMinimap : MonoBehaviour
{
    [Header("Map View")]
    public float mapRadius = 25f;
    public float cameraHeight = 80f;
    public int textureResolution = 256;

    [Header("Screen Position")]
    public Vector2 screenPosition = new Vector2(20f, 92f);
    public float screenSize = 150f;

    private Camera mapCamera;
    private RenderTexture mapTexture;
    private Texture2D playerMarker;
    private Texture2D enemyDot;
    private Texture2D enemyDotOutline;
    private EnemyHealth[] activeEnemies = new EnemyHealth[0];
    private float enemyRefreshTimer;

    void Awake()
    {
        CreateMapCamera();
        playerMarker = CreatePlayerMarker();
        enemyDot = CreateCircleMarker(12, new Color(1f, 0.08f, 0.08f, 1f));
        enemyDotOutline = CreateCircleMarker(16, new Color(0f, 0f, 0f, 0.95f));
    }

    void LateUpdate()
    {
        if (mapCamera == null)
            return;

        Vector3 playerPosition = transform.position;
        mapCamera.transform.position = playerPosition + Vector3.up * cameraHeight;

        enemyRefreshTimer -= Time.deltaTime;
        if (enemyRefreshTimer <= 0f)
        {
            activeEnemies = EnemyHealth.GetActiveEnemies();
            enemyRefreshTimer = 0.25f;
        }
    }

    void CreateMapCamera()
    {
        GameObject cameraObject = new GameObject("Player Minimap Camera");
        cameraObject.hideFlags = HideFlags.HideAndDontSave;

        mapCamera = cameraObject.AddComponent<Camera>();
        mapCamera.enabled = true;
        mapCamera.clearFlags = CameraClearFlags.SolidColor;
        mapCamera.backgroundColor = new Color(0.035f, 0.045f, 0.06f, 1f);
        mapCamera.orthographic = true;
        mapCamera.orthographicSize = mapRadius;
        mapCamera.nearClipPlane = 0.1f;
        mapCamera.farClipPlane = cameraHeight + 100f;
        mapCamera.depth = -10f;
        mapCamera.cullingMask = Camera.main != null
            ? Camera.main.cullingMask
            : Physics.DefaultRaycastLayers;

        mapTexture = new RenderTexture(
            textureResolution,
            textureResolution,
            16,
            RenderTextureFormat.ARGB32
        );
        mapTexture.name = "Player Minimap Texture";
        mapTexture.Create();
        mapCamera.targetTexture = mapTexture;

        cameraObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cameraObject.transform.position = transform.position + Vector3.up * cameraHeight;
    }

    Texture2D CreatePlayerMarker()
    {
        const int size = 16;
        Texture2D marker = new Texture2D(size, size, TextureFormat.RGBA32, false);
        marker.name = "Minimap Player Marker";
        marker.filterMode = FilterMode.Point;
        marker.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            float halfWidth = (y / (float)(size - 1)) * (size * 0.5f);
            for (int x = 0; x < size; x++)
            {
                float centerX = (size - 1) * 0.5f;
                bool inside = Mathf.Abs(x - centerX) <= halfWidth;
                marker.SetPixel(x, y, inside ? new Color(0.1f, 0.8f, 1f, 1f) : Color.clear);
            }
        }

        marker.Apply();
        return marker;
    }

    void OnGUI()
    {
        if (mapTexture == null || mapCamera == null)
            return;

        Rect mapRect = new Rect(screenPosition.x, screenPosition.y, screenSize, screenSize);
        Color oldColor = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.9f);
        GUI.DrawTexture(
            new Rect(mapRect.x - 3f, mapRect.y - 3f, mapRect.width + 6f, mapRect.height + 6f),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;
        GUI.DrawTexture(mapRect, mapTexture, ScaleMode.ScaleToFit, false);

        GUI.color = Color.white;
        GUI.Label(new Rect(mapRect.x + 7f, mapRect.y + 4f, 90f, 20f), "CITY MAP");

        GUI.color = Color.red;
        GUI.DrawTexture(
            new Rect(mapRect.x + 91f, mapRect.y + 9f, 8f, 8f),
            enemyDot
        );
        GUI.color = Color.white;
        GUI.Label(new Rect(mapRect.x + 102f, mapRect.y + 2f, 46f, 20f), "ENEMY");

        DrawEnemyMarkers(mapRect);
        DrawPlayerMarker(mapRect);

        GUI.color = oldColor;
    }

    void DrawEnemyMarkers(Rect mapRect)
    {
        if (activeEnemies == null)
            return;

        foreach (EnemyHealth enemy in activeEnemies)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy)
                continue;

            // The map stays north-up and centered on the Player. Convert world X/Z
            // directly so markers remain visible even if the map camera culling mask
            // does not render an Enemy's mesh layer.
            Vector3 offset = enemy.transform.position - transform.position;
            float normalizedX = 0.5f + offset.x / (mapRadius * 2f);
            float normalizedY = 0.5f + offset.z / (mapRadius * 2f);
            if (normalizedX < 0f || normalizedX > 1f || normalizedY < 0f || normalizedY > 1f)
            {
                continue;
            }

            const float markerSize = 12f;
            float x = mapRect.x + normalizedX * mapRect.width - markerSize * 0.5f;
            float y = mapRect.y + (1f - normalizedY) * mapRect.height - markerSize * 0.5f;

            GUI.color = Color.red;
            GUI.DrawTexture(
                new Rect(x - 2f, y - 2f, markerSize + 4f, markerSize + 4f),
                enemyDotOutline
            );
            GUI.DrawTexture(
                new Rect(x, y, markerSize, markerSize),
                enemyDot
            );
        }
    }

    void DrawPlayerMarker(Rect mapRect)
    {
        if (playerMarker == null)
            return;

        Vector2 center = new Vector2(
            mapRect.x + mapRect.width * 0.5f,
            mapRect.y + mapRect.height * 0.5f
        );

        Matrix4x4 oldMatrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(transform.eulerAngles.y, center);
        GUI.color = Color.white;
        GUI.DrawTexture(
            new Rect(center.x - 9f, center.y - 9f, 18f, 18f),
            playerMarker
        );
        GUI.matrix = oldMatrix;
    }

    void OnDestroy()
    {
        if (mapCamera != null)
            Destroy(mapCamera.gameObject);

        if (mapTexture != null)
        {
            mapTexture.Release();
            Destroy(mapTexture);
        }

        if (playerMarker != null)
            Destroy(playerMarker);

        if (enemyDot != null)
            Destroy(enemyDot);

        if (enemyDotOutline != null)
            Destroy(enemyDotOutline);
    }

    Texture2D CreateCircleMarker(int size, Color color)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Minimap Dot";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        float center = (size - 1) * 0.5f;
        float radius = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                texture.SetPixel(x, y, dx * dx + dy * dy <= radius * radius
                    ? color
                    : Color.clear);
            }
        }

        texture.Apply();
        return texture;
    }
}
