using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Builds four independently scrolling layers for the daylight alpine course.</summary>
public static class JumpDashParallaxSetup
{
    private const string RootName = "JumpDashParallaxLayers";

    private struct LayerSpec
    {
        public string resourceName;
        public string objectName;
        public float parallax;
        public float y;
        public float z;
        public float scale;
        public int sortingOrder;
        public Color tint;

        public LayerSpec(string resourceName, string objectName, float parallax, float y,
            float z, float scale, int sortingOrder, Color tint)
        {
            this.resourceName = resourceName;
            this.objectName = objectName;
            this.parallax = parallax;
            this.y = y;
            this.z = z;
            this.scale = scale;
            this.sortingOrder = sortingOrder;
            this.tint = tint;
        }
    }

    private static readonly LayerSpec[] Layers =
    {
        new LayerSpec("background_sky_daylight", "Parallax_Sky", 0.04f, 4.2f, 5f, 6f, -50, Color.white),
        new LayerSpec("background_mountains_far_daylight", "Parallax_Mountains_Far", 0.13f, 3.15f, 4.5f, 6f, -40,
            new Color(0.92f, 0.95f, 0.98f, 1f)),
        new LayerSpec("background_mountains_mid_daylight", "Parallax_Mountains_Mid", 0.29f, 2.5f, 4f, 6f, -30,
            new Color(0.97f, 0.99f, 1f, 1f)),
        new LayerSpec("background_forest_daylight", "Parallax_Forest_Front", 0.52f, 1.1f, 3.5f, 4.2f, -20,
            new Color(1f, 1f, 1f, 0.88f))
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSubscriptions()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneListener()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        BuildForScene(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BuildForScene(scene);
    }

    private static void BuildForScene(Scene scene)
    {
        if (!scene.IsValid() || scene.name != "MainScene" || GameObject.Find(RootName) != null)
            return;
        Camera targetCamera = Camera.main;
        if (targetCamera == null)
        {
            Debug.LogWarning("JumpDash parallax setup could not find the Main Camera.");
            return;
        }

        Sprite[] sprites = new Sprite[Layers.Length];
        for (int i = 0; i < Layers.Length; i++)
        {
            sprites[i] = Resources.Load<Sprite>("JumpDashUI/" + Layers[i].resourceName);
            if (sprites[i] == null)
            {
                Debug.LogError("Missing parallax sprite: Resources/JumpDashUI/" + Layers[i].resourceName);
                return;
            }
        }

        DisableLegacyBackgrounds(scene);
        GameObject root = new GameObject(RootName);
        CreateSkyFill(root.transform, targetCamera);
        for (int i = 0; i < Layers.Length; i++)
            CreateLayer(root.transform, targetCamera, Layers[i], sprites[i]);
    }

    private static void CreateSkyFill(Transform parent, Camera targetCamera)
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "DaylightWideScreenSkyGradient";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.DontSave;
        for (int y = 0; y < size; y++)
        {
            float t = y / (float)(size - 1);
            Color color = Color.Lerp(new Color(0.70f, 0.86f, 0.96f, 1f),
                new Color(0.19f, 0.58f, 0.91f, 1f), Mathf.SmoothStep(0f, 1f, t));
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, color);
        }
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        sprite.name = "DaylightWideScreenSkyGradient";
        sprite.hideFlags = HideFlags.DontSave;
        GameObject fill = new GameObject("Parallax_WideScreenSkyFill");
        fill.transform.SetParent(parent, false);
        SpriteRenderer renderer = CreateRenderer(fill, sprite, -60, Color.white);
        fill.AddComponent<ParallaxSkyFill>().Initialize(targetCamera, renderer);
    }

    private static void DisableLegacyBackgrounds(Scene scene)
    {
        GameObject[] objects = Object.FindObjectsByType<GameObject>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (GameObject candidate in objects)
            if (candidate.scene == scene && candidate.name.StartsWith("Background_"))
                candidate.SetActive(false);
    }

    private static void CreateLayer(Transform parent, Camera targetCamera, LayerSpec spec, Sprite sprite)
    {
        GameObject layer = new GameObject(spec.objectName);
        layer.transform.SetParent(parent, false);
        float tileWidth = sprite.bounds.size.x * spec.scale;
        Transform[] tiles = new Transform[3];
        for (int i = 0; i < tiles.Length; i++)
        {
            GameObject tile = new GameObject(spec.objectName + "_Tile_" + i);
            tile.transform.SetParent(layer.transform, false);
            tile.transform.localScale = Vector3.one * spec.scale;
            // Single artwork pass: no enlarged tree silhouettes projected over distant mountains.
            CreateRenderer(tile, sprite, spec.sortingOrder, spec.tint);
            tiles[i] = tile.transform;
        }
        layer.AddComponent<ParallaxStripLooper>().Initialize(
            targetCamera, tiles, tileWidth, spec.parallax, spec.y, spec.z, true);
    }

    private static SpriteRenderer CreateRenderer(GameObject target, Sprite sprite, int order, Color tint)
    {
        SpriteRenderer renderer = target.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        renderer.color = tint;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        return renderer;
    }
}
