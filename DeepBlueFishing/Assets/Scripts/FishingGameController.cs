using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

/// <summary>
/// 작은 낚시 코어 루프를 담당합니다.
/// 상태마다 받을 입력을 나눠서 초보자도 흐름을 따라가기 쉽게 구성했습니다.
/// </summary>
public class FishingGameController : MonoBehaviour
{
    private const string FishingRodResourcePath = "DeepBlueGear/FishingRod_Quaternius";
    private const string FishingRodMaterialResourcePath = "DeepBlueGear/Mat_RodRuntime";
    private const float FishingRodModelScale = 0.18f;
    private const int FishingLinePointCount = 10;
    private const float RodChargeBackAngle = 34f;
    private const float RodExtraBackSwingAngle = 10f;
    private const float RodForwardSwingAngle = 46f;
    private const float RodFollowThroughAngle = 19f;
    private const float ReelInputDurationEquivalentSeconds = 0.42f;
    private const float ReelComboWindowSeconds = 5.8f;
    private const float MouseTurnRequiredDegrees = 300f;
    private const float WrongMouseTurnThreshold = 120f;
    private float wrongMouseTurnDegrees;
    private float mouseTurnPenaltyUntil;
    private bool reelNeedsMouseTurn;
    private int mouseTurnDirection;
    private Vector2 previousMouseHeading;
    private Vector2 pendingMouseDelta;
    private float mouseTurnDegrees;
    public const float ComboMistakePenaltySeconds = 1.5f;
    private const float TensionCautionThreshold = 0.4f;
    private const float TensionDangerThreshold = 0.7f;
    private const float TensionBreakThreshold = 1f;
    private const float CalmTensionMultiplier = 0.55f;
    private const float WarningTensionMultiplier = 1f;
    private const float SurgeTensionMultiplier = 1.9f;
    private const float MistakeTensionMultiplier = 1.45f;
    private static readonly Vector3 DefaultRodLocalPosition = new Vector3(0.34f, -0.55f, 0.68f);
    private static readonly Quaternion DefaultRodLocalRotation = Quaternion.Euler(27f, 0f, -20f);

    [System.Serializable]
    private struct FishReward
    {
        public string displayName;
        public Sprite icon;
        [Min(0f)] public float spawnWeight;
    }

    private enum FishingState
    {
        Ready,
        Charging,
        Casting,
        WaitingForBite,
        Bite,
        Reeling,
        Caught,
        Failed
    }

    [Header("장면 연결")]
    [SerializeField] private Transform viewCamera;
    [SerializeField] private Transform rodTip;
    [SerializeField] private Transform bobber;
    [SerializeField] private LineRenderer fishingLine;
    [SerializeField] private Sprite catchFishIcon;
    [SerializeField] private FishReward[] fishRewards;

    [Header("게임 규칙 - Inspector에서 조정")]
    [SerializeField, Min(0.1f)] private float maxCastChargeSeconds = 2f;
    [SerializeField, Min(0f)] private float minimumBiteDelaySeconds = 3f;
    [SerializeField, Min(0f)] private float maximumBiteDelaySeconds = 8f;
    [SerializeField, Min(0.1f)] private float hookWindowSeconds = 5f;
    [SerializeField, Range(3, 5)] private int baseHookComboLength = 3;
    [SerializeField, Range(0f, 0.4f)] private float perfectHookProgressBonus = 0.15f;
    [FormerlySerializedAs("reelProgressPerSecond"), SerializeField, Min(0f), Tooltip("릴링 WASD 콤보 1회 완성 시 진행도")]
    private float reelProgressPerCombo = 0.25f;
    [SerializeField, Min(0f), Tooltip("WASD 입력 1회가 만드는 장력의 기준값")]
    private float tensionGainPerSecond = 0.32f;
    [SerializeField, Min(0f), Tooltip("WASD 입력을 멈췄을 때 초당 회복되는 장력")]
    private float tensionLossPerSecond = 0.32f;
    [SerializeField] private float waterLevel = 0.05f;
    [SerializeField] private Vector2 waterBoundsX = new Vector2(-24f, 24f);
    [SerializeField] private Vector2 waterBoundsZ = new Vector2(13f, 42f);

    private FishingState state = FishingState.Ready;
    private float castChargeSeconds;
    public float LandingDistance { get; private set; }
    private int FishingBand => LandingDistance < 11f ? 0 : LandingDistance < 17f ? 1 : 2;
    public string LandingZone => FishingBand == 0 ? "얕은 물가" : FishingBand == 1 ? "중거리 수역" : "먼 깊은 수역";
    private float stateTimer;
    private float reelProgress;
    private float lineTension;
    private Vector3 bobberHomePosition;
    private bool hasBobberPosition;
    private FishReward currentFishReward;
    private bool hasCurrentFishReward;
    private string resultMessage;
    private Collider waterVolume;
    private enum FishEffort { Calm, Warning, Surge }
    private FishEffort fishEffort;
    private float effortSeconds;
    private float fishWeightKg;
    private float fishPressure = 1f;
    private readonly int[] reelComboSequence = new int[5];
    private float reelKeyWindowSeconds = ReelComboWindowSeconds;
    private int reelComboLength;
    private int reelComboStep;
    private float reelComboErrorUntil;
    private float hookComboWindowSeconds;
    private bool perfectHookCombo;
    private float resultDismissAfter;
    private bool firstDiscovery;
    private bool newWeightRecord;
    private string completedGoal;
    private bool completedDailyRequest;
    private Vector3 reelBobberStartPosition;
    private Vector3 reelBobberEndPosition;
    private Vector3 bobberPullVelocity;
    private float nextWaterStruggleSplashTime;
    private float rodPullPulseStartedAt;
    private float rodPullPulseDuration;
    private float rodPullPulseAngle;
    private int comboCompletedRevision;
    private Transform rodRoot;
    private Transform rodShaft;
    private Vector3 rodRootBasePosition;
    private Quaternion rodRootBaseRotation;
    private Vector3 rodShaftBaseScale;
    private Vector3 rodShaftBasePosition;
    private Vector3 rodTipBasePosition;
    private float castAnimationProgress;
    private float castMotionStrength;
    private Renderer[] bobberRenderers;
    private MaterialPropertyBlock gearPropertyBlock;
    private DeepBlueFishShowcase fishShowcase;
    private FishingVfxController fishingVfx;

    public bool IsCharging => state == FishingState.Charging;
    public bool LocksFishingView => IsWaitingForBite || IsComboActive || IsResultVisible;
    public Transform FishingViewTarget => IsWaitingForBite || IsComboActive ? bobber : null;
    public bool IsWaitingForBite => state == FishingState.WaitingForBite;
    public float CastChargeNormalized => maxCastChargeSeconds <= 0f ? 0f : castChargeSeconds / maxCastChargeSeconds;
    public bool IsReeling => state == FishingState.Reeling;
    public float ReelProgress => reelProgress;
    public float LineTension => lineTension;
    public bool IsLineTensionElevated => lineTension >= TensionCautionThreshold;
    public bool IsLineTensionDanger => lineTension >= TensionDangerThreshold;
    public bool IsBiteActive => state == FishingState.Bite;
    public float BiteSecondsRemaining => IsBiteActive ? Mathf.Max(0f, stateTimer) : 0f;
    public bool IsComboActive => IsBiteActive || IsReeling;
    public bool IsMouseTurnActive => IsBiteActive || (IsReeling && reelNeedsMouseTurn);
    public bool IsClockwiseMouseTurn => mouseTurnDirection < 0;
    public float MouseTurnProgress => Mathf.Clamp01(mouseTurnDegrees / MouseTurnRequiredDegrees);
    public bool IsMouseTurnPenaltyVisible => IsMouseTurnActive && Time.unscaledTime < mouseTurnPenaltyUntil;
    public int ActiveComboLength => IsReeling && !reelNeedsMouseTurn ? reelComboLength : 0;
    public int ActiveComboStep => IsReeling && !reelNeedsMouseTurn ? reelComboStep : 0;
    public bool IsComboInputError => IsReeling && !reelNeedsMouseTurn && Time.unscaledTime < reelComboErrorUntil;
    public string ComboStageTitle => IsBiteActive ? "입질! 마우스 챔질" : IsMouseTurnActive ? "마우스 릴링" : IsReeling ? "WASD 릴링 콤보" : string.Empty;
    public int KeyHitRevision { get; private set; }
    public int LastKeyHitSlot { get; private set; }
    public int LastKeyHitLength { get; private set; }
    public int ComboCompletedRevision => comboCompletedRevision;
    public float ComboTimeRemainingNormalized
    {
        get
        {
            float window = IsReeling
                ? (reelNeedsMouseTurn ? ReelComboWindowSeconds : reelKeyWindowSeconds)
                : hookComboWindowSeconds;
            return IsComboActive && window > 0f ? Mathf.Clamp01(stateTimer / window) : 0f;
        }
    }
    public string ComboStatusText => IsMouseTurnActive
        ? $"회전 {MouseTurnProgress:P0}   ·   남은 시간 {Mathf.Max(0f, stateTimer):0.0}초"
        : IsReeling ? $"입력 {reelComboStep}/{reelComboLength}   ·   남은 시간 {Mathf.Max(0f, stateTimer):0.0}초"
        : string.Empty;
    public string ComboInstructionText => IsMouseTurnActive
        ? $"마우스로 {(IsClockwiseMouseTurn ? "시계" : "반시계")} 방향의 원을 그리세요."
        : IsReeling ? IsLineTensionDanger ? "장력 위험 · 잠시 멈춰 줄을 느슨하게 하세요."
            : IsFishSurging ? "강한 저항 · 입력을 멈추고 기다리세요."
            : IsSurgeWarning ? "저항 예고 · 다음 안정 구간을 준비하세요."
            : "안정 구간 · 콤보를 완성해 릴을 감으세요."
        : string.Empty;
    public bool IsPerfectHookCombo => perfectHookCombo;
    public float PerfectHookProgressBonus => perfectHookProgressBonus;
    public bool IsResultVisible => state == FishingState.Caught || state == FishingState.Failed;
    public bool DidCatchFish => state == FishingState.Caught;
    public string PromptText => GetPrompt();
    public string ResultTitle => !DidCatchFish ? "낚시 실패" : firstDiscovery ? "새 물고기 발견!" : newWeightRecord ? "개인 최고 기록!" : "낚시 성공";
    public string ResultMessage => string.IsNullOrEmpty(resultMessage) ? "왼쪽 버튼을 눌러 다시 낚시하세요." : resultMessage;
    public string ResultFishName => hasCurrentFishReward && !string.IsNullOrWhiteSpace(currentFishReward.displayName)
        ? currentFishReward.displayName
        : "무지개송어";
    public Sprite ResultFishIcon => hasCurrentFishReward ? currentFishReward.icon : catchFishIcon;
    public int FishSpeciesCount => fishRewards != null ? fishRewards.Length : 0;
    public string FishSpeciesName(int index) => fishRewards[index].displayName;
    public Sprite FishSpeciesIcon(int index) => fishRewards[index].icon;
    public bool IsFishSurging => IsReeling && fishEffort == FishEffort.Surge;
    public bool IsSurgeWarning => IsReeling && fishEffort == FishEffort.Warning;
    public float ResultWeightKg => DidCatchFish ? fishWeightKg : 0f;
    public bool IsFirstDiscovery => DidCatchFish && firstDiscovery;
    public bool IsNewWeightRecord => DidCatchFish && newWeightRecord;
    public string CompletedGoal => completedGoal;
    public bool CompletedDailyRequest => DidCatchFish && completedDailyRequest;
    public bool CanDismissResult => IsResultVisible && Time.time >= resultDismissAfter;
    public int ActiveComboDirectionAt(int index)
    {
        if (!IsComboActive || index < 0 || index >= ActiveComboLength) return -1;
        return reelComboSequence[index];
    }
    public string FightHint => IsLineTensionDanger ? "장력 위험 · 잠시 쉬어 줄을 느슨하게 하세요."
        : IsSurgeWarning ? "저항 예고 · 콤보를 잠시 멈출 준비를 하세요."
        : IsFishSurging ? "강한 저항 · 콤보를 멈추고 쉬어 주세요."
        : "안정 · WASD 콤보를 입력하세요.";

    private void Start()
    {
        if (GetComponent<FishingMusicController>() == null)
            gameObject.AddComponent<FishingMusicController>();
        WaterDeathZone waterZone = FindFirstObjectByType<WaterDeathZone>();
        if (waterZone != null) waterVolume = waterZone.GetComponent<Collider>();
        if (GetComponent<DeepBlueMenus>() == null) gameObject.AddComponent<DeepBlueMenus>();
        if (bobber != null)
        {
            bobber.gameObject.SetActive(false);
        }

        if (fishingLine != null)
        {
            fishingLine.positionCount = FishingLinePointCount;
            fishingLine.enabled = false;
        }

        if (viewCamera == null || rodTip == null || bobber == null || fishingLine == null)
        {
            Debug.LogError("FishingGameController: Scene Builder에서 카메라, 낚싯대 끝, 찌, 낚싯줄을 연결해야 합니다.", this);
        }

        if (GetComponent<FishingHUD>() == null)
        {
            gameObject.AddComponent<FishingHUD>();
        }

        fishingVfx = GetComponent<FishingVfxController>();
        if (fishingVfx == null) fishingVfx = gameObject.AddComponent<FishingVfxController>();
        fishingVfx.SetWaterSurfaceHeight(waterLevel);
        if (GetComponent<FishingWeatherController>() == null)
            gameObject.AddComponent<FishingWeatherController>();

        PrepareGearVisuals();
        if (viewCamera != null)
        {
            GameObject fishView = new GameObject("Caught Fish 3D View");
            fishView.transform.SetParent(viewCamera, false);
            fishShowcase = fishView.AddComponent<DeepBlueFishShowcase>();
            fishShowcase.Hide();
        }
    }

    /// <summary>상점에서 장비를 바꾼 직후 1인칭 낚싯대와 찌 모양을 갱신합니다.</summary>
    public void RefreshGearVisuals()
    {
        if (rodRoot == null || rodTip == null) return;
        DeepBlueGearCatalog.RodDefinition rod = DeepBlueGearCatalog.FindRod(DeepBlueProfile.ActiveRodId);
        if (string.IsNullOrEmpty(rod.Id)) rod = DeepBlueGearCatalog.RodAt(0);

        rodRoot.localPosition = rodRootBasePosition;
        rodRoot.localRotation = rodRootBaseRotation;

        if (rodShaft != null)
        {
            Vector3 scale = rodShaftBaseScale;
            scale.y *= rod.LengthMultiplier;
            rodShaft.localScale = scale;
            Vector3 shaftPosition = rodShaftBasePosition;
            shaftPosition.y *= rod.LengthMultiplier;
            rodShaft.localPosition = shaftPosition;
            Renderer[] rodRenderers = rodShaft.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in rodRenderers)
            {
                SetTint(renderer, rod.Color);
            }
        }

        Vector3 tipPosition = rodTipBasePosition;
        tipPosition.y *= rod.LengthMultiplier;
        rodTip.localPosition = tipPosition;

        DeepBlueGearCatalog.BobberDefinition bobberStyle = DeepBlueGearCatalog.FindBobber(DeepBlueProfile.ActiveBobberId);
        if (string.IsNullOrEmpty(bobberStyle.Id)) bobberStyle = DeepBlueGearCatalog.BobberAt(0);
        if (bobberRenderers == null && bobber != null) bobberRenderers = bobber.GetComponentsInChildren<Renderer>(true);
        if (bobberRenderers != null)
        {
            foreach (Renderer renderer in bobberRenderers)
            {
                bool whitePart = renderer.name.Contains("White");
                Color tint = whitePart
                    ? bobberStyle.Id == "moonlight" ? new Color(0.64f, 0.9f, 0.94f) : new Color(0.94f, 0.94f, 0.88f)
                    : bobberStyle.Color;
                SetTint(renderer, tint);
            }
        }
    }

    private void PrepareGearVisuals()
    {
        gearPropertyBlock = new MaterialPropertyBlock();
        rodRoot = rodTip != null ? rodTip.parent : null;
        if (rodRoot != null)
        {
            rodRootBasePosition = DefaultRodLocalPosition;
            rodRootBaseRotation = DefaultRodLocalRotation;
            rodRoot.localPosition = rodRootBasePosition;
            rodRoot.localRotation = rodRootBaseRotation;
            EnsureFishingRodAsset();
            rodShaft = rodRoot.Find("Rod Shaft");
            rodTipBasePosition = rodTip.localPosition;
            if (rodShaft != null)
            {
                rodShaftBaseScale = rodShaft.localScale;
                rodShaftBasePosition = rodShaft.localPosition;
            }
        }
        RefreshGearVisuals();
    }

    private void EnsureFishingRodAsset()
    {
        if (rodRoot == null) return;

        Transform existingShaft = rodRoot.Find("Rod Shaft");
        if (existingShaft != null && existingShaft.Find("Quaternius Fishing Rod Model") != null) return;

        GameObject rodPrefab = Resources.Load<GameObject>(FishingRodResourcePath);
        if (rodPrefab == null)
        {
            Debug.LogWarning("FishingGameController: Resources/DeepBlueGear/FishingRod_Quaternius.obj를 불러오지 못해 기본 낚싯대를 유지합니다.", this);
            return;
        }

        if (existingShaft != null)
        {
            existingShaft.gameObject.SetActive(false);
            Destroy(existingShaft.gameObject);
        }

        GameObject shaftObject = new GameObject("Rod Shaft");
        Transform shaft = shaftObject.transform;
        shaft.SetParent(rodRoot, false);

        GameObject model = Instantiate(rodPrefab, shaft, false);
        model.name = "Quaternius Fishing Rod Model";
        model.transform.localPosition = new Vector3(0f, -0.14f, 0f);
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * FishingRodModelScale;

        Material rodMaterial = Resources.Load<Material>(FishingRodMaterialResourcePath);
        if (rodMaterial != null)
        {
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                if (materials.Length == 0) materials = new Material[1];
                for (int i = 0; i < materials.Length; i++) materials[i] = rodMaterial;
                renderer.sharedMaterials = materials;
            }
        }

        Transform oldTipGuide = rodTip != null ? rodTip.Find("Rod Tip Guide") : null;
        if (oldTipGuide != null)
        {
            oldTipGuide.gameObject.SetActive(false);
            Destroy(oldTipGuide.gameObject);
        }
    }

    private void SetTint(Renderer renderer, Color color)
    {
        if (renderer == null) return;
        if (gearPropertyBlock == null) gearPropertyBlock = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(gearPropertyBlock);
        gearPropertyBlock.SetColor("_BaseColor", color);
        gearPropertyBlock.SetColor("_Color", color);
        renderer.SetPropertyBlock(gearPropertyBlock);
    }

    private void Update()
    {
        if (DeepBlueMenus.BlocksGameplay) return;
        Mouse mouse = Mouse.current;
        bool leftPressed = mouse != null && mouse.leftButton.wasPressedThisFrame;
        bool leftReleased = mouse != null && mouse.leftButton.wasReleasedThisFrame;
        bool leftHeld = mouse != null && mouse.leftButton.isPressed;

        switch (state)
        {
            case FishingState.Ready:
                if (leftPressed)
                {
                    castChargeSeconds = 0f;
                    state = FishingState.Charging;
                }
                break;

            case FishingState.Charging:
                if (leftHeld)
                {
                    castChargeSeconds = Mathf.Min(castChargeSeconds + Time.deltaTime, maxCastChargeSeconds);
                }

                if (leftReleased)
                {
                    StartCoroutine(CastBobber());
                }
                break;

            case FishingState.WaitingForBite:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    BeginBiteCombo();
                }
                break;

            case FishingState.Bite:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    FinishFishing(false, "마우스 챔질 시간이 지나 물고기를 놓쳤습니다.");
                    break;
                }
                if (UpdateMouseTurn()) StartReelingFromHookCombo();

                break;

            case FishingState.Reeling:
                UpdateReeling();
                break;

            case FishingState.Caught:
            case FishingState.Failed:
                if (leftPressed && CanDismissResult)
                {
                    ResetFishing();
                }
                break;
        }

        UpdateBobberMotion();
        UpdateRodMotion();
        UpdateFishingLine();
    }

    private IEnumerator CastBobber()
    {
        if (viewCamera == null || rodTip == null || bobber == null || fishingLine == null)
        {
            state = FishingState.Failed;
            yield break;
        }

        float castPower = Mathf.Clamp01(castChargeSeconds / maxCastChargeSeconds);
        float elevation = Mathf.Asin(Mathf.Clamp01(viewCamera.forward.y));
        // The rod supplies a forward throw even at level aim. Loft adds the most range at 45 degrees.
        float rangeBoost = 1f + 0.65f * Mathf.Sin(2f * elevation);
        if (!TryCalculateLandingPoint(castPower, rangeBoost, out Vector3 finish))
        {
            FinishFishing(false, "가까운 수면을 찾지 못했습니다. 물가 쪽에서 다시 던져 주세요.");
            yield break;
        }

        LandingDistance = Vector3.ProjectOnPlane(finish - viewCamera.position, Vector3.up).magnitude;
        castMotionStrength = Mathf.Lerp(0.5f, 1f, castPower);
        castAnimationProgress = 0f;
        state = FishingState.Casting;
        bobber.gameObject.SetActive(true);
        bobber.position = rodTip.position;
        fishingLine.enabled = true;

        const float windupSeconds = 0.11f;
        float arcHeight = Mathf.Lerp(1.05f, 2.25f, castPower)
            + LandingDistance * Mathf.Sin(elevation) * 0.22f;
        float flightSeconds = 0.62f * Mathf.Sqrt(arcHeight / 1.65f);
        float elapsed = 0f;
        bool bobberReleased = false;
        Vector3 start = bobber.position;
        while (elapsed < windupSeconds + flightSeconds)
        {
            elapsed += Time.deltaTime;
            castAnimationProgress = Mathf.Clamp01(elapsed / (windupSeconds + flightSeconds));

            if (elapsed < windupSeconds)
            {
                // Keep the float at the rod tip while the rod loads backward.
                bobber.position = rodTip.position;
            }
            else
            {
                if (!bobberReleased)
                {
                    start = rodTip.position;
                    bobber.position = start;
                    bobberReleased = true;
                }

                float flightT = Mathf.Clamp01((elapsed - windupSeconds) / flightSeconds);
                float arc = 4f * flightT * (1f - flightT) * arcHeight;
                bobber.position = Vector3.Lerp(start, finish, flightT) + Vector3.up * arc;
            }
            yield return null;
        }

        castAnimationProgress = 1f;
        bobber.position = finish;
        bobberHomePosition = finish;
        hasBobberPosition = true;
        state = FishingState.WaitingForBite;
        if (fishingVfx != null) fishingVfx.PlayCastSplash(finish);
        DeepBlueGearCatalog.BobberDefinition bobberStyle = DeepBlueGearCatalog.FindBobber(DeepBlueProfile.ActiveBobberId);
        if (string.IsNullOrEmpty(bobberStyle.Id)) bobberStyle = DeepBlueGearCatalog.BobberAt(0);
        float biteScale = bobberStyle.BiteDelayMultiplier;
        stateTimer = Random.Range(minimumBiteDelaySeconds * biteScale,
            Mathf.Max(minimumBiteDelaySeconds, maximumBiteDelaySeconds) * biteScale);
    }

    private bool TryCalculateLandingPoint(float castPower, float rangeBoost, out Vector3 point)
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(viewCamera.forward, Vector3.up).normalized;
        if (flatForward.sqrMagnitude < 0.001f)
        {
            flatForward = transform.forward;
        }

        DeepBlueGearCatalog.RodDefinition rod = DeepBlueGearCatalog.FindRod(DeepBlueProfile.ActiveRodId);
        if (string.IsNullOrEmpty(rod.Id)) rod = DeepBlueGearCatalog.RodAt(0);
        float distance = Mathf.Lerp(6f, 20f, castPower) * rod.CastMultiplier * rangeBoost;
        point = viewCamera.position + flatForward * distance;
        point.x = Mathf.Clamp(point.x, waterBoundsX.x, waterBoundsX.y);
        point.z = Mathf.Clamp(point.z, waterBoundsZ.x, waterBoundsZ.y);
        point.y = waterLevel + 0.12f;
        if (IsClearWater(point)) return true;

        // 사각형 수역 안에도 둔덕·바위가 있을 수 있어 실제 지면을 확인합니다.
        // 정상 착수는 그대로 유지하고, 막힌 위치만 최대 4m 안에서 보정합니다.
        Vector3 requestedPoint = point;
        for (float radius = 0.5f; radius <= 4f; radius += 0.5f)
        {
            for (int direction = 0; direction < 16; direction++)
            {
                float angle = direction * (Mathf.PI * 2f / 16f);
                Vector3 candidate = requestedPoint + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                if (candidate.x < waterBoundsX.x || candidate.x > waterBoundsX.y ||
                    candidate.z < waterBoundsZ.x || candidate.z > waterBoundsZ.y) continue;
                if (!IsClearWater(candidate)) continue;
                point = candidate;
                return true;
            }
        }

        return false;
    }

    private bool IsClearWater(Vector3 point)
    {
        if (waterVolume == null || !waterVolume.enabled || !waterVolume.gameObject.activeInHierarchy)
            return false;

        Vector3 surface = new Vector3(point.x, waterLevel, point.z);
        if ((waterVolume.ClosestPoint(surface) - surface).sqrMagnitude > 0.0001f) return false;

        // 수면용 Water 레이어와 Trigger는 제외하고 바닥·부두·바위를 검사합니다.
        int solidLayers = Physics.DefaultRaycastLayers & ~(1 << 4);
        return Physics.Raycast(surface + Vector3.up * 100f, Vector3.down, out RaycastHit hit,
                   200f, solidLayers, QueryTriggerInteraction.Ignore)
               && hit.point.y < waterLevel - 0.1f;
    }

    private void UpdateReeling()
    {
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            FinishFishing(false, "릴링 시간이 지나 물고기를 놓쳤습니다.");
            return;
        }

        float previousTension = lineTension;
        FishEffort previousEffort = fishEffort;
        // 메뉴가 열린 동안에는 Update가 멈춰 저항 주기와 장력 회복도 함께 멈춥니다.
        effortSeconds -= Time.deltaTime;
        if (effortSeconds <= 0f)
        {
            if (fishEffort == FishEffort.Calm)
            {
                fishEffort = FishEffort.Warning;
                effortSeconds = 0.75f;
            }
            else if (fishEffort == FishEffort.Warning)
            {
                fishEffort = FishEffort.Surge;
                effortSeconds = Random.Range(1f, 1.5f);
            }
            else
            {
                fishEffort = FishEffort.Calm;
                effortSeconds = Random.Range(1.6f, 2.4f);
            }
        }

        if (previousEffort != FishEffort.Surge && fishEffort == FishEffort.Surge && bobber != null && fishingVfx != null)
        {
            fishingVfx.PlayFishSurge(bobber.position);
            nextWaterStruggleSplashTime = Time.time + 0.24f;
        }

        if (fishEffort == FishEffort.Surge && bobber != null && fishingVfx != null
            && Time.time >= nextWaterStruggleSplashTime)
        {
            fishingVfx.PlayWaterStruggle(bobber.position, Mathf.Lerp(0.55f, 1f, lineTension));
            nextWaterStruggleSplashTime = Time.time + Mathf.Lerp(0.58f, 0.34f, lineTension);
        }

        lineTension = Mathf.Max(0f, lineTension - tensionLossPerSecond * (IsFishSurging ? 0.3f : 0.7f) * Time.deltaTime);
        if (reelNeedsMouseTurn && UpdateMouseTurn())
        {
            DeepBlueGearCatalog.RodDefinition rod = DeepBlueGearCatalog.FindRod(DeepBlueProfile.ActiveRodId);
            if (string.IsNullOrEmpty(rod.Id)) rod = DeepBlueGearCatalog.RodAt(0);
            CompleteReelCombo(rod);
        }
        else if (!reelNeedsMouseTurn)
        {
            int direction = ReadDirectionKeyInput();
            if (direction >= 0)
            {
                bool correct = direction == reelComboSequence[reelComboStep];
                if (bobber != null && fishingVfx != null)
                {
                    float inputProgress = Mathf.Clamp01((reelComboStep + (correct ? 1f : 0f)) / reelComboLength);
                    fishingVfx.PlayComboInput(bobber.position, viewCamera, direction, correct, inputProgress);
                }
                DeepBlueGearCatalog.RodDefinition rod = DeepBlueGearCatalog.FindRod(DeepBlueProfile.ActiveRodId);
                if (string.IsNullOrEmpty(rod.Id)) rod = DeepBlueGearCatalog.RodAt(0);

                float effortMultiplier = IsFishSurging ? SurgeTensionMultiplier
                    : IsSurgeWarning ? WarningTensionMultiplier : CalmTensionMultiplier;
                float mistakeMultiplier = correct ? 1f : MistakeTensionMultiplier;
                lineTension += tensionGainPerSecond * ReelInputDurationEquivalentSeconds
                    * rod.TensionMultiplier * effortMultiplier * fishPressure * mistakeMultiplier;

                if (correct)
                {
                    LastKeyHitSlot = reelComboStep;
                    LastKeyHitLength = reelComboLength;
                    KeyHitRevision++;
                    reelComboStep++;
                    reelComboErrorUntil = 0f;
                    if (reelComboStep >= reelComboLength)
                    {
                        reelNeedsMouseTurn = true;
                        BeginMouseTurn();
                        stateTimer = ReelComboWindowSeconds;
                    }
                }
                else
                {
                    reelComboStep = direction == reelComboSequence[0] ? 1 : 0;
                    reelComboErrorUntil = Time.unscaledTime + 0.8f;
                    stateTimer = Mathf.Max(0f, stateTimer - ComboMistakePenaltySeconds);
                }
            }

        }
        reelProgress = Mathf.Clamp01(reelProgress);
        lineTension = Mathf.Clamp01(lineTension);

        if (bobber != null && fishingVfx != null)
        {
            if (previousTension < TensionDangerThreshold && lineTension >= TensionDangerThreshold)
                fishingVfx.PlayTensionCue(bobber.position, true);
            else if (previousTension < TensionCautionThreshold && lineTension >= TensionCautionThreshold)
                fishingVfx.PlayTensionCue(bobber.position, false);
        }

        if (reelProgress >= 1f)
        {
            FinishFishing(true, "물고기를 낚았습니다!");
        }
        else if (lineTension >= TensionBreakThreshold)
        {
            FinishFishing(false, "줄에 힘이 너무 많이 걸려 끊어졌습니다.\n다음에는 저항 중 WASD 콤보를 멈춰 주세요.");
        }
    }

    private void CompleteReelCombo(DeepBlueGearCatalog.RodDefinition rod)
    {
        float effortProgressMultiplier = IsFishSurging ? 0f : IsSurgeWarning ? 0.6f : 1f;
        float progressGained = reelProgressPerCombo * rod.ReelMultiplier * effortProgressMultiplier;
        reelProgress += progressGained;
        if (progressGained > 0f)
        {
            TriggerRodPull(Mathf.Lerp(11f, 20f, effortProgressMultiplier), 0.24f);
            comboCompletedRevision++;
            if (bobber != null && fishingVfx != null) fishingVfx.PlayReelCombo(bobber.position);
        }
        reelComboStep = 0;
        reelNeedsMouseTurn = false;
        stateTimer = reelKeyWindowSeconds;
        GenerateDirectionSequence(reelComboSequence, reelComboLength);
    }

    private void FinishFishing(bool caught, string message)
    {
        // 결과 프레임이 다시 호출되어도 저장이 두 번 증가하지 않게 막습니다.
        if (IsResultVisible) return;
        completedDailyRequest = false;
        if (caught)
        {
            DeepBlueCollectionProgress before = DeepBlueCollectionProgress.Read(this);
            firstDiscovery = DeepBlueProfile.CatchCount(ResultFishIcon) == 0;
            float previousBest = DeepBlueProfile.BestWeight(ResultFishIcon);
            newWeightRecord = fishWeightKg > previousBest;
            DeepBlueProfile.RecordCatch(ResultFishIcon, fishWeightKg);
            completedDailyRequest = DeepBlueFishingRequest.RegisterCatch(ResultFishIcon, fishWeightKg, perfectHookCombo);
            if (fishShowcase != null) fishShowcase.Show(ResultFishIcon, fishWeightKg);
            DeepBlueCollectionProgress after = DeepBlueCollectionProgress.Read(this);
            completedGoal = after.Stage > before.Stage ? before.Title : string.Empty;
            string record = firstDiscovery ? "도감에 첫 기록을 남겼어요."
                : previousBest <= 0f ? "이 어종의 첫 무게 기록!"
                : newWeightRecord ? $"이전 최고 {DeepBlueFishDetails.FormatWeight(previousBest, ResultFishIcon)} kg를 넘었어요!"
                : $"개인 최고 {DeepBlueFishDetails.FormatWeight(previousBest, ResultFishIcon)} kg";
            message = record;
            if (!string.IsNullOrEmpty(completedGoal)) message += "\n목표 달성! " + completedGoal;
            else message += "\n" + after.Summary;
            if (completedDailyRequest)
            {
                DeepBlueFishingRequest.Snapshot request = DeepBlueFishingRequest.Read();
                message += $"\n오늘의 의뢰 달성! 보상 +{request.RewardCredits} C";
            }
        }

        state = caught ? FishingState.Caught : FishingState.Failed;
        if (fishingVfx != null && bobber != null && bobber.gameObject.activeSelf)
        {
            if (caught) fishingVfx.PlayCatch(bobber.position);
            else if (message.Contains("줄에 힘이 너무 많이")) fishingVfx.PlayLineSnap(bobber.position);
            else fishingVfx.PlayFishEscape(bobber.position);
        }
        resultMessage = message;
        resultDismissAfter = Time.time + 0.8f;
        Debug.Log(message, this);
    }

    private void ChooseFishReward()
    {
        if (fishRewards != null && fishRewards.Length > 0)
        {
            float totalWeight = 0f;
            int selected = -1;
            for (int i = 0; i < fishRewards.Length; i++)
            {
                Sprite icon = fishRewards[i].icon;
                int band = DeepBlueFishDetails.CastBand(icon != null ? icon.name : string.Empty);
                if (band != FishingBand) continue;

                float weight = RewardSpawnWeight(fishRewards[i]);
                if (weight <= 0f) continue;
                totalWeight += weight;
                if (selected < 0 || Random.value * totalWeight < weight) selected = i;
            }
            // Older or custom scenes may only provide fish for one distance band.
            currentFishReward = fishRewards[selected >= 0 ? selected : Random.Range(0, fishRewards.Length)];
        }
        else
        {
            currentFishReward.displayName = "무지개송어";
            currentFishReward.icon = catchFishIcon;
        }

        hasCurrentFishReward = true;
    }

    private void BeginBiteCombo()
    {
        ChooseFishReward();
        fishWeightKg = DeepBlueFishDetails.RollWeight(ResultFishIcon);
        fishPressure = DeepBlueFishDetails.FightPressure(ResultFishIcon, fishWeightKg);
        ConfigureFishingDifficulty();
        perfectHookCombo = false;
        state = FishingState.Bite;
        BeginMouseTurn();
        stateTimer = hookComboWindowSeconds;
        if (bobber != null && fishingVfx != null) fishingVfx.PlayBite(bobber.position);

        Debug.Log($"입질! 마우스 회전을 {hookComboWindowSeconds:0.#}초 안에 입력하세요.", this);
    }

    private void ConfigureFishingDifficulty()
    {
        Vector2 weightRange = DeepBlueFishDetails.WeightRange(ResultFishIcon);
        float weightRatio = Mathf.InverseLerp(weightRange.x, weightRange.y, fishWeightKg);
        int rarityTier = weightRange.y > 60f ? 3 : weightRange.y > 10f ? 2 : weightRange.y > 1f ? 1 : 0;
        int heavyFishBonus = weightRatio >= 0.75f ? 1 : 0;

        reelComboLength = Mathf.Clamp(baseHookComboLength + (rarityTier + 1) / 2 + heavyFishBonus, 3, reelComboSequence.Length);
        reelKeyWindowSeconds = ReelComboWindowSeconds - rarityTier * 0.4f - weightRatio * 0.65f;
        float timeLimit = hookWindowSeconds * 0.76f - rarityTier * 0.25f - weightRatio * 0.35f;
        hookComboWindowSeconds = Mathf.Clamp(timeLimit, Mathf.Min(2.6f, hookWindowSeconds), hookWindowSeconds);
    }

    private void GenerateDirectionSequence(int[] sequence, int length)
    {
        for (int i = 0; i < length; i++)
        {
            int direction = Random.Range(0, 4);
            if (i > 0 && direction == sequence[i - 1])
            {
                direction = (direction + Random.Range(1, 4)) % 4;
            }
            sequence[i] = direction;
        }
    }

    private static int ReadDirectionKeyInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return -1;
        if (keyboard.wKey.wasPressedThisFrame) return 0;
        if (keyboard.dKey.wasPressedThisFrame) return 1;
        if (keyboard.sKey.wasPressedThisFrame) return 2;
        if (keyboard.aKey.wasPressedThisFrame) return 3;
        return -1;
    }

    private void BeginMouseTurn()
    {
        mouseTurnDirection = Random.Range(0, 2) == 0 ? -1 : 1;
        previousMouseHeading = Vector2.zero;
        pendingMouseDelta = Vector2.zero;
        mouseTurnDegrees = 0f;
        wrongMouseTurnDegrees = 0f;
        mouseTurnPenaltyUntil = 0f;
    }

    private bool UpdateMouseTurn()
    {
        if (Mouse.current == null) return false;
        pendingMouseDelta += Mouse.current.delta.ReadValue();
        if (pendingMouseDelta.sqrMagnitude < 36f) return false;

        Vector2 heading = pendingMouseDelta.normalized;
        pendingMouseDelta = Vector2.zero;
        if (previousMouseHeading != Vector2.zero)
        {
            float turn = Vector2.SignedAngle(previousMouseHeading, heading);
            float directedTurn = turn * mouseTurnDirection;
            if (Mathf.Abs(turn) > 100f)
            {
                mouseTurnDegrees = 0f;
                wrongMouseTurnDegrees = 0f;
            }
            else if (Mathf.Abs(turn) >= 1.5f)
            {
                mouseTurnDegrees = Mathf.Max(0f, mouseTurnDegrees + directedTurn);
                wrongMouseTurnDegrees = Mathf.Max(0f, wrongMouseTurnDegrees - directedTurn);
                if (wrongMouseTurnDegrees >= WrongMouseTurnThreshold)
                {
                    stateTimer = Mathf.Max(0f, stateTimer - ComboMistakePenaltySeconds);
                    mouseTurnPenaltyUntil = Time.unscaledTime + 0.8f;
                    wrongMouseTurnDegrees = 0f;
                }
            }
        }
        previousMouseHeading = heading;
        return mouseTurnDegrees >= MouseTurnRequiredDegrees;
    }

    private void StartReelingFromHookCombo()
    {
        float elapsed = hookComboWindowSeconds - stateTimer;
        perfectHookCombo = elapsed <= hookComboWindowSeconds * 0.48f;
        fishEffort = FishEffort.Calm;
        effortSeconds = Random.Range(1.6f, 2.4f);
        reelComboStep = 0;
        reelComboErrorUntil = 0f;
        nextWaterStruggleSplashTime = Time.time + 0.35f;
        GenerateDirectionSequence(reelComboSequence, reelComboLength);
        state = FishingState.Reeling;
        reelNeedsMouseTurn = false;
        stateTimer = reelKeyWindowSeconds;
        reelProgress = perfectHookCombo ? perfectHookProgressBonus : 0f;
        lineTension = 0f;
        reelBobberStartPosition = bobberHomePosition;
        Vector3 towardPlayer = viewCamera != null
            ? Vector3.ProjectOnPlane(viewCamera.position - bobberHomePosition, Vector3.up).normalized
            : Vector3.zero;
        Vector3 pullOffset = towardPlayer * 3.5f;
        reelBobberEndPosition = new Vector3(
            Mathf.Clamp(bobberHomePosition.x + pullOffset.x, waterBoundsX.x + 1f, waterBoundsX.y - 1f),
            waterLevel,
            Mathf.Clamp(bobberHomePosition.z + pullOffset.z, waterBoundsZ.x + 1f, waterBoundsZ.y - 1f));
        bobberPullVelocity = Vector3.zero;
        TriggerRodPull(26f, 0.32f);
        comboCompletedRevision++;
        if (bobber != null && fishingVfx != null) fishingVfx.PlayHookSet(bobber.position, perfectHookCombo);
        Debug.Log(perfectHookCombo
            ? $"완벽한 챔질 콤보. 릴 진행도 +{perfectHookProgressBonus:P0} 보너스."
            : "챔질 콤보 성공. WASD 릴링 콤보를 시작하세요.", this);
    }

    private static float RewardSpawnWeight(FishReward reward)
    {
        float weight;
        if (reward.spawnWeight > 0f && !float.IsNaN(reward.spawnWeight) && !float.IsInfinity(reward.spawnWeight))
            weight = reward.spawnWeight;
        else
            weight = DeepBlueFishDetails.SpawnWeight(reward.icon);

        // 처음 만나는 어종은 발견 보정을 받아 전체 도감 수집이 지나치게 길어지지 않습니다.
        if (reward.icon != null && DeepBlueProfile.CatchCount(reward.icon) == 0)
            weight *= DeepBlueFishDetails.UndiscoveredSpawnMultiplier;
        return weight;
    }

    private void ResetFishing()
    {
        StopAllCoroutines();
        castChargeSeconds = 0f;
        reelProgress = 0f;
        lineTension = 0f;
        hasBobberPosition = false;
        hasCurrentFishReward = false;
        fishWeightKg = 0f;
        firstDiscovery = false;
        newWeightRecord = false;
        completedGoal = string.Empty;
        completedDailyRequest = false;
        effortSeconds = 0f;
        fishEffort = FishEffort.Calm;
        reelKeyWindowSeconds = ReelComboWindowSeconds;
        hookComboWindowSeconds = 0f;
        reelComboLength = 0;
        reelComboStep = 0;
        reelComboErrorUntil = 0f;
        perfectHookCombo = false;
        castAnimationProgress = 0f;
        castMotionStrength = 0f;
        resultMessage = string.Empty;
        state = FishingState.Ready;

        if (bobber != null)
        {
            bobber.gameObject.SetActive(false);
        }

        if (fishingLine != null)
        {
            fishingLine.enabled = false;
        }

        if (fishShowcase != null) fishShowcase.Hide();
    }

    private string GetPrompt()
    {
        switch (state)
        {
            case FishingState.Ready:
                return "마우스 왼쪽 버튼을 누른 채 힘을 모으고 놓아 던지세요.";
            case FishingState.Charging:
                return "버튼을 놓으면 찌를 던집니다.";
            case FishingState.Casting:
                return "찌를 던지는 중입니다.";
            case FishingState.WaitingForBite:
                return "찌를 던졌습니다. 입질을 기다리세요.";
            case FishingState.Bite:
                return "입질! 마우스를 표시된 방향으로 돌려 챔질하세요.";
            case FishingState.Reeling:
                return FightHint;
            case FishingState.Caught:
                return "물고기를 낚았습니다! 왼쪽 버튼으로 다시 시작하세요.";
            case FishingState.Failed:
                return "낚시에 실패했습니다. 왼쪽 버튼으로 다시 시작하세요.";
            default:
                return "낚시를 준비하고 있습니다.";
        }
    }

    private void UpdateFishingLine()
    {
        if (fishingLine == null || rodTip == null || bobber == null || !fishingLine.enabled || !bobber.gameObject.activeSelf)
        {
            return;
        }

        if (fishingLine.positionCount != FishingLinePointCount)
        {
            fishingLine.positionCount = FishingLinePointCount;
        }

        Vector3 start = rodTip.position;
        Vector3 end = bobber.position;
        float distance = Vector3.Distance(start, end);
        float tension = state == FishingState.Reeling ? Mathf.Clamp01(lineTension) : 0f;
        float sag = state == FishingState.Casting
            ? 0.08f
            : Mathf.Clamp(distance * 0.035f, 0.04f, 0.7f);
        if (state == FishingState.Reeling)
        {
            float pull = IsFishSurging ? Mathf.Max(tension, 0.9f) : tension;
            sag *= Mathf.Lerp(0.78f, 0.015f, Mathf.SmoothStep(0f, 1f, pull));
        }

        Color looseLineColor = new Color(0.64f, 0.9f, 0.88f, 0.82f);
        Color cautionLineColor = new Color(1f, 0.76f, 0.3f, 0.96f);
        Color dangerLineColor = new Color(1f, 0.28f, 0.2f, 1f);
        Color lineColor = tension < TensionCautionThreshold
            ? Color.Lerp(looseLineColor, cautionLineColor, tension / TensionCautionThreshold)
            : Color.Lerp(cautionLineColor, dangerLineColor,
                Mathf.InverseLerp(TensionCautionThreshold, TensionDangerThreshold, tension));
        fishingLine.startColor = lineColor;
        fishingLine.endColor = Color.Lerp(lineColor, Color.white, 0.2f);
        float visiblePull = IsFishSurging ? Mathf.Max(tension, 0.65f) : tension;
        fishingLine.startWidth = Mathf.Lerp(0.012f, 0.023f, visiblePull);
        fishingLine.endWidth = Mathf.Lerp(0.009f, 0.019f, visiblePull);

        Vector3 lineSide = Vector3.Cross(end - start, Vector3.up).normalized;
        if (lineSide.sqrMagnitude < 0.001f)
            lineSide = viewCamera != null ? viewCamera.right : Vector3.right;
        float vibration = state == FishingState.Reeling
            ? visiblePull * visiblePull * (IsFishSurging ? 0.045f : 0.018f)
            : 0f;
        float vibrationFrequency = Mathf.Lerp(15f, 42f, tension);

        for (int i = 0; i < FishingLinePointCount; i++)
        {
            float t = i / (float)(FishingLinePointCount - 1);
            Vector3 point = Vector3.Lerp(start, end, t);
            point.y -= sag * 4f * t * (1f - t);
            point += lineSide * (Mathf.Sin(Time.time * vibrationFrequency + t * 7f)
                * vibration * Mathf.Sin(t * Mathf.PI));
            fishingLine.SetPosition(i, point);
        }
    }

    private void UpdateRodMotion()
    {
        if (rodRoot == null) return;

        float pitchOffset = 0f;
        Vector3 positionOffset = Vector3.zero;
        bool animatePose = false;

        if (state == FishingState.Charging)
        {
            float charge = Mathf.Clamp01(CastChargeNormalized);
            float preparation = Mathf.Lerp(0.5f, 1f, charge);
            pitchOffset = -RodChargeBackAngle * preparation;
            positionOffset = new Vector3(-0.025f, -0.035f, -0.13f) * preparation;
            animatePose = true;
        }
        else if (state == FishingState.Casting)
        {
            GetCastRodPose(castAnimationProgress, castMotionStrength, out pitchOffset, out positionOffset);
            animatePose = true;
        }
        else if (state == FishingState.Reeling && rodPullPulseDuration > 0f)
        {
            float elapsed = Time.unscaledTime - rodPullPulseStartedAt;
            float progress = Mathf.Clamp01(elapsed / rodPullPulseDuration);
            float pulse = Mathf.Sin(progress * Mathf.PI);
            if (progress < 1f)
            {
                pitchOffset = rodPullPulseAngle * pulse;
                positionOffset = new Vector3(-0.012f, 0.018f, -0.055f) * pulse;
                animatePose = true;
            }
            else
            {
                rodPullPulseDuration = 0f;
            }
        }

        if (!animatePose)
        {
            float settle = 1f - Mathf.Exp(-14f * Time.deltaTime);
            rodRoot.localPosition = Vector3.Lerp(rodRoot.localPosition, rodRootBasePosition, settle);
            rodRoot.localRotation = Quaternion.Slerp(rodRoot.localRotation, rodRootBaseRotation, settle);
            return;
        }

        Vector3 baseEuler = rodRootBaseRotation.eulerAngles;
        rodRoot.localPosition = rodRootBasePosition + positionOffset;
        rodRoot.localRotation = Quaternion.Euler(baseEuler.x + pitchOffset, baseEuler.y, baseEuler.z);
    }

    private static void GetCastRodPose(float progress, float strength, out float pitchOffset, out Vector3 positionOffset)
    {
        float power = Mathf.Clamp01(strength);
        float chargedBack = -RodChargeBackAngle * power;
        float deepBack = -(RodChargeBackAngle + RodExtraBackSwingAngle) * power;
        float forward = RodForwardSwingAngle * power;
        float followThrough = RodFollowThroughAngle * power;

        Vector3 chargedPosition = new Vector3(-0.025f, -0.035f, -0.13f) * power;
        Vector3 deepPosition = new Vector3(-0.04f, -0.055f, -0.19f) * power;
        Vector3 forwardPosition = new Vector3(0.015f, 0.035f, 0.11f) * power;
        Vector3 followPosition = new Vector3(0.012f, 0.02f, 0.055f) * power;

        if (progress < 0.15f)
        {
            float t = Mathf.SmoothStep(0f, 1f, progress / 0.15f);
            pitchOffset = Mathf.Lerp(chargedBack, deepBack, t);
            positionOffset = Vector3.Lerp(chargedPosition, deepPosition, t);
        }
        else if (progress < 0.52f)
        {
            float t = Mathf.SmoothStep(0f, 1f, (progress - 0.15f) / 0.37f);
            pitchOffset = Mathf.Lerp(deepBack, forward, t);
            positionOffset = Vector3.Lerp(deepPosition, forwardPosition, t);
        }
        else if (progress < 0.7f)
        {
            float t = Mathf.SmoothStep(0f, 1f, (progress - 0.52f) / 0.18f);
            pitchOffset = Mathf.Lerp(forward, followThrough, t);
            positionOffset = Vector3.Lerp(forwardPosition, followPosition, t);
        }
        else
        {
            float t = Mathf.SmoothStep(0f, 1f, (progress - 0.7f) / 0.3f);
            pitchOffset = Mathf.Lerp(followThrough, 0f, t);
            positionOffset = Vector3.Lerp(followPosition, Vector3.zero, t);
        }
    }

    private void UpdateBobberMotion()
    {
        if (!hasBobberPosition || bobber == null || !bobber.gameObject.activeSelf)
        {
            return;
        }

        if (state == FishingState.Reeling)
        {
            Vector3 target = Vector3.Lerp(reelBobberStartPosition, reelBobberEndPosition, Mathf.Clamp01(reelProgress));
            bobberHomePosition = Vector3.SmoothDamp(bobberHomePosition, target, ref bobberPullVelocity, 0.32f);
        }

        bool fishBiting = state == FishingState.Bite;
        bool fishSurging = state == FishingState.Reeling && fishEffort == FishEffort.Surge;
        float bobFrequency = fishBiting ? 18f : fishSurging ? 8f : 2.5f;
        float bobAmplitude = fishBiting ? 0.16f : fishSurging ? 0.095f : 0.035f;
        float bob = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        Vector3 struggleOffset = Vector3.zero;
        if (fishSurging && viewCamera != null)
        {
            Vector3 sideways = Vector3.ProjectOnPlane(viewCamera.right, Vector3.up).normalized;
            float pull = Mathf.Lerp(0.14f, 0.32f, Mathf.Clamp01(lineTension));
            struggleOffset = sideways * (Mathf.Sin(Time.time * 6f) * pull);
        }
        bobber.position = bobberHomePosition + Vector3.up * bob + struggleOffset;
    }

    private void TriggerRodPull(float angle, float duration)
    {
        rodPullPulseStartedAt = Time.unscaledTime;
        rodPullPulseDuration = duration;
        rodPullPulseAngle = angle;
    }

}

