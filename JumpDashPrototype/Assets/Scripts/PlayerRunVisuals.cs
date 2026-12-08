using UnityEngine;

/// <summary>Aligns and animates the rider art independently from its physics body.</summary>
[DisallowMultipleComponent]
public sealed class PlayerRunVisuals : MonoBehaviour
{
    [Header("Board and ground alignment")]
    [Min(0f)] public float boardClearance = 0.004f;
    [Min(0f)] public float transparentBottomPixels = 96f;
    [Header("Sprite animation")]
    [Min(0.1f)] public float glideFrameDuration = 0.7f;
    [Min(0f)] public float takeoffFrameDuration = 0.12f;
    [Min(0f)] public float landingFrameDuration = 0.14f;
    [Header("Snow spray")]
    [Range(0f, 40f)] public float snowEmissionRate = 14f;

    private SpriteRenderer sourceRenderer;
    private SpriteRenderer visualRenderer;
    private SpriteRenderer outlineRenderer;
    private ParticleSystem landingSnowBurst;
    private Transform visualTransform;
    private ParticleSystem snowSpray;
    private Material snowMaterial;
    private Texture2D snowTexture;
    private PlayerController playerController;
    private GameManager gameManager;
    private Sprite[] animationFrames;
    private Vector3 baseVisualLocalPosition;
    private Vector3 baseVisualLocalScale;
    private bool warnedMissingGround;
    private bool hasGroundedState;
    private bool previousGrounded;
    private float previousVerticalSpeed;
    private float takeoffFrameRemaining;
    private float landingFrameRemaining;
    private float glideAnimationTimer;
    private int activeFrameIndex = -1;

    public SpriteRenderer VisualRenderer => visualRenderer;

    private void Awake()
    {
        sourceRenderer = GetComponent<SpriteRenderer>();
        playerController = GetComponent<PlayerController>();
        gameManager = FindFirstObjectByType<GameManager>();
        if (sourceRenderer == null || sourceRenderer.sprite == null)
        {
            Debug.LogError("PlayerRunVisuals requires a SpriteRenderer with a sprite.", this);
            enabled = false;
            return;
        }

        CreateAnimatedSprite();
        AlignBoardToGround();
        CreateSnowSpray();
        CreateLandingSnowBurst();
    }

    private void Update()
    {
        if (visualTransform == null || sourceRenderer == null)
            return;

        bool grounded = playerController != null && playerController.IsGroundedForVisuals;
        bool gameOver = gameManager != null && gameManager.IsGameOver;
        float verticalSpeed = playerController != null ? playerController.VerticalSpeed : 0f;
        if (hasGroundedState)
        {
            if (previousGrounded && !grounded)
                takeoffFrameRemaining = takeoffFrameDuration;
            else if (!previousGrounded && grounded)
            {
                landingFrameRemaining = landingFrameDuration;
                PlayLandingSnowBurst();
            }
            else if (!grounded && verticalSpeed - previousVerticalSpeed > 6f)
                takeoffFrameRemaining = takeoffFrameDuration;
        }
        previousGrounded = grounded;
        hasGroundedState = true;
        previousVerticalSpeed = verticalSpeed;

        if (gameOver)
        {
            takeoffFrameRemaining = 0f;
            landingFrameRemaining = 0f;
        }

        UpdateSnowSpray(grounded && !gameOver && Time.timeScale > 0f);
        UpdateSpriteAnimation(grounded, !gameOver);
    }

    private void CreateAnimatedSprite()
    {
        GameObject visualObject = new GameObject("PlayerAnimatedVisual");
        visualTransform = visualObject.transform;
        visualTransform.SetParent(transform, false);
        visualTransform.localPosition = Vector3.zero;
        visualTransform.localRotation = Quaternion.identity;
        visualTransform.localScale = Vector3.one;

        visualRenderer = visualObject.AddComponent<SpriteRenderer>();
        visualRenderer.sprite = sourceRenderer.sprite;
        visualRenderer.color = sourceRenderer.color;
        visualRenderer.flipX = sourceRenderer.flipX;
        visualRenderer.flipY = sourceRenderer.flipY;
        visualRenderer.sortingLayerID = sourceRenderer.sortingLayerID;
        visualRenderer.sortingOrder = sourceRenderer.sortingOrder;
        visualRenderer.maskInteraction = sourceRenderer.maskInteraction;
        visualRenderer.drawMode = sourceRenderer.drawMode;
        visualRenderer.size = sourceRenderer.size;
        visualRenderer.spriteSortPoint = sourceRenderer.spriteSortPoint;
        visualRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
        visualRenderer.enabled = sourceRenderer.enabled;

        GameObject outlineObject = new GameObject("PlayerBlackOutline");
        outlineObject.transform.SetParent(visualTransform, false);
        outlineObject.transform.localScale = Vector3.one * 1.075f;
        outlineRenderer = outlineObject.AddComponent<SpriteRenderer>();
        outlineRenderer.sprite = visualRenderer.sprite;
        outlineRenderer.enabled = visualRenderer.enabled;
        outlineRenderer.color = new Color(0.015f, 0.022f, 0.035f, 1f);
        outlineRenderer.sharedMaterial = visualRenderer.sharedMaterial;
        outlineRenderer.sortingLayerID = visualRenderer.sortingLayerID;
        outlineRenderer.sortingOrder = visualRenderer.sortingOrder - 1;
        outlineRenderer.maskInteraction = visualRenderer.maskInteraction;
        outlineRenderer.flipX = visualRenderer.flipX;
        outlineRenderer.flipY = visualRenderer.flipY;
        outlineRenderer.drawMode = visualRenderer.drawMode;
        outlineRenderer.size = visualRenderer.size;
        outlineRenderer.spriteSortPoint = visualRenderer.spriteSortPoint;

        sourceRenderer.enabled = false;
        baseVisualLocalPosition = visualTransform.localPosition;
        baseVisualLocalScale = visualTransform.localScale;

        animationFrames = LoadAnimationFrames(sourceRenderer.sprite);
        if (animationFrames != null && animationFrames.Length > 0)
            SetAnimationFrame(0);
    }

    private static Sprite[] LoadAnimationFrames(Sprite referenceSprite)
    {
        Texture2D sheet = Resources.Load<Texture2D>("JumpDashUI/player_animation_sheet");
        if (sheet == null || referenceSprite == null || sheet.width % 3 != 0 || sheet.height % 2 != 0)
            return null;

        int frameWidth = sheet.width / 3;
        int frameHeight = sheet.height / 2;
        float pixelsPerUnit = referenceSprite.pixelsPerUnit *
            (frameWidth / Mathf.Max(1f, referenceSprite.rect.width)) * 0.88f;
        Sprite[] frames = new Sprite[6];

        float[] bottomPivots =
        {
            0.1318f, 0.1338f, 0.1279f,
            0.1201f, 0.2021f, 0.0986f
        };

        for (int index = 0; index < frames.Length; index++)
        {
            int column = index % 3;
            int rowFromTop = index / 3;
            int y = sheet.height - ((rowFromTop + 1) * frameHeight);

            frames[index] = Sprite.Create(
                sheet,
                new Rect(column * frameWidth, y, frameWidth, frameHeight),
                new Vector2(0.5f, bottomPivots[index]),
                pixelsPerUnit);
            frames[index].name = "PlayerAnimationFrame_" + index;
        }

        return frames;
    }

    private void AlignBoardToGround()
    {
        float surfaceY = ResolveGroundSurfaceY();
        float parentScaleY = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
        // Each animation sprite uses a pivot measured at its lowest visible pixel.
        // The visual transform origin is therefore the snowboard's visible bottom.
        float currentVisibleBottomY;
        if (animationFrames != null && animationFrames.Length > 0)
        {
            currentVisibleBottomY = visualTransform.position.y;
        }
        else
        {
            float alphaMarginWorld = transparentBottomPixels /
                Mathf.Max(1f, sourceRenderer.sprite.pixelsPerUnit) * parentScaleY;
            currentVisibleBottomY = sourceRenderer.bounds.min.y + alphaMarginWorld;
        }
        float worldLift = surfaceY + boardClearance - currentVisibleBottomY;
        baseVisualLocalPosition += Vector3.up * (worldLift / parentScaleY);
        visualTransform.localPosition = baseVisualLocalPosition;
    }

    private float ResolveGroundSurfaceY()
    {
        GameObject groundObject = GameObject.Find("GroundCollisionSurface");
        CompositeCollider2D surface = groundObject != null
            ? groundObject.GetComponent<CompositeCollider2D>()
            : null;
        if (surface != null)
        {
            Physics2D.SyncTransforms();
            return surface.bounds.max.y;
        }

        if (!warnedMissingGround)
        {
            Debug.LogWarning("PlayerRunVisuals could not find GroundCollisionSurface; using scene ground height -2.5.", this);
            warnedMissingGround = true;
        }
        return -2.5f;
    }

    private void CreateSnowSpray()
    {
        GameObject snowObject = new GameObject("PlayerSnowSpray");
        snowObject.transform.SetParent(transform, false);
        snowObject.SetActive(false);
        Vector3 parentScale = transform.lossyScale;
        snowObject.transform.localScale = new Vector3(
            1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
            1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), 1f);
        float parentScaleY = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
        float rearLocalX = Mathf.Lerp(sourceRenderer.sprite.bounds.min.x, sourceRenderer.sprite.bounds.max.x, 0.17f);
        snowObject.transform.localPosition = new Vector3(
            rearLocalX,
            baseVisualLocalPosition.y + 0.02f / parentScaleY,
            0f);

        snowSpray = snowObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = snowSpray.main;
        main.loop = true;
        main.playOnAwake = false;
        main.duration = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.5f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.105f);
        main.startColor = new Color(0.88f, 0.96f, 1f, 0.76f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.maxParticles = 96;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

        ParticleSystem.EmissionModule emission = snowSpray.emission;
        emission.enabled = false;
        emission.rateOverTime = snowEmissionRate;
        ParticleSystem.ShapeModule shape = snowSpray.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(0.12f, 0.025f, 0.01f);

        ParticleSystem.VelocityOverLifetimeModule velocity = snowSpray.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-3.1f, -1.45f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.08f, 0.88f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0.02f);

        ParticleSystem.NoiseModule noise = snowSpray.noise;
        noise.enabled = true;
        noise.strength = 0.24f;
        noise.frequency = 0.55f;
        noise.scrollSpeed = 0.2f;

        ParticleSystem.ColorOverLifetimeModule color = snowSpray.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.91f, 0.97f, 1f), 0f),
                new GradientColorKey(new Color(0.62f, 0.84f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.68f, 0f),
                new GradientAlphaKey(0.38f, 0.35f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.SizeOverLifetimeModule size = snowSpray.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.8f),
            new Keyframe(0.35f, 1f),
            new Keyframe(1f, 0.12f)));

        ParticleSystemRenderer particleRenderer = snowSpray.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        particleRenderer.sortingLayerID = visualRenderer.sortingLayerID;
        particleRenderer.sortingOrder = visualRenderer.sortingOrder - 2;
        snowTexture = CreateSnowPuffTexture();
        Shader spriteShader = Shader.Find("Sprites/Default");
        if (spriteShader != null)
        {
            snowMaterial = new Material(spriteShader);
            snowMaterial.name = "PlayerSnowSprayRuntimeMaterial";
            snowMaterial.mainTexture = snowTexture;
            snowMaterial.hideFlags = HideFlags.DontSave;
            particleRenderer.sharedMaterial = snowMaterial;
        }
        snowObject.SetActive(true);
    }

    private void CreateLandingSnowBurst()
    {
        GameObject burstObject = new GameObject("PlayerLandingSnowBurst");
        burstObject.SetActive(false);
        burstObject.transform.SetParent(transform, false);
        float scaleX = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
        float scaleY = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
        burstObject.transform.localScale = new Vector3(1f / scaleX, 1f / scaleY, 1f);
        landingSnowBurst = burstObject.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = landingSnowBurst.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.08f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.18f);
        main.startColor = new Color(0.9f, 0.97f, 1f, 0.88f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.maxParticles = 24;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

        ParticleSystem.EmissionModule emission = landingSnowBurst.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)9, (short)14) });

        ParticleSystem.ShapeModule shape = landingSnowBurst.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.13f;
        shape.radiusThickness = 0.9f;

        ParticleSystem.ColorOverLifetimeModule color = landingSnowBurst.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.96f, 0.99f, 1f), 0f),
                new GradientColorKey(new Color(0.65f, 0.85f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.86f, 0f),
                new GradientAlphaKey(0.45f, 0.45f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.SizeOverLifetimeModule size = landingSnowBurst.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.72f),
            new Keyframe(0.35f, 1f),
            new Keyframe(1f, 0.08f)));

        ParticleSystemRenderer renderer = landingSnowBurst.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingLayerID = visualRenderer.sortingLayerID;
        renderer.sortingOrder = visualRenderer.sortingOrder + 2;
        if (snowMaterial != null)
            renderer.sharedMaterial = snowMaterial;
        burstObject.SetActive(true);
    }

    private void PlayLandingSnowBurst()
    {
        if (landingSnowBurst == null || playerController == null || Time.timeScale <= 0f)
            return;

        float surfaceY = ResolveGroundSurfaceY();
        landingSnowBurst.transform.position = new Vector3(transform.position.x, surfaceY + 0.035f, transform.position.z);
        landingSnowBurst.Clear(true);
        landingSnowBurst.Play(true);
    }

    private static Texture2D CreateSnowPuffTexture()
    {
        const int size = 48;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "PlayerSnowPuffTexture";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.anisoLevel = 0;
        texture.hideFlags = HideFlags.DontSave;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / (size * 0.5f) - 1f;
                float ny = (y + 0.5f) / (size * 0.5f) - 1f;
                float radius = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = 1f - Mathf.SmoothStep(0.24f, 1f, radius);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }
    private void UpdateSnowSpray(bool running)
    {
        if (snowSpray == null)
            return;
        ParticleSystem.EmissionModule emission = snowSpray.emission;
        emission.enabled = running;
        if (running && !snowSpray.isPlaying)
            snowSpray.Play(true);
        else if (!running && snowSpray.isPlaying)
            snowSpray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void UpdateSpriteAnimation(bool grounded, bool canAnimate)
    {
        float deltaTime = Time.deltaTime;
        int frameIndex = 0;
        if (canAnimate)
        {
            if (grounded)
            {
                if (landingFrameRemaining > 0f)
                {
                    frameIndex = 5;
                    landingFrameRemaining = Mathf.Max(0f, landingFrameRemaining - deltaTime);
                }
                else
                {
                    glideAnimationTimer += deltaTime;
                    float cycleLength = glideFrameDuration * 2f;
                    if (cycleLength > 0f)
                        glideAnimationTimer %= cycleLength;
                    frameIndex = glideAnimationTimer < glideFrameDuration ? 0 : 1;
                }
            }
            else if (playerController != null)
            {
                float verticalSpeed = playerController.VerticalSpeed;
                if (takeoffFrameRemaining > 0f)
                {
                    frameIndex = 2;
                    takeoffFrameRemaining = Mathf.Max(0f, takeoffFrameRemaining - deltaTime);
                }
                else if (verticalSpeed > 2f)
                    frameIndex = 3;
                else if (verticalSpeed > -2f)
                    frameIndex = 4;
                else
                    frameIndex = 5;
            }
        }

        visualTransform.localPosition = baseVisualLocalPosition;
        visualTransform.localScale = baseVisualLocalScale;
        visualTransform.localRotation = Quaternion.identity;
        SetAnimationFrame(frameIndex);
    }

    private void SetAnimationFrame(int frameIndex)
    {
        if (visualRenderer == null || animationFrames == null ||
            frameIndex < 0 || frameIndex >= animationFrames.Length ||
            activeFrameIndex == frameIndex)
            return;

        visualRenderer.sprite = animationFrames[frameIndex];
        if (outlineRenderer != null)
            outlineRenderer.sprite = animationFrames[frameIndex];
        activeFrameIndex = frameIndex;
    }

    private void OnDestroy()
    {
        if (snowSpray != null)
            Destroy(snowSpray.gameObject);
        if (landingSnowBurst != null)
            Destroy(landingSnowBurst.gameObject);
        if (snowMaterial != null)
            Destroy(snowMaterial);
        if (snowTexture != null)
            Destroy(snowTexture);
        if (animationFrames != null)
        {
            for (int i = 0; i < animationFrames.Length; i++)
            {
                if (animationFrames[i] == null)
                    continue;
                if (Application.isPlaying)
                    Destroy(animationFrames[i]);
                else
                    DestroyImmediate(animationFrames[i]);
            }
        }
        if (visualRenderer != null && sourceRenderer != null)
            sourceRenderer.enabled = true;
    }
}
