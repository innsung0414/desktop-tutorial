using UnityEngine;

/// <summary>
/// Animates an imported 2D VFX sprite and optionally pops the collected item icon in its center.
/// </summary>
public sealed class SpriteAssetBurst : MonoBehaviour
{
    [SerializeField] private SpriteRenderer effectRenderer;
    [SerializeField] private SpriteRenderer centerRenderer;
    [SerializeField] private float duration = 0.52f;
    [SerializeField] private float startScaleMultiplier = 0.28f;
    [SerializeField] private float endScaleMultiplier = 1.55f;
    [SerializeField] private float rotationDegrees = 12f;
    [SerializeField] private bool useUnscaledTime = true;
    [SerializeField] private bool playOnStart = true;

    private Vector3 baseScale;
    private Quaternion baseRotation;
    private Vector3 centerBaseScale;
    private Color effectBaseColor;
    private Color centerBaseColor;
    private float elapsed;
    private bool isPlaying;

    private void Awake()
    {
        CacheRenderers();
    }

    private void Start()
    {
        if (playOnStart)
            Play();
    }

    private void CacheRenderers()
    {
        if (effectRenderer == null)
            effectRenderer = GetComponent<SpriteRenderer>();

        if (centerRenderer == null)
        {
            Transform center = transform.Find("CenterIcon");
            if (center != null)
                centerRenderer = center.GetComponent<SpriteRenderer>();
        }
    }

    public void Play()
    {
        CacheRenderers();
        if (effectRenderer == null || effectRenderer.sprite == null)
        {
            Destroy(gameObject);
            return;
        }

        duration = Mathf.Max(0.05f, duration);
        elapsed = 0f;
        baseScale = transform.localScale;
        baseRotation = transform.localRotation;
        effectBaseColor = effectRenderer.color;
        effectRenderer.enabled = true;

        if (centerRenderer != null)
        {
            centerBaseScale = centerRenderer.transform.localScale;
            centerBaseColor = centerRenderer.color;
            centerRenderer.enabled = true;
        }

        isPlaying = true;
    }

    private void Update()
    {
        if (!isPlaying)
            return;

        elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);
        float eased = 1f - Mathf.Pow(1f - progress, 3f);
        float fade = 1f - Mathf.SmoothStep(0.18f, 1f, progress);

        transform.localScale = baseScale * Mathf.Lerp(
            startScaleMultiplier,
            endScaleMultiplier,
            eased);
        transform.localRotation = baseRotation * Quaternion.Euler(
            0f,
            0f,
            rotationDegrees * eased);

        Color effectColor = effectBaseColor;
        effectColor.a *= fade;
        effectRenderer.color = effectColor;

        if (centerRenderer != null)
        {
            float iconScale = progress < 0.22f
                ? Mathf.Lerp(0.68f, 1.12f, progress / 0.22f)
                : Mathf.Lerp(1.12f, 0.88f, (progress - 0.22f) / 0.78f);
            centerRenderer.transform.localScale = centerBaseScale * iconScale;
            Color centerColor = centerBaseColor;
            centerColor.a *= fade;
            centerRenderer.color = centerColor;
        }

        if (progress >= 1f)
        {
            isPlaying = false;
            Destroy(gameObject);
        }
    }

    public static SpriteAssetBurst SpawnResource(
        string resourcePath,
        string effectName,
        Vector3 position,
        float worldScale,
        int sortingLayerId,
        int sortingOrder,
        float effectDuration,
        float startScale,
        float endScale,
        float rotation,
        Sprite centerIcon = null,
        Color? effectTint = null)
    {
        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite == null)
        {
            Debug.LogWarning("VFX sprite not found at Resources/" + resourcePath);
            return null;
        }

        return Spawn(
            sprite,
            effectName,
            position,
            worldScale,
            sortingLayerId,
            sortingOrder,
            effectDuration,
            startScale,
            endScale,
            rotation,
            centerIcon,
            effectTint);
    }

    public static SpriteAssetBurst Spawn(
        Sprite sprite,
        string effectName,
        Vector3 position,
        float worldScale,
        int sortingLayerId,
        int sortingOrder,
        float effectDuration,
        float startScale,
        float endScale,
        float rotation,
        Sprite centerIcon = null,
        Color? effectTint = null)
    {
        if (sprite == null)
            return null;

        GameObject effectObject = new GameObject(effectName);
        effectObject.transform.position = position;
        effectObject.transform.localScale = Vector3.one * Mathf.Max(0.01f, worldScale);

        SpriteRenderer mainRenderer = effectObject.AddComponent<SpriteRenderer>();
        mainRenderer.sprite = sprite;
        mainRenderer.sortingLayerID = sortingLayerId;
        mainRenderer.sortingOrder = sortingOrder;
        mainRenderer.color = effectTint.HasValue ? effectTint.Value : Color.white;

        SpriteRenderer iconRenderer = null;
        if (centerIcon != null)
        {
            GameObject iconObject = new GameObject("CenterIcon");
            iconObject.transform.SetParent(effectObject.transform, false);
            iconObject.transform.localPosition = Vector3.zero;
            float iconBounds = Mathf.Max(centerIcon.bounds.size.x, centerIcon.bounds.size.y);
            float targetWorldSize = Mathf.Clamp(worldScale * 0.44f, 0.2f, 0.5f);
            float childScale = targetWorldSize /
                (Mathf.Max(0.01f, iconBounds) * Mathf.Max(0.01f, worldScale));
            iconObject.transform.localScale = Vector3.one * childScale;

            iconRenderer = iconObject.AddComponent<SpriteRenderer>();
            iconRenderer.sprite = centerIcon;
            iconRenderer.sortingLayerID = sortingLayerId;
            iconRenderer.sortingOrder = sortingOrder + 1;
            iconRenderer.color = Color.white;
        }

        SpriteAssetBurst animation = effectObject.AddComponent<SpriteAssetBurst>();
        animation.effectRenderer = mainRenderer;
        animation.centerRenderer = iconRenderer;
        animation.duration = effectDuration;
        animation.startScaleMultiplier = startScale;
        animation.endScaleMultiplier = endScale;
        animation.rotationDegrees = rotation;
        animation.useUnscaledTime = true;
        animation.playOnStart = false;
        animation.Play();
        return animation;
    }
}
