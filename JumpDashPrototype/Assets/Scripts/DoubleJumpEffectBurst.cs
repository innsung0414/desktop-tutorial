using UnityEngine;

/// <summary>
/// Small, readable double-jump burst built from the CC0 Kenney Particle Pack.
/// </summary>
public sealed class DoubleJumpEffectBurst : MonoBehaviour
{
    private const string RingResourcePath = "JumpDashVFX/Kenney/circle_02";
    private const string SparkleResourcePath = "JumpDashVFX/Kenney/star_03";
    private const float Duration = 0.48f;
    private static Sprite ringSprite;
    private static Sprite sparkleSprite;

    private SpriteRenderer ringRenderer;
    private Transform ringTransform;
    private SpriteRenderer[] sparkleRenderers;
    private Transform[] sparkleTransforms;
    private Vector3[] sparkleStarts;
    private Vector2[] sparkleVelocities;
    private Color[] sparkleColors;
    private float elapsed;

    public static bool Play(Vector3 playerPosition, SpriteRenderer playerRenderer)
    {
        Sprite ring = LoadSprite(RingResourcePath, ref ringSprite);
        Sprite sparkle = LoadSprite(SparkleResourcePath, ref sparkleSprite);
        if (ring == null || sparkle == null)
        {
            Debug.LogWarning("Kenney double-jump VFX assets could not be loaded from Resources/JumpDashVFX/Kenney.");
            return false;
        }

        GameObject root = new GameObject("DoubleJumpVFX");
        root.transform.position = playerPosition + Vector3.down * 0.24f;
        DoubleJumpEffectBurst burst = root.AddComponent<DoubleJumpEffectBurst>();
        burst.Initialize(ring, sparkle, playerRenderer);
        return true;
    }

    private static Sprite LoadSprite(string path, ref Sprite cached)
    {
        if (cached != null)
            return cached;

        cached = Resources.Load<Sprite>(path);
        if (cached != null)
            return cached;

        Texture2D texture = Resources.Load<Texture2D>(path);
        if (texture == null)
            return null;

        cached = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f);
        cached.name = "Runtime_" + path.Substring(path.LastIndexOf('/') + 1);
        cached.hideFlags = HideFlags.DontSave;
        return cached;
    }

    private void Initialize(Sprite ring, Sprite sparkle, SpriteRenderer playerRenderer)
    {
        int sortingLayerId = playerRenderer != null ? playerRenderer.sortingLayerID : 0;
        int sortingOrder = playerRenderer != null ? playerRenderer.sortingOrder : 0;
        GameObject ringObject = new GameObject("IceRing");
        ringObject.transform.SetParent(transform, false);
        ringTransform = ringObject.transform;
        ringRenderer = ringObject.AddComponent<SpriteRenderer>();
        ringRenderer.sprite = ring;
        ringRenderer.sortingLayerID = sortingLayerId;
        ringRenderer.sortingOrder = sortingOrder + 1;
        ringRenderer.color = new Color(0.48f, 0.91f, 1f, 0.76f);
        ringTransform.localScale = Vector3.one * 0.018f;

        Vector2[] directions =
        {
            new Vector2(-1.15f, 1.05f),
            new Vector2(-0.62f, 1.55f),
            new Vector2(0f, 1.72f),
            new Vector2(0.62f, 1.55f),
            new Vector2(1.15f, 1.05f)
        };

        sparkleRenderers = new SpriteRenderer[directions.Length];
        sparkleTransforms = new Transform[directions.Length];
        sparkleStarts = new Vector3[directions.Length];
        sparkleVelocities = new Vector2[directions.Length];
        sparkleColors = new Color[directions.Length];

        for (int i = 0; i < directions.Length; i++)
        {
            GameObject sparkleObject = new GameObject("IceSparkle_" + i);
            sparkleObject.transform.SetParent(transform, false);
            sparkleStarts[i] = new Vector3((i - 2) * 0.07f, -0.06f, 0f);
            sparkleObject.transform.localPosition = sparkleStarts[i];
            sparkleObject.transform.localScale = Vector3.one * 0.004f;

            SpriteRenderer renderer = sparkleObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sparkle;
            renderer.sortingLayerID = sortingLayerId;
            renderer.sortingOrder = sortingOrder + 2;
            Color tint = i == 2
                ? new Color(0.76f, 0.98f, 1f, 0.96f)
                : new Color(0.33f, 0.84f, 1f, 0.88f);
            renderer.color = tint;

            sparkleRenderers[i] = renderer;
            sparkleTransforms[i] = sparkleObject.transform;
            sparkleVelocities[i] = directions[i];
            sparkleColors[i] = tint;
        }
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(elapsed / Duration);
        float eased = 1f - Mathf.Pow(1f - progress, 3f);
        float fade = 1f - Mathf.SmoothStep(0.08f, 1f, progress);

        ringTransform.localScale = Vector3.one * Mathf.Lerp(0.018f, 0.16f, eased);
        Color ringColor = ringRenderer.color;
        ringColor.a = 0.76f * fade;
        ringRenderer.color = ringColor;

        for (int i = 0; i < sparkleTransforms.Length; i++)
        {
            float pop = Mathf.Clamp01(progress / 0.2f);
            float shrink = progress < 0.68f
                ? 1f
                : Mathf.Lerp(1f, 0.3f, (progress - 0.68f) / 0.32f);
            sparkleTransforms[i].localPosition = sparkleStarts[i]
                + (Vector3)(sparkleVelocities[i] * elapsed)
                + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * 0.1f);
            float sparkleScale = Mathf.Lerp(0.004f, 0.026f, 1f - Mathf.Pow(1f - pop, 3f)) * shrink;
            sparkleTransforms[i].localScale = Vector3.one * sparkleScale;

            Color color = sparkleColors[i];
            color.a *= fade;
            sparkleRenderers[i].color = color;
            sparkleTransforms[i].Rotate(0f, 0f, (i % 2 == 0 ? 1f : -1f) * 100f * Time.unscaledDeltaTime);
        }

        if (progress >= 1f)
            Destroy(gameObject);
    }
}
