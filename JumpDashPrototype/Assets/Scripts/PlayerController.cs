using UnityEngine;
using TMPro;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float speedIncreaseRate = 0.055f;
    [Min(5f)] public float maxMoveSpeed = 24f;

    [Header("Jump")]
    public float jumpForce = 12f;

    [Header("Dash")]
    public float dashForce = 25f;
    public float dashSpeedBonus = 9.4f;
    public float dashDuration = .42f;
    public float dashCooldown = 1.2f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Double Jump UI")]
    public TextMeshProUGUI doubleJumpText;
    public GameObject doubleJumpEffectPrefab;

    private const float DashJumpGrace = .12f;
    private Rigidbody2D rb;
    private GameManager gameManager;
    private CameraShake cameraShake;
    private PlayerPowerups powerups;
    private PlayerAfterimageEffect afterimageEffect;
    private PlayerRunVisuals runVisuals;
    private bool isGrounded;
    private bool isDashing;
    private float dashTimer;
    private float currentDashDuration;


    public float dashCooldownTimer;
    public int doubleJumpItemCount = 0;

    public float CurrentRunSpeed => moveSpeed * (powerups != null ? powerups.SpeedMultiplier : 1f);
    public float StartingMoveSpeed { get; private set; } = 5f;
    public bool CanGroundJump => isGrounded && (!isDashing || currentDashDuration - dashTimer <= DashJumpGrace);
    public bool CanAirJump => !isGrounded && doubleJumpItemCount > 0;
    public float JumpRecoveryProgress
    {
        get
        {
            // A grounded rider can jump again as soon as the dash ends.
            if (isGrounded)
                return isDashing ? 1f - Mathf.Clamp01(dashTimer / currentDashDuration) : 1f;

            // The bar follows ascent and descent without acting as an input timer.
            return .96f * Mathf.InverseLerp(jumpForce, -jumpForce, VerticalSpeed);
        }
    }

    public bool IsDashing => isDashing;
    public float DashEndedRemaining { get; private set; }
    public bool IsGroundedForVisuals => isGrounded;
    public float VerticalSpeed => rb != null ? rb.linearVelocity.y : 0f;

    private void Start()
    {
        StartingMoveSpeed = Mathf.Max(.1f, moveSpeed);
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            Debug.LogError("PlayerController requires a Rigidbody2D.", this);
            enabled = false;
            return;
        }
        runVisuals = GetComponent<PlayerRunVisuals>();
        powerups = GetComponent<PlayerPowerups>();
        if (powerups == null)
            powerups = gameObject.AddComponent<PlayerPowerups>();
        gameManager = FindFirstObjectByType<GameManager>();
        cameraShake = FindFirstObjectByType<CameraShake>();
        afterimageEffect = GetComponent<PlayerAfterimageEffect>();
        if (afterimageEffect == null)
            afterimageEffect = gameObject.AddComponent<PlayerAfterimageEffect>();
        UpdateDoubleJumpUI();
    }

    private void Update()
    {
        if (rb == null || Time.timeScale == 0f || (gameManager != null && gameManager.IsGameOver))
            return;

        isGrounded = CheckGrounded();

        if (TitleManager.IsAttractMode)
        {
            rb.linearVelocity = new Vector2(moveSpeed, rb.linearVelocity.y);
            return;
        }
        if (!isDashing)
            rb.linearVelocity = new Vector2(CurrentRunSpeed, rb.linearVelocity.y);

        // Keep the run getting faster for as long as the player survives.
        moveSpeed = Mathf.Min(maxMoveSpeed, moveSpeed + Mathf.Max(0f, speedIncreaseRate) * Time.deltaTime);
        DashEndedRemaining = Mathf.Max(0f, DashEndedRemaining - Time.deltaTime);
        dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.Space))
            HandleJump();

        if (Input.GetKeyDown(KeyCode.Tab) && dashCooldownTimer <= 0f)
            StartDash();

        if (isDashing)
        {
            dashTimer -= Time.deltaTime;
            float progress = Mathf.Clamp01(1f - (dashTimer / currentDashDuration));
            rb.linearVelocity = new Vector2(CurrentRunSpeed + DashSpeedAt(progress), rb.linearVelocity.y);

            if (dashTimer <= 0f)
            {
                isDashing = false;
                DashEndedRemaining = .7f;
                rb.linearVelocity = new Vector2(CurrentRunSpeed, rb.linearVelocity.y);

            }
        }

    }

    private void FixedUpdate()
    {
        if (rb == null || !isDashing || isGrounded || (gameManager != null && gameManager.IsGameOver))
            return;

        Vector2 velocity = rb.linearVelocity;
        velocity.y = LimitAirDashFallSpeed(velocity.y);
        rb.linearVelocity = velocity;
    }

    internal static float LimitAirDashFallSpeed(float velocity) => Mathf.Max(velocity, -2.6f);

    internal float DashSpeedAt(float progress)
    {
        float envelope = Mathf.SmoothStep(0f, 1f, progress / .24f) *
            (1f - Mathf.SmoothStep(0f, 1f, (progress - .76f) / .24f));
        return Mathf.Clamp(dashSpeedBonus, 0f, 12f) * envelope;
    }

    private SpriteRenderer GetVisualRenderer()
    {
        if (runVisuals == null)
            runVisuals = GetComponent<PlayerRunVisuals>();
        return runVisuals != null && runVisuals.VisualRenderer != null
            ? runVisuals.VisualRenderer
            : GetComponent<SpriteRenderer>();
    }
    private bool CheckGrounded()
    {
        if (rb.linearVelocity.y > .05f)
            return false;

        if (groundCheck != null)
            return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer) != null;

        Collider2D playerCollider = GetComponent<Collider2D>();
        if (playerCollider == null)
            return false;

        Bounds bounds = playerCollider.bounds;
        Vector2 checkSize = new Vector2(
            Mathf.Max(0.1f, bounds.size.x * 0.7f),
            Mathf.Max(0.06f, groundCheckRadius * 0.6f));
        Vector2 checkCenter = new Vector2(bounds.center.x, bounds.min.y - checkSize.y * 0.25f);
        return Physics2D.OverlapBox(checkCenter, checkSize, 0f, groundLayer) != null;
    }

    private void HandleJump()
    {
        if (CanGroundJump)
        {
            isGrounded = false;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            GameSfx.Play("sfx_jump", 0.72f);
            return;
        }

        if (!CanAirJump)
            return;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        GameSfx.Play("sfx_doublejump", 0.78f);
        SpriteRenderer playerRenderer = GetVisualRenderer();
        if (!DoubleJumpEffectBurst.Play(transform.position, playerRenderer) && doubleJumpEffectPrefab != null)
            Instantiate(doubleJumpEffectPrefab, transform.position, Quaternion.identity);

        doubleJumpItemCount--;
        UpdateDoubleJumpUI();
    }

    private void StartDash()
    {
        isDashing = true;
        DashEndedRemaining = 0f;
        currentDashDuration = Mathf.Max(.42f, dashDuration);
        dashTimer = currentDashDuration;
        dashCooldownTimer = Mathf.Max(0f, dashCooldown);


        GameSfx.Play("sfx_dash", 0.16f);

        if (afterimageEffect != null)
            afterimageEffect.PlayDashBurst();
        if (cameraShake != null)
            cameraShake.Shake(0.04f, 0.015f);
    }

    public bool CollectPickup(RunPowerupType type)
    {
        if (TitleManager.IsAttractMode || (gameManager != null && gameManager.IsGameOver))
            return false;

        if (type == RunPowerupType.DoubleJump)
            AddDoubleJumpItem();
        else if (type == RunPowerupType.Coin)
        {
            if (gameManager == null)
                return false;
            gameManager.AwardCoinBonus(250);
        }
        else
        {
            if (powerups == null && !TryGetComponent(out powerups))
                return false;
            powerups.Collect(type);
        }

        if (gameManager != null && type != RunPowerupType.Coin)
            gameManager.ShowPickupFeedback(type);
        return true;
    }

    public void AddDoubleJumpItem()
    {
        doubleJumpItemCount++;
        UpdateDoubleJumpUI();
    }

    private void UpdateDoubleJumpUI()
    {
        if (doubleJumpText != null)
            doubleJumpText.text = GameLocalization.Translate("AIR JUMPS  x" + doubleJumpItemCount);
    }


    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision == null || collision.gameObject == null ||
            !collision.gameObject.name.Contains("Obstacle"))
            return;

        if (gameManager != null && gameManager.IsGameOver)
            return;

        if (powerups != null && powerups.TryAbsorbObstacle(collision.gameObject))
            return;

        GameSfx.Play("sfx_crash", 0.95f);
        if (cameraShake != null)
            cameraShake.Shake();

        SpriteRenderer playerRenderer = GetVisualRenderer();
        SpriteAssetBurst.SpawnResource(
            "JumpDashUI/fx_obstacle_impact",
            "ObstacleImpactVfx",
            transform.position,
            0.72f,
            playerRenderer != null ? playerRenderer.sortingLayerID : 0,
            playerRenderer != null ? playerRenderer.sortingOrder + 12 : 25,
            0.4f,
            0.25f,
            1.45f,
            -12f);

        if (gameManager != null)
            gameManager.GameOver();
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
