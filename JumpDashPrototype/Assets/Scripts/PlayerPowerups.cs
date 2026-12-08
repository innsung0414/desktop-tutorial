using UnityEngine;

/// <summary>Owns temporary run powerups and their one-hit collision protection.</summary>
public sealed class PlayerPowerups : MonoBehaviour
{
    [Header("Powerup tuning")]
    public float boostDuration = 2.2f;
    [Min(1f)] public float boostSpeedMultiplier = 1.6f;

    private const float BoostWarningTime = 0.7f;
    private const float BoostNoticeTime = 1.4f;
    private static readonly Color BoostAmber = new Color(1f, 0.66f, 0.27f);
    private GameManager gameManager;
    private CameraShake cameraShake;
    private SpriteRenderer playerRenderer;
    private PlayerAfterimageEffect afterimageEffect;
    private Color originalPlayerColor = Color.white;
    private bool shieldCharged;
    private float boostRemaining;
    private float boostNoticeRemaining;
    private float toastRemaining;
    private string toastMessage;


    public bool IsBoostActive => boostRemaining > 0f;
    public float SpeedMultiplier => IsBoostActive ? Mathf.Max(1f, boostSpeedMultiplier) : 1f;

    private void OnEnable()
    {
        // Remove a circle left by a live script reload or an older saved player.
        Transform legacyAura = transform.Find("ShieldAura");
        if (legacyAura == null)
            return;
        legacyAura.gameObject.SetActive(false);
        Destroy(legacyAura.gameObject);
    }

    private void Start()
    {
        PlayerRunVisuals visuals = GetComponent<PlayerRunVisuals>();
        playerRenderer = visuals != null && visuals.VisualRenderer != null
            ? visuals.VisualRenderer
            : GetComponent<SpriteRenderer>();
        if (playerRenderer != null)
            originalPlayerColor = playerRenderer.color;

        gameManager = FindFirstObjectByType<GameManager>();
        cameraShake = FindFirstObjectByType<CameraShake>();
        afterimageEffect = GetComponent<PlayerAfterimageEffect>();
        if (afterimageEffect == null)
            afterimageEffect = gameObject.AddComponent<PlayerAfterimageEffect>();
        RefreshHud();
    }

    private void Update()
    {
        if (TitleManager.IsAttractMode)
            return;

        if (gameManager != null && gameManager.IsGameOver)
        {
            if (afterimageEffect != null)
                afterimageEffect.SetBoostActive(false);
            return;
        }

        float deltaTime = Time.deltaTime;
        bool wasBoosting = IsBoostActive;
        boostRemaining = Mathf.Max(0f, boostRemaining - deltaTime);
        boostNoticeRemaining = Mathf.Max(0f, boostNoticeRemaining - deltaTime);
        if (wasBoosting && !IsBoostActive)
        {
            boostNoticeRemaining = BoostNoticeTime;
            gameManager?.ShowBoostEnded();
            GameSfx.Play("sfx_boost_end", 0.56f);
        }
        toastRemaining = Mathf.Max(0f, toastRemaining - deltaTime);
        if (afterimageEffect != null)
            afterimageEffect.SetBoostActive(IsBoostActive);


        RefreshPlayerTint(deltaTime);
        RefreshHud();
    }

    public void Collect(RunPowerupType type)
    {
        switch (type)
        {
            case RunPowerupType.Shield:
                shieldCharged = true;
                toastMessage = "SHIELD READY";
                toastRemaining = 1f;
                break;

            case RunPowerupType.Boost:
                boostRemaining = Mathf.Max(boostRemaining, boostDuration);
                boostNoticeRemaining = 0f;
                toastMessage = string.Empty;
                toastRemaining = 0f;
                break;
        }

        RefreshHud();
    }

    public bool TryAbsorbObstacle(GameObject obstacle)
    {
        bool usingBoost = boostRemaining > 0f;
        if (obstacle == null || (!usingBoost && !shieldCharged))
            return false;

        if (!usingBoost)
        {
            shieldCharged = false;
            toastMessage = "SHIELD BROKEN";
            toastRemaining = 0.9f;
            if (cameraShake != null)
                cameraShake.Shake(0.12f, 0.018f);
        }

        GameSfx.Play("sfx_boost", 0.58f);
        SpriteRenderer renderer = playerRenderer;
        SpriteAssetBurst.SpawnResource(
            "JumpDashUI/fx_obstacle_impact",
            "PowerupObstacleClearVfx",
            transform.position,
            0.48f,
            renderer != null ? renderer.sortingLayerID : 0,
            renderer != null ? renderer.sortingOrder + 12 : 25,
            0.3f,
            0.2f,
            0.85f,
            -8f,
            PowerupIconFactory.Get(usingBoost ? RunPowerupType.Boost : RunPowerupType.Shield),
            usingBoost ? new Color(1f, 0.51f, 0.16f, 1f) : new Color(0.25f, 0.67f, 1f, 1f));
        Destroy(obstacle);
        RefreshHud();
        return true;
    }

    private void RefreshHud()
    {
        if (gameManager == null)
            return;

        string message = string.Empty;
        Color color = SnowUIFactory.Cyan;
        if (boostRemaining > 0f)
        {
            message = boostRemaining <= BoostWarningTime
                ? "BOOST ENDING SOON"
                : "BOOST " + boostRemaining.ToString("0.0") + "s";
            color = BoostAmber;
        }
        else if (boostNoticeRemaining > 0f)
        {
            message = "BOOST ENDED";
            color = new Color(1f, 0.83f, 0.45f);
        }
        else if (shieldCharged)
        {
            message = "SHIELD READY";
            color = new Color(0.28f, 0.88f, 1f, 1f);
        }
        else if (toastRemaining > 0f)
        {
            message = toastMessage;
            color = SnowUIFactory.MutedIce;
        }

        gameManager.SetPowerupStatus(message, color);
    }

    private void RefreshPlayerTint(float deltaTime)
    {
        if (playerRenderer == null)
            return;

        Color target = shieldCharged
            ? new Color(0.67f, 0.96f, 1f, originalPlayerColor.a)
            : originalPlayerColor;
        if (IsBoostActive)
        {
            float strength = boostRemaining > BoostWarningTime ? 0.8f
                : 0.52f + 0.28f * Mathf.Cos((BoostWarningTime - boostRemaining) * 14f);
            target = Color.Lerp(originalPlayerColor, BoostAmber, strength);
            target.a = originalPlayerColor.a;
        }
        playerRenderer.color = Color.Lerp(playerRenderer.color, target, Mathf.Clamp01(deltaTime * 12f));
    }

    private void OnDestroy()
    {
        if (playerRenderer != null)
            playerRenderer.color = originalPlayerColor;

    }
}
