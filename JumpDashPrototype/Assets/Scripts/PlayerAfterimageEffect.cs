using UnityEngine;

/// <summary>Leaves short-lived copies of the current rider sprite during dash and boost.</summary>
[DisallowMultipleComponent]
public sealed class PlayerAfterimageEffect : MonoBehaviour
{
    private const int PoolSize = 12;
    private const float DashInterval = 0.04f;
    private const float DashLifetime = 0.36f;
    private const float DashOpacity = 0.72f;
    private const float DashBurstDuration = 0.24f;
    private const float BoostInterval = 0.05f;
    private const float BoostLifetime = 0.3f;

    private static readonly Color DashTint = new Color(0.14f, 0.90f, 1f, 1f);
    private static readonly Color BoostTint = new Color(1f, 0.6f, 0.18f, 1f);

    private sealed class Ghost
    {
        public GameObject gameObject;
        public Transform transform;
        public SpriteRenderer renderer;
        public Color tintColor;
        public float initialAlpha;
        public float age;
        public float lifetime;
        public bool active;
    }

    private Ghost[] ghosts;
    private int nextGhostIndex;
    private float dashBurstRemaining;
    private float dashSpawnTimer;
    private float boostSpawnTimer;
    private bool boostActive;
    private PlayerRunVisuals runVisuals;
    private SpriteRenderer sourceRenderer;
    private GameManager gameManager;

    private void Awake()
    {
        runVisuals = GetComponent<PlayerRunVisuals>();
        sourceRenderer = runVisuals != null && runVisuals.VisualRenderer != null
            ? runVisuals.VisualRenderer
            : GetComponent<SpriteRenderer>();
        gameManager = FindFirstObjectByType<GameManager>();
        CreatePool();
    }

    public void PlayDashBurst()
    {
        dashBurstRemaining = DashBurstDuration;
        dashSpawnTimer = DashInterval;
        Spawn(DashTint, DashOpacity, DashLifetime, 0.76f);
    }

    public void SetBoostActive(bool active)
    {
        if (boostActive == active)
            return;

        boostActive = active;
        boostSpawnTimer = 0f;
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        UpdateGhosts(deltaTime);

        if (gameManager != null && gameManager.IsGameOver)
        {
            boostActive = false;
            dashBurstRemaining = 0f;
            return;
        }

        if (TitleManager.IsAttractMode || deltaTime <= 0f)
            return;

        if (dashBurstRemaining > 0f)
        {
            dashBurstRemaining = Mathf.Max(0f, dashBurstRemaining - deltaTime);
            dashSpawnTimer -= deltaTime;
            if (dashSpawnTimer <= 0f && dashBurstRemaining > 0f)
            {
                Spawn(DashTint, DashOpacity, DashLifetime, 0.76f);
                dashSpawnTimer = DashInterval;
            }
        }

        if (!boostActive)
            return;

        boostSpawnTimer -= deltaTime;
        if (boostSpawnTimer <= 0f)
        {
            Spawn(BoostTint, 0.51f, BoostLifetime, 0.62f);
            boostSpawnTimer = BoostInterval;
        }
    }

    private void CreatePool()
    {
        ghosts = new Ghost[PoolSize];
        for (int i = 0; i < ghosts.Length; i++)
        {
            GameObject ghostObject = new GameObject("PlayerAfterimage_" + i.ToString("00"));
            ghostObject.hideFlags = HideFlags.HideAndDontSave;
            SpriteRenderer renderer = ghostObject.AddComponent<SpriteRenderer>();
            renderer.enabled = false;
            ghosts[i] = new Ghost
            {
                gameObject = ghostObject,
                transform = ghostObject.transform,
                renderer = renderer
            };
        }
    }

    private void Spawn(Color tint, float opacity, float lifetime, float tintBlend)
    {
        if (sourceRenderer == null || sourceRenderer.sprite == null || ghosts == null || ghosts.Length == 0)
            return;

        Ghost ghost = ghosts[nextGhostIndex];
        nextGhostIndex = (nextGhostIndex + 1) % ghosts.Length;

        Transform sourceTransform = sourceRenderer.transform;
        ghost.active = true;
        ghost.age = 0f;
        ghost.lifetime = lifetime;
        ghost.initialAlpha = Mathf.Clamp01(sourceRenderer.color.a * opacity);
        ghost.tintColor = Color.Lerp(sourceRenderer.color, tint, tintBlend);
        ghost.tintColor.a = 1f;

        Vector3 position = sourceTransform.position;
        position.x += sourceRenderer.flipX ? 0.075f : -0.075f;
        ghost.transform.SetPositionAndRotation(position, sourceTransform.rotation);
        ghost.transform.localScale = sourceTransform.lossyScale;

        ghost.renderer.sprite = sourceRenderer.sprite;
        ghost.renderer.flipX = sourceRenderer.flipX;
        ghost.renderer.flipY = sourceRenderer.flipY;
        ghost.renderer.maskInteraction = sourceRenderer.maskInteraction;
        ghost.renderer.spriteSortPoint = sourceRenderer.spriteSortPoint;
        ghost.renderer.sharedMaterial = sourceRenderer.sharedMaterial;
        ghost.renderer.sortingLayerID = sourceRenderer.sortingLayerID;
        ghost.renderer.sortingOrder = sourceRenderer.sortingOrder - 1;
        ghost.renderer.color = new Color(
            ghost.tintColor.r,
            ghost.tintColor.g,
            ghost.tintColor.b,
            ghost.initialAlpha);
        ghost.renderer.enabled = true;
    }

    private void UpdateGhosts(float deltaTime)
    {
        if (ghosts == null || deltaTime <= 0f)
            return;

        for (int i = 0; i < ghosts.Length; i++)
        {
            Ghost ghost = ghosts[i];
            if (!ghost.active)
                continue;

            ghost.age += deltaTime;
            float progress = Mathf.Clamp01(ghost.age / Mathf.Max(0.01f, ghost.lifetime));
            Color color = ghost.tintColor;
            color.a = ghost.initialAlpha * Mathf.Pow(1f - progress, 1.18f);
            ghost.renderer.color = color;

            if (progress >= 1f)
            {
                ghost.active = false;
                ghost.renderer.enabled = false;
                ghost.renderer.sprite = null;
            }
        }
    }

    private void OnDestroy()
    {
        if (ghosts == null)
            return;

        for (int i = 0; i < ghosts.Length; i++)
        {
            if (ghosts[i] == null || ghosts[i].gameObject == null)
                continue;

            if (Application.isPlaying)
                Destroy(ghosts[i].gameObject);
            else
                DestroyImmediate(ghosts[i].gameObject);
        }
    }
}
