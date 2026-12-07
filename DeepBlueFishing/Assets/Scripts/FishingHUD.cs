using UnityEngine;

/// <summary>
/// 화면 안내를 Canvas 기반 uGUI로 표시합니다.
/// 낚시 규칙은 FishingGameController, 익사 규칙은 DrowningController가 담당합니다.
/// </summary>
public class FishingHUD : MonoBehaviour
{
    [SerializeField] private FishingGameController fishingController;
    [SerializeField] private DrowningController drowningController;
    [SerializeField, Range(0f, 1f)] private float feedbackVolume = 0.28f;

    private static readonly Color PanelColor = new Color(0.015f, 0.075f, 0.10f, 0.92f);
    private static readonly Color PanelEdgeColor = new Color(0.18f, 0.55f, 0.60f, 0.92f);
    private static readonly Color AccentColor = new Color(0.28f, 0.88f, 0.88f, 1f);
    private static readonly Color GoldColor = new Color(1f, 0.78f, 0.30f, 1f);
    private static readonly Color DangerColor = new Color(1f, 0.34f, 0.27f, 1f);

    private GameObject mainPanel;
    private GameObject chargeGroup;
    private GameObject reelGroup;
    private GameObject comboPanel;
    private GameObject feedbackPanel;
    private GameObject resultPanel;
    private GameObject drowningPanel;
    private GameObject deathOverlay;
    private UnityEngine.UI.Image underwaterOverlay;
    private GameObject crosshair;
    private GameObject collectionPanel;
    private GameObject weatherPanel;
    private UnityEngine.UI.Image comboBackground;
    private UnityEngine.UI.Image comboAccent;
    private UnityEngine.UI.Image comboTimerFill;
    private RectTransform comboPanelRect;
    private readonly UnityEngine.UI.Image[] comboSlotRules = new UnityEngine.UI.Image[5];
    private const float ComboSuccessDuration = 0.65f;
    private UnityEngine.UI.Text comboTitleText;
    private UnityEngine.UI.Text comboStatusText;
    private UnityEngine.UI.Text comboInstructionText;
    private const float RippleDuration = 0.42f;
    private readonly UnityEngine.UI.RawImage[] keyRipples = new UnityEngine.UI.RawImage[5];
    private readonly float[] rippleEnds = new float[5];
    private int seenKeyHit;
    private readonly UnityEngine.UI.Image[] comboSlotImages = new UnityEngine.UI.Image[5];
    private readonly UnityEngine.UI.Text[] comboSlotTexts = new UnityEngine.UI.Text[5];
    private readonly RectTransform[] comboSlotRects = new RectTransform[5];
    private UnityEngine.CanvasGroup comboCanvasGroup;
    private UnityEngine.UI.Text collectionText;
    private UnityEngine.UI.Image collectionFill;
    private UnityEngine.UI.Image weatherBackground;
    private UnityEngine.UI.Image weatherAccent;
    private UnityEngine.UI.Text weatherText;
    private FishingWeatherController weatherController;
    private string lastWeatherLabel;
    private float weatherPulseUntil;
    private string lastRenderedComboStage;
    private int lastRenderedComboStep = -1;
    private int pulseCompletedComboSlot = -1;
    private float comboStepPulseUntil;
    private bool wasComboErrorInPanel;
    private float comboErrorPulseUntil;
    private Vector2 comboPanelHomePosition;
    private int collectionRevision = -1;
    private UnityEngine.UI.Text dailyRequestTitleText;
    private UnityEngine.UI.Text dailyRequestText;
    private UnityEngine.UI.Image dailyRequestFill;
    private string dailyRequestDateSeen;
    private UnityEngine.UI.Text retryText;
    private UnityEngine.UI.Text effortText;

    private UnityEngine.UI.Text promptText;
    private UnityEngine.UI.Text feedbackText;
    private UnityEngine.UI.Text resultTitleText;
    private UnityEngine.UI.Text resultMessageText;
    private UnityEngine.UI.Text resultWeightText;
    private UnityEngine.UI.Text mouseTurnSymbol;
    private UnityEngine.UI.RawImage resultRecordGlow;
    private float resultRevealStartedAt;
    private UnityEngine.UI.Text fishNameText;
    private UnityEngine.UI.Text drowningText;

    private UnityEngine.UI.Image castFill;
    private UnityEngine.UI.Image reelFill;
    private UnityEngine.UI.Image tensionFill;
    private UnityEngine.UI.Image feedbackBackground;
    private UnityEngine.UI.Image feedbackAccent;
    private UnityEngine.UI.Image resultFishIcon;
    private UnityEngine.CanvasGroup feedbackCanvasGroup;
    private Font koreanFont;
    private Canvas hudCanvas;
    private AudioSource feedbackAudioSource;
    private AudioClip castClip;
    private AudioClip splashClip;
    private AudioClip catchSplashClip;
    private AudioClip reelClip;
    private AudioClip lineSnapClip;
    private AudioClip tensionWarningClip;
    private AudioClip biteClip;
    private AudioClip hookClip;
    private AudioClip successClip;
    private AudioClip failureClip;
    private AudioClip comboStepClip;
    private float feedbackUntil;
    private bool wasCharging;
    private bool wasWaitingForBite;
    private bool wasBiteActive;
    private bool wasReeling;
    private bool wasShowingResult;
    private bool wasComboInputError;
    private bool hasPlayedTensionWarningThisFight;
    private int seenComboStep;
    private int seenComboCompletedRevision;
    private int nextSplashVariant;
    private float comboSuccessUntil;

    private void Awake()
    {
        BindControllers();
        BuildCanvas();
    }

    private void Start()
    {
        BindControllers();
        RefreshHud();
    }

    private void Update()
    {
        if (hudCanvas != null) hudCanvas.enabled = !DeepBlueMenus.IsMenuOpen;
        if (DeepBlueMenus.IsMenuOpen) return;
        if (fishingController == null || drowningController == null)
        {
            BindControllers();
        }

        RefreshHud();
    }

    private void BindControllers()
    {
        if (fishingController == null)
        {
            fishingController = GetComponent<FishingGameController>();
        }

        if (drowningController == null)
        {
            drowningController = FindFirstObjectByType<DrowningController>();
        }
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject(
            "Deep Blue HUD Canvas",
            typeof(RectTransform),
            typeof(UnityEngine.Canvas),
            typeof(UnityEngine.UI.CanvasScaler),
            typeof(UnityEngine.UI.GraphicRaycaster));
        // Screen-space canvases must be scene roots. Parenting this canvas to
        // Fishing Systems gives it a 100x100 rect, pushing the HUD off-screen.

        UnityEngine.Canvas canvas = canvasObject.GetComponent<UnityEngine.Canvas>();
        hudCanvas = canvas;
        canvas.enabled = !DeepBlueMenus.IsMenuOpen;
        canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        UnityEngine.UI.CanvasScaler scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        // The default Windows build opens at 1280x720, so keep the authored text
        // sizes readable at the project's standard resolution.
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        koreanFont = Resources.Load<Font>("DeepBlueFonts/Jua-Regular");

        BuildAudioFeedback();
        BuildFishingPanel(canvasObject.transform);
        BuildCollectionPanel(canvasObject.transform);
        BuildWeatherIndicator(canvasObject.transform);
        BuildCrosshair(canvasObject.transform);
        BuildComboPrompt(canvasObject.transform);
        BuildFeedbackBanner(canvasObject.transform);
        BuildResultPanel(canvasObject.transform);
        underwaterOverlay = CreateImage("Underwater Darkness", canvasObject.transform, Color.clear,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        underwaterOverlay.gameObject.SetActive(false);
        BuildDrowningPanel(canvasObject.transform);
        BuildDeathOverlay(canvasObject.transform);
    }

    private void BuildFishingPanel(Transform parent)
    {
        mainPanel = CreatePanel("Fishing Status Panel", parent, PanelColor,
            Vector2.zero, Vector2.zero, new Vector2(24f, 24f), new Vector2(500f, 232f));
        CreateImage("Panel Accent", mainPanel.transform, PanelEdgeColor, Vector2.zero, new Vector2(4f, 232f));

        AddText("Title", mainPanel.transform, "DEEP BLUE  ·  낚시", 22, FontStyle.Bold,
            new Color(0.68f, 0.95f, 0.96f, 1f), TextAnchor.MiddleLeft,
            new Vector2(18f, -16f), new Vector2(464f, 36f));

        promptText = AddText("Fishing Prompt", mainPanel.transform, "마우스 왼쪽 버튼을 눌렀다 놓아 던지기", 18, FontStyle.Normal,
            Color.white, TextAnchor.MiddleLeft, new Vector2(18f, -54f), new Vector2(464f, 48f));

        chargeGroup = CreateRectObject("Cast Charge Group", mainPanel.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -112f), new Vector2(464f, 64f));
        AddText("Cast Label", chargeGroup.transform, "캐스팅 힘", 14, FontStyle.Bold, AccentColor,
            TextAnchor.MiddleLeft, Vector2.zero, new Vector2(464f, 22f));
        castFill = CreateProgressBar("Cast Charge Bar", chargeGroup.transform, new Vector2(0f, -31f), new Vector2(464f, 14f), AccentColor);

        reelGroup = CreateRectObject("Reeling Group", mainPanel.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -112f), new Vector2(464f, 76f));
        AddText("Reel Label", reelGroup.transform, "릴 진행", 14, FontStyle.Bold, AccentColor,
            TextAnchor.MiddleLeft, Vector2.zero, new Vector2(86f, 22f));
        reelFill = CreateProgressBar("Reel Progress Bar", reelGroup.transform, new Vector2(92f, -4f), new Vector2(372f, 14f), AccentColor);
        AddText("Tension Label", reelGroup.transform, "줄 장력", 14, FontStyle.Bold, GoldColor,
            TextAnchor.MiddleLeft, new Vector2(0f, -38f), new Vector2(86f, 22f));
        tensionFill = CreateProgressBar("Line Tension Bar", reelGroup.transform, new Vector2(92f, -42f), new Vector2(372f, 14f), GoldColor);
        effortText = AddText("Fish Effort", reelGroup.transform, "", 13, FontStyle.Bold, AccentColor,
            TextAnchor.MiddleLeft, new Vector2(0f, -64f), new Vector2(464f, 22f));

        AddText("Escape Hint", mainPanel.transform, "WASD 이동 · 마우스 시점 · ESC 메뉴 · TAB 도감", 14, FontStyle.Normal,
            new Color(0.72f, 0.82f, 0.84f, 1f), TextAnchor.MiddleLeft,
            new Vector2(18f, -204f), new Vector2(464f, 20f));
    }

    private void BuildCrosshair(Transform parent)
    {
        crosshair = CreateRectObject("Crosshair", parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
        AddText("Crosshair Mark", crosshair.transform, "+", 30, FontStyle.Normal,
            new Color(0.88f, 0.98f, 0.98f, 0.9f), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(38f, 38f));
    }

    private void BuildCollectionPanel(Transform parent)
    {
        collectionPanel = CreatePanel("Collection Goal", parent, PanelColor,
            Vector2.up, Vector2.up, new Vector2(24f, -84f), new Vector2(360f, 196f));
        AddText("Goal Heading", collectionPanel.transform, "호숫가 수집 노트", 14, FontStyle.Bold, GoldColor,
            TextAnchor.MiddleLeft, new Vector2(16f, -8f), new Vector2(328f, 24f));
        collectionText = AddText("Goal Summary", collectionPanel.transform, "", 16, FontStyle.Normal, Color.white,
            TextAnchor.MiddleLeft, new Vector2(16f, -34f), new Vector2(328f, 46f));
        collectionFill = CreateProgressBar("Goal Progress", collectionPanel.transform,
            new Vector2(16f, -86f), new Vector2(328f, 6f), AccentColor);
        CreateImage("Daily Request Divider", collectionPanel.transform,
            new Color(0.18f, 0.55f, 0.60f, 0.55f), new Vector2(16f, -99f), new Vector2(328f, 1f));
        dailyRequestTitleText = AddText("Daily Request Heading", collectionPanel.transform, "오늘의 의뢰", 14,
            FontStyle.Bold, GoldColor, TextAnchor.MiddleLeft, new Vector2(16f, -106f), new Vector2(328f, 24f));
        dailyRequestText = AddText("Daily Request Summary", collectionPanel.transform, "", 14,
            FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, new Vector2(16f, -132f), new Vector2(328f, 32f));
        dailyRequestFill = CreateProgressBar("Daily Request Progress", collectionPanel.transform,
            new Vector2(16f, -176f), new Vector2(328f, 6f), GoldColor);
    }

    private void BuildWeatherIndicator(Transform parent)
    {
        weatherPanel = CreatePanel("Fishing Area Weather", parent, PanelColor,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(324f, 48f));
        weatherBackground = weatherPanel.GetComponent<UnityEngine.UI.Image>();
        weatherAccent = CreateImage("Weather Accent", weatherPanel.transform, AccentColor,
            new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(4f, 48f));
        weatherText = AddText("Area Weather Label", weatherPanel.transform,
            "낚시터 날씨 확인 중", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
            new Vector2(16f, -2f), new Vector2(294f, 44f));
    }

    private void BuildComboPrompt(Transform parent)
    {
        comboPanel = CreatePanel("Fishing Combo Prompt", parent, PanelColor,
            new Vector2(0.74f, 0.24f), new Vector2(0.74f, 0.24f), Vector2.zero, new Vector2(580f, 194f));
        comboBackground = comboPanel.GetComponent<UnityEngine.UI.Image>();
        comboPanelRect = comboPanel.GetComponent<RectTransform>();
        comboPanelHomePosition = comboPanelRect.anchoredPosition;
        comboCanvasGroup = comboPanel.AddComponent<UnityEngine.CanvasGroup>();
        comboAccent = CreateImage("Combo Accent", comboPanel.transform, AccentColor,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(544f, 2f));

        comboTitleText = AddText("Combo Stage Title", comboPanel.transform, "입질! 챔질 콤보", 21, FontStyle.Bold,
            new Color(0.68f, 0.95f, 0.96f, 1f), TextAnchor.MiddleCenter,
            new Vector2(0f, 72f), new Vector2(540f, 30f), true);

        for (int i = 0; i < comboSlotImages.Length; i++)
        {
            UnityEngine.UI.Image slot = CreateImage("Combo Arrow Slot " + (i + 1), comboPanel.transform,
                new Color(0.045f, 0.13f, 0.16f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 13f), new Vector2(58f, 56f));
            comboSlotImages[i] = slot;
            comboSlotRules[i] = CreateImage("Arrow Status Rule", slot.transform, Color.clear,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 5f), new Vector2(38f, 2f));
            comboSlotRects[i] = slot.rectTransform;
            comboSlotTexts[i] = AddText("Combo Arrow " + (i + 1), slot.transform, "↑", 29, FontStyle.Bold,
                new Color(0.55f, 0.69f, 0.71f, 0.55f), TextAnchor.MiddleCenter,
                Vector2.zero, new Vector2(58f, 56f), true);
        }

        // These live behind the keys and outlast the switch to the mouse prompt.
        Texture2D ring = Resources.Load<Texture2D>("DeepBlueVFX/circle_03");
        for (int i = 0; i < keyRipples.Length; i++)
        {
            var obj = CreateRectObject("Key Splash " + i, comboPanel.transform, Vector2.one * 0.5f,
                Vector2.one * 0.5f, Vector2.zero, Vector2.one * 52f);
            obj.transform.SetSiblingIndex(1);
            keyRipples[i] = obj.AddComponent<UnityEngine.UI.RawImage>();
            keyRipples[i].texture = ring;
            keyRipples[i].raycastTarget = false;
            keyRipples[i].enabled = false;
        }

        mouseTurnSymbol = AddText("Mouse Turn Direction", comboPanel.transform, "", 32, FontStyle.Bold,
            AccentColor, TextAnchor.MiddleCenter, new Vector2(0f, 13f), new Vector2(380f, 56f), true);
        comboStatusText = AddText("Combo Status", comboPanel.transform, "입력 0/3", 15, FontStyle.Bold,
            Color.white, TextAnchor.MiddleCenter, new Vector2(0f, -34f), new Vector2(540f, 24f), true);
        comboInstructionText = AddText("Combo Instruction", comboPanel.transform, "표시된 WASD를 순서대로 입력하세요.", 14, FontStyle.Normal,
            new Color(0.72f, 0.84f, 0.86f, 1f), TextAnchor.MiddleCenter,
            new Vector2(0f, -61f), new Vector2(540f, 24f), true);

        UnityEngine.UI.Image timerTrack = CreateImage("Combo Timer Track", comboPanel.transform,
            new Color(0.04f, 0.13f, 0.15f, 1f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -85f), new Vector2(544f, 8f));
        comboTimerFill = CreateImage("Combo Timer Fill", timerTrack.transform, GoldColor,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        comboTimerFill.rectTransform.offsetMin = Vector2.zero;
        comboTimerFill.rectTransform.offsetMax = Vector2.zero;
        comboPanel.SetActive(false);
    }

    private void BuildFeedbackBanner(Transform parent)
    {
        feedbackPanel = CreatePanel("Fishing Event Feedback", parent, PanelColor,
            new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(660f, 76f));
        feedbackBackground = feedbackPanel.GetComponent<UnityEngine.UI.Image>();
        feedbackCanvasGroup = feedbackPanel.AddComponent<UnityEngine.CanvasGroup>();
        feedbackAccent = CreateImage("Feedback Accent", feedbackPanel.transform, AccentColor,
            new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(5f, 76f));
        feedbackText = AddText("Feedback Message", feedbackPanel.transform, string.Empty, 23, FontStyle.Bold,
            Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(620f, 68f), true);
        feedbackPanel.SetActive(false);
    }

    private void BuildResultPanel(Transform parent)
    {
        resultPanel = CreatePanel("Fishing Result Panel", parent, PanelColor,
            new Vector2(0.70f, 0.5f), new Vector2(0.70f, 0.5f), Vector2.zero, new Vector2(600f, 316f));

        resultTitleText = AddText("Result Title", resultPanel.transform, "낚시 결과", 25, FontStyle.Bold,
            new Color(0.68f, 0.95f, 0.96f, 1f), TextAnchor.MiddleLeft,
            new Vector2(24f, -16f), new Vector2(572f, 38f));

        GameObject glowObject = CreateRectObject("Catch Reveal Glow", resultPanel.transform,
            Vector2.up, Vector2.up, new Vector2(24f, -68f), new Vector2(158f, 142f));
        resultRecordGlow = glowObject.AddComponent<UnityEngine.UI.RawImage>();
        resultRecordGlow.texture = Resources.Load<Texture2D>("DeepBlueVFX/circle_05");
        resultRecordGlow.raycastTarget = false;

        resultFishIcon = CreateImage("Caught Fish Icon", resultPanel.transform, Color.white,
            new Vector2(24f, -68f), new Vector2(158f, 142f));
        resultFishIcon.preserveAspect = true;

        fishNameText = AddText("Fish Name", resultPanel.transform, string.Empty, 24, FontStyle.Bold,
            GoldColor, TextAnchor.MiddleLeft, new Vector2(202f, -66f), new Vector2(374f, 36f));
        resultWeightText = AddText("Catch Weight", resultPanel.transform, string.Empty, 32, FontStyle.Bold,
            Color.white, TextAnchor.MiddleLeft, new Vector2(202f, -104f), new Vector2(374f, 44f));
        resultMessageText = AddText("Result Message", resultPanel.transform, string.Empty, 16, FontStyle.Normal,
            Color.white, TextAnchor.UpperLeft, new Vector2(202f, -132f), new Vector2(390f, 112f));
        retryText = AddText("Retry Hint", resultPanel.transform, "ESC 상점에서 판매 · 왼쪽 버튼 다시 낚시", 15, FontStyle.Normal,
            new Color(0.76f, 0.87f, 0.88f, 1f), TextAnchor.MiddleLeft,
            new Vector2(24f, -270f), new Vector2(572f, 28f));
    }

    private void BuildDrowningPanel(Transform parent)
    {
        drowningPanel = CreatePanel("Drowning Timer Panel", parent, PanelColor,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(300f, 78f));
        drowningText = AddText("Drowning Timer Text", drowningPanel.transform, "익사까지 10.0초", 20, FontStyle.Bold,
            DangerColor, TextAnchor.MiddleCenter, new Vector2(12f, -8f), new Vector2(276f, 62f));
    }

    private void BuildDeathOverlay(Transform parent)
    {
        deathOverlay = CreateImage("Drowned Screen Overlay", parent, new Color(0.005f, 0.025f, 0.04f, 0.84f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
        AddText("Drowned Title", deathOverlay.transform, "익사했습니다", 42, FontStyle.Bold,
            new Color(1f, 0.83f, 0.78f, 1f), TextAnchor.MiddleCenter,
            new Vector2(0f, 34f), new Vector2(760f, 82f), true);
        AddText("Drowned Message", deathOverlay.transform, "물에서 벗어나지 못해 낚시가 종료되었습니다.", 19, FontStyle.Normal,
            Color.white, TextAnchor.MiddleCenter,
            new Vector2(0f, -28f), new Vector2(760f, 46f), true);
        deathOverlay.SetActive(false);
    }

    private void RefreshHud()
    {
        if (mainPanel == null)
        {
            return;
        }

        bool dead = drowningController != null && drowningController.IsDead;
        bool inWater = drowningController != null && drowningController.IsInWater;
        bool hasResult = fishingController != null && fishingController.IsResultVisible;
        RefreshWeatherIndicator(dead);
        // The result card already explains the outcome and how to try again.
        mainPanel.SetActive(!dead && !hasResult);

        if (fishingController != null)
        {
            bool charging = fishingController.IsCharging;
            bool waitingForBite = fishingController.IsWaitingForBite;
            bool biteActive = fishingController.IsBiteActive;
            bool reeling = fishingController.IsReeling;
            bool showingResult = fishingController.IsResultVisible;

            if (wasCharging && !charging && !waitingForBite && !biteActive && !reeling && !showingResult)
            {
                PlayFeedbackSound(castClip, 0.8f);
            }

            if (waitingForBite && !wasWaitingForBite)
            {
                ShowFeedback($"{fishingController.LandingZone} · 착수 거리 {fishingController.LandingDistance:0.0}m", AccentColor, 1.8f);
                PlayWaterSplash(0.72f);
            }

            if (reeling && !wasReeling)
            {
                string hookFeedback = fishingController.IsPerfectHookCombo
                    ? $"완벽한 챔질! 릴 진행 +{fishingController.PerfectHookProgressBonus:P0} · WASD 콤보로 감으세요."
                    : "챔질 성공! WASD 콤보를 이어 입력하세요.";
                ShowFeedback(hookFeedback, AccentColor, 2.0f);
                PlayFeedbackSound(hookClip, 0.8f);
                comboPanel.transform.localScale = Vector3.one * 0.88f;
                seenComboCompletedRevision = fishingController.ComboCompletedRevision;
                comboSuccessUntil = Time.unscaledTime + ComboSuccessDuration;
                seenComboStep = 0;
                hasPlayedTensionWarningThisFight = false;
            }

            if (showingResult && !wasShowingResult)
            {
                resultRevealStartedAt = Time.unscaledTime;
                string resultFeedback = fishingController.DidCatchFish
                    ? fishingController.CompletedDailyRequest ? "오늘의 의뢰 완료! 보상을 받았어요."
                    : !string.IsNullOrEmpty(fishingController.CompletedGoal) ? "수집 목표 달성! 다음 목표에 도전해 보세요."
                        : fishingController.IsFirstDiscovery ? "도감에 새로운 물고기를 기록했어요!"
                        : fishingController.IsNewWeightRecord ? "이 어종의 무게 기록을 새로 세웠어요!" : "낚시 성공! 결과를 확인하세요."
                    : "낚시에 실패했습니다.";
                ShowFeedback(resultFeedback, fishingController.DidCatchFish ? GoldColor : DangerColor, 2.2f);
                if (fishingController.DidCatchFish)
                {
                    PlayFeedbackSound(successClip, 0.8f);
                    PlayFeedbackSound(catchSplashClip, 0.55f);
                }
                else if (fishingController.ResultMessage.Contains("끊어졌습니다"))
                {
                    PlayFeedbackSound(lineSnapClip, 0.85f);
                }
                else
                {
                    PlayFeedbackSound(failureClip, 0.7f);
                }
            }

            if (biteActive && !wasBiteActive)
            {
                comboPanel.transform.localScale = Vector3.one * 0.88f;
                PlayFeedbackSound(biteClip, 0.8f);
            }

            if (fishingController.ComboCompletedRevision != seenComboCompletedRevision)
            {
                seenComboCompletedRevision = fishingController.ComboCompletedRevision;
                comboSuccessUntil = Time.unscaledTime + ComboSuccessDuration;
                if (reeling)
                {
                    PlayFeedbackSound(reelClip, 0.58f);
                }
            }

            if (reeling && fishingController.IsLineTensionDanger && !hasPlayedTensionWarningThisFight)
            {
                PlayFeedbackSound(tensionWarningClip, 0.7f);
                hasPlayedTensionWarningThisFight = true;
            }

            if (fishingController.IsComboActive)
            {
                int comboStep = fishingController.ActiveComboStep;
                if (comboStep > seenComboStep && comboStep > 0)
                {
                    PlayFeedbackSound(comboStepClip, 0.38f);
                }
                seenComboStep = comboStep;

                bool inputError = fishingController.IsComboInputError;
                if (inputError && !wasComboInputError)
                {
                    PlayFeedbackSound(failureClip, 0.45f);
                }
                wasComboInputError = inputError;
            }
            else
            {
                seenComboStep = 0;
                wasComboInputError = false;
                hasPlayedTensionWarningThisFight = false;
            }

            wasCharging = charging;
            wasWaitingForBite = waitingForBite;
            wasBiteActive = biteActive;
            wasReeling = reeling;
            wasShowingResult = showingResult;

            promptText.text = fishingController.PromptText;

            chargeGroup.SetActive(fishingController.IsCharging && !dead);
            SetProgress(castFill, fishingController.CastChargeNormalized);

            reelGroup.SetActive(fishingController.IsReeling && !dead);
            SetProgress(reelFill, fishingController.ReelProgress);
            SetProgress(tensionFill, fishingController.LineTension);
            tensionFill.color = fishingController.IsLineTensionDanger ? DangerColor
                : fishingController.IsLineTensionElevated ? GoldColor : AccentColor;
            effortText.text = fishingController.IsSurgeWarning ? "저항 예고  ·  곧 힘이 강해집니다"
                : fishingController.IsFishSurging ? "강한 저항  ·  쉬어 갈 타이밍"
                : fishingController.IsMouseTurnActive ? "안정  ·  마우스로 릴 감기" : "안정  ·  WASD 콤보 입력";
            effortText.color = fishingController.IsFishSurging ? DangerColor : fishingController.IsSurgeWarning ? GoldColor : AccentColor;

            RefreshComboPanel(dead);

            resultPanel.SetActive(fishingController.IsResultVisible && !dead);
            resultTitleText.text = fishingController.ResultTitle;
            resultMessageText.text = fishingController.ResultMessage;
            resultMessageText.rectTransform.anchoredPosition = fishingController.DidCatchFish
                ? new Vector2(202f, -153f) : new Vector2(24f, -90f);
            resultMessageText.rectTransform.sizeDelta = fishingController.DidCatchFish
                ? new Vector2(390f, 112f) : new Vector2(572f, 140f);
            retryText.text = fishingController.CanDismissResult ? "ESC 상점에서 판매 · 왼쪽 버튼 다시 낚시" : "낚시 결과를 확인하세요…";
            fishNameText.text = fishingController.DidCatchFish ? fishingController.ResultFishName : string.Empty;
            resultFishIcon.sprite = fishingController.DidCatchFish ? fishingController.ResultFishIcon : null;
            resultFishIcon.enabled = fishingController.DidCatchFish && resultFishIcon.sprite != null;
            bool caught = fishingController.DidCatchFish;
            bool record = fishingController.IsNewWeightRecord;
            float reveal = Mathf.Clamp01((Time.unscaledTime - resultRevealStartedAt) / 0.45f);
            resultWeightText.gameObject.SetActive(caught);
            if (caught)
            {
                float weight = fishingController.ResultWeightKg * Mathf.SmoothStep(0f, 1f, reveal);
                resultWeightText.text = DeepBlueFishDetails.FormatWeight(weight, fishingController.ResultFishIcon) + " kg";
                resultWeightText.color = record ? GoldColor : Color.white;
            }
            resultRecordGlow.enabled = caught && resultRecordGlow.texture != null;
            Color glow = record ? GoldColor : AccentColor;
            glow.a = Mathf.Lerp(0.58f, 0.2f, reveal);
            resultRecordGlow.color = glow;
        }

        float darkness = inWater && !dead ? drowningController.UnderwaterDarkness : 0f;
        underwaterOverlay.gameObject.SetActive(darkness > 0f);
        underwaterOverlay.color = new Color(0f, 0f, 0f, darkness);
        drowningPanel.SetActive(inWater && !dead);
        if (inWater && !dead)
        {
            drowningText.text = $"익사까지 {drowningController.SecondsRemaining:0.0}초\nSpace 길게 · 수면으로";
        }

        crosshair.SetActive(!dead && !hasResult);
        deathOverlay.SetActive(dead);

        bool showFeedback = !dead && Time.unscaledTime < feedbackUntil;
        collectionPanel.SetActive(!dead && !inWater && !hasResult && !showFeedback && fishingController != null
            && !fishingController.IsReeling && !fishingController.IsBiteActive);
        if (fishingController != null)
        {
            DeepBlueFishingRequest.Snapshot request = DeepBlueFishingRequest.Read();
            if (collectionRevision != DeepBlueProfile.CatchRevision || dailyRequestDateSeen != request.Date)
            {
                DeepBlueCollectionProgress goal = DeepBlueCollectionProgress.Read(fishingController);
                collectionText.text = goal.Summary;
                SetProgress(collectionFill, goal.Normalized);
                dailyRequestTitleText.text = request.IsComplete
                    ? "오늘의 의뢰 · 완료"
                    : $"오늘의 의뢰 · 보상 {request.RewardCredits} C";
                dailyRequestText.text = request.Summary;
                dailyRequestText.color = request.IsComplete ? GoldColor : Color.white;
                SetProgress(dailyRequestFill, request.Normalized);
                dailyRequestFill.color = request.IsComplete ? GoldColor : AccentColor;
                collectionRevision = DeepBlueProfile.CatchRevision;
                dailyRequestDateSeen = request.Date;
            }
        }
        feedbackPanel.SetActive(showFeedback);
        if (showFeedback)
        {
            feedbackCanvasGroup.alpha = Mathf.Clamp01((feedbackUntil - Time.unscaledTime) / 0.3f);
            feedbackPanel.transform.localScale = Vector3.Lerp(
                feedbackPanel.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 12f);
        }
    }

    private void RefreshWeatherIndicator(bool dead)
    {
        if (weatherPanel == null) return;
        if (weatherController == null)
        {
            weatherController = GetComponent<FishingWeatherController>();
            if (weatherController == null)
                weatherController = FindFirstObjectByType<FishingWeatherController>();
        }

        if (weatherController == null)
        {
            weatherPanel.SetActive(false);
            return;
        }

        weatherPanel.SetActive(!dead);
        if (dead) return;

        string label = weatherController.CurrentAreaName + "  ·  " + weatherController.CurrentWeatherName;
        if (label != lastWeatherLabel)
        {
            lastWeatherLabel = label;
            weatherPulseUntil = Time.unscaledTime + 0.72f;
        }

        weatherText.text = label;
        Color weatherColor = GetWeatherColor(weatherController.CurrentWeatherName);
        weatherAccent.color = weatherColor;
        float pulseProgress = Mathf.Clamp01((weatherPulseUntil - Time.unscaledTime) / 0.72f);
        float pulse = Mathf.Sin((1f - pulseProgress) * Mathf.PI) * 0.06f;
        weatherPanel.transform.localScale = Vector3.one * (1f + pulse);
        weatherBackground.color = Color.Lerp(PanelColor,
            new Color(weatherColor.r * 0.25f, weatherColor.g * 0.25f, weatherColor.b * 0.25f, 0.96f),
            pulseProgress * 0.45f);
    }

    private static Color GetWeatherColor(string weatherName)
    {
        switch (weatherName)
        {
            case "물안개": return new Color(0.7f, 0.9f, 1f, 1f);
            case "약한 비": return new Color(0.42f, 0.76f, 1f, 1f);
            case "해풍":
            case "강한 바람": return GoldColor;
            default: return AccentColor;
        }
    }

    private void RefreshComboPanel(bool dead)
    {
        bool active = fishingController != null && fishingController.IsComboActive && !dead;
        comboPanel.SetActive(active);
        if (!active)
        {
            lastRenderedComboStage = null;
            lastRenderedComboStep = -1;
            pulseCompletedComboSlot = -1;
            wasComboErrorInPanel = false;
            comboPanelRect.anchoredPosition = comboPanelHomePosition;
            return;
        }

        RefreshKeyRipples();
        bool hookStage = fishingController.IsBiteActive;
        bool inputError = fishingController.IsComboInputError || fishingController.IsMouseTurnPenaltyVisible;
        bool resisting = fishingController.IsFishSurging || fishingController.IsSurgeWarning;
        bool danger = fishingController.IsLineTensionDanger || fishingController.IsFishSurging;
        Color stageColor = inputError || danger ? DangerColor : resisting || hookStage ? GoldColor : AccentColor;
        string stageTitle = fishingController.ComboStageTitle;
        int length = fishingController.ActiveComboLength;
        int step = fishingController.ActiveComboStep;
        if (stageTitle != lastRenderedComboStage)
        {
            lastRenderedComboStage = stageTitle;
            lastRenderedComboStep = step;
            pulseCompletedComboSlot = -1;
        }
        else if (!inputError && step > lastRenderedComboStep)
        {
            pulseCompletedComboSlot = step - 1;
            comboStepPulseUntil = Time.unscaledTime + 0.28f;
        }
        else if (inputError || step < lastRenderedComboStep)
        {
            pulseCompletedComboSlot = -1;
        }
        lastRenderedComboStep = step;

        if (inputError && !wasComboErrorInPanel)
            comboErrorPulseUntil = Time.unscaledTime + 0.2f;
        wasComboErrorInPanel = inputError;

        comboCanvasGroup.alpha = 1f;
        comboPanel.transform.localScale = Vector3.Lerp(
            comboPanel.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 12f);
        comboBackground.color = inputError
            ? new Color(0.11f, 0.045f, 0.04f, 0.96f)
            : new Color(0.015f, 0.075f, 0.10f, 0.95f);
        comboAccent.color = stageColor;
        bool mouseTurn = fishingController.IsMouseTurnActive;
        mouseTurnSymbol.gameObject.SetActive(mouseTurn);
        if (mouseTurn)
        {
            mouseTurnSymbol.text = fishingController.IsClockwiseMouseTurn ? "↻  시계 방향" : "↺  반시계 방향";
            mouseTurnSymbol.color = Color.Lerp(AccentColor, GoldColor, fishingController.MouseTurnProgress);
        }
        comboTitleText.text = fishingController.IsMouseTurnPenaltyVisible
            ? $"반대 방향 · 제한 시간 −{FishingGameController.ComboMistakePenaltySeconds:0.#}초"
            : mouseTurn ? stageTitle
            : inputError ? $"오입력 · 제한 시간 −{FishingGameController.ComboMistakePenaltySeconds:0.#}초"
            : fishingController.IsLineTensionDanger ? "줄 장력 위험"
            : fishingController.IsFishSurging ? "물고기가 버팁니다"
            : fishingController.IsSurgeWarning ? "곧 강한 저항"
            : fishingController.ComboStageTitle;
        comboTitleText.color = stageColor;
        comboStatusText.text = fishingController.ComboStatusText;
        comboStatusText.color = inputError ? new Color(1f, 0.78f, 0.72f, 1f)
            : fishingController.IsLineTensionDanger ? DangerColor
            : fishingController.IsLineTensionElevated ? GoldColor : Color.white;
        comboInstructionText.text = inputError && !mouseTurn && !danger
            ? "빛나는 키부터 다시 입력하세요." : fishingController.ComboInstructionText;
        comboInstructionText.color = inputError || danger ? DangerColor : resisting ? GoldColor : new Color(0.72f, 0.84f, 0.86f, 1f);

        for (int i = 0; i < comboSlotImages.Length; i++)
        {
            bool visible = i < length;
            comboSlotImages[i].gameObject.SetActive(visible);
            if (!visible) continue;
            comboSlotRects[i].anchoredPosition = new Vector2((i - (length - 1) * 0.5f) * 76f, 13f);

            bool completed = i < step;
            bool current = i == step;
            bool freshStep = completed && i == pulseCompletedComboSlot && Time.unscaledTime < comboStepPulseUntil;
            float freshStepProgress = freshStep
                ? Mathf.Clamp01((comboStepPulseUntil - Time.unscaledTime) / 0.28f) : 0f;
            Color slotColor = completed ? new Color(0.08f, 0.30f, 0.27f, 1f)
                : current ? inputError ? new Color(0.34f, 0.10f, 0.08f, 1f)
                    : resisting ? new Color(0.30f, 0.22f, 0.09f, 1f) : new Color(0.08f, 0.29f, 0.31f, 1f)
                : new Color(0.045f, 0.13f, 0.16f, 1f);
            if (freshStep) slotColor = Color.Lerp(slotColor, GoldColor, freshStepProgress);
            Color outlineColor = freshStep ? GoldColor : stageColor;
            outlineColor.a = freshStep ? freshStepProgress : current ? 0.6f : 0f;
            comboSlotRules[i].color = outlineColor;
            comboSlotImages[i].color = slotColor;
            comboSlotTexts[i].text = completed ? "✓" : GetComboKeyLabel(fishingController.ActiveComboDirectionAt(i));
            comboSlotTexts[i].color = completed ? freshStep ? Color.white : AccentColor : current ? stageColor
                : new Color(0.70f, 0.81f, 0.82f, 0.82f);
            float pulse = current ? 1f + Mathf.Sin(Time.unscaledTime * 7f) * 0.035f : 1f;
            if (freshStep) pulse += 0.14f * freshStepProgress;
            comboSlotRects[i].localScale = Vector3.one * pulse;
        }

        float errorProgress = Mathf.Clamp01((comboErrorPulseUntil - Time.unscaledTime) / 0.2f);
        float shake = errorProgress > 0f
            ? Mathf.Sin((1f - errorProgress) * Mathf.PI * 8f) * 7f * errorProgress
            : 0f;
        comboPanelRect.anchoredPosition = comboPanelHomePosition + Vector2.right * shake;

        float remaining = fishingController.ComboTimeRemainingNormalized;
        SetProgress(comboTimerFill, remaining);
        comboTimerFill.color = remaining < 0.3f ? DangerColor : GoldColor;

        bool comboJustCompleted = Time.unscaledTime < comboSuccessUntil;
        if (comboJustCompleted && !mouseTurn && !inputError && !danger && !resisting)
        {
            float flash = Mathf.Clamp01((comboSuccessUntil - Time.unscaledTime) / ComboSuccessDuration);
            comboAccent.color = Color.Lerp(stageColor, GoldColor, flash);
            comboTitleText.text = "콤보 완성!";
            comboTitleText.color = Color.Lerp(comboTitleText.color, GoldColor, flash);
        }
    }

    private void RefreshKeyRipples()
    {
        if (seenKeyHit != fishingController.KeyHitRevision)
        {
            seenKeyHit = fishingController.KeyHitRevision;
            int slot = fishingController.LastKeyHitSlot;
            int count = fishingController.LastKeyHitLength;
            var ring = keyRipples[slot];
            ring.rectTransform.anchoredPosition = new Vector2((slot - (count - 1) * 0.5f) * 76f, 13f);
            ring.color = slot == count - 1 ? GoldColor : AccentColor;
            rippleEnds[slot] = Time.time + RippleDuration;
        }
        for (int i = 0; i < keyRipples.Length; i++)
        {
            var ring = keyRipples[i];
            float remaining = Mathf.Clamp01((rippleEnds[i] - Time.time) / RippleDuration);
            ring.enabled = remaining > 0f;
            if (!ring.enabled) continue;
            float size = Mathf.Lerp(2.45f, 1.25f, remaining * remaining);
            ring.rectTransform.localScale = new Vector3(size, size * 0.78f, 1f);
            var color = ring.color;
            color.a = remaining;
            ring.color = color;
        }
    }

    private static string GetComboKeyLabel(int direction)
    {
        switch (direction)
        {
            case 0: return "W";
            case 1: return "D";
            case 2: return "S";
            case 3: return "A";
            default: return "·";
        }
    }

    private void ShowFeedback(string message, Color accentColor, float duration)
    {
        feedbackText.text = message;
        feedbackText.color = Color.white;
        feedbackAccent.color = accentColor;
        feedbackBackground.color = PanelColor;
        feedbackUntil = Time.unscaledTime + duration;
        feedbackCanvasGroup.alpha = 1f;
        feedbackPanel.transform.localScale = Vector3.one * 0.92f;
        feedbackPanel.SetActive(true);
    }

    private void BuildAudioFeedback()
    {
        feedbackAudioSource = GetComponent<AudioSource>();
        if (feedbackAudioSource == null)
        {
            feedbackAudioSource = gameObject.AddComponent<AudioSource>();
        }

        feedbackAudioSource.playOnAwake = false;
        feedbackAudioSource.spatialBlend = 0f;
        feedbackAudioSource.volume = feedbackVolume;

        castClip = LoadFeedbackClip("Fishing/RodCast");
        reelClip = LoadFeedbackClip("Fishing/ReelWinding");
        lineSnapClip = LoadFeedbackClip("Fishing/LineSnap");
        tensionWarningClip = LoadFeedbackClip("Fishing/LineTensionSqueal");
        hookClip = LoadFeedbackClip("Fishing/ReelBailClick");
        splashClip = LoadFeedbackClip("Water/WaterSplash_01");
        catchSplashClip = LoadFeedbackClip("Water/WaterSplash_02");
        biteClip = LoadFeedbackClip("UI/BiteSignal");
        successClip = LoadFeedbackClip("UI/CatchSuccess");
        failureClip = LoadFeedbackClip("UI/ComboError");
        comboStepClip = LoadFeedbackClip("UI/ComboStep");
    }

    private static AudioClip LoadFeedbackClip(string relativePath)
    {
        AudioClip clip = Resources.Load<AudioClip>("DeepBlueAudio/SFX/" + relativePath);
        if (clip == null)
        {
            Debug.LogWarning("Deep Blue SFX is missing: " + relativePath);
        }
        return clip;
    }

    private void PlayFeedbackSound(AudioClip clip, float volumeScale = 1f)
    {
        if (feedbackAudioSource != null && clip != null)
        {
            feedbackAudioSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }
    }

    private void PlayWaterSplash(float volumeScale)
    {
        PlayFeedbackSound(splashClip, volumeScale);
    }

    private void OnDestroy()
    {
        if (feedbackAudioSource != null)
        {
            feedbackAudioSource.Stop();
        }

    }

    private static GameObject CreatePanel(string name, Transform parent, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        UnityEngine.UI.Image image = CreateImage(name, parent, color, anchorMin, anchorMax, position, size);
        image.raycastTarget = false;
        return image.gameObject;
    }

    private static GameObject CreateRectObject(string name, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        GameObject result = new GameObject(name, typeof(RectTransform));
        RectTransform rect = result.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = anchorMin == anchorMax ? anchorMin : new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return result;
    }

    private static UnityEngine.UI.Image CreateImage(string name, Transform parent, Color color,
        Vector2 position, Vector2 size)
    {
        return CreateImage(name, parent, color, new Vector2(0f, 1f), new Vector2(0f, 1f), position, size);
    }

    private static UnityEngine.UI.Image CreateImage(string name, Transform parent, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        GameObject imageObject = CreateRectObject(name, parent, anchorMin, anchorMax, position, size);
        UnityEngine.UI.Image image = imageObject.AddComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private UnityEngine.UI.Text AddText(string name, Transform parent, string value, int fontSize,
        FontStyle fontStyle, Color color, TextAnchor alignment, Vector2 position, Vector2 size, bool centered = false)
    {
        Vector2 anchor = centered ? new Vector2(0.5f, 0.5f) : new Vector2(0f, 1f);
        GameObject textObject = CreateRectObject(name, parent, anchor, anchor, position, size);
        UnityEngine.UI.Text text = textObject.AddComponent<UnityEngine.UI.Text>();
        text.font = koreanFont;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static UnityEngine.UI.Image CreateProgressBar(string name, Transform parent, Vector2 position,
        Vector2 size, Color fillColor)
    {
        UnityEngine.UI.Image background = CreateImage(name, parent, new Color(0.08f, 0.16f, 0.19f, 1f), position, size);
        UnityEngine.UI.Image fill = CreateImage("Fill", background.transform, fillColor,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;
        return fill;
    }

    private static void SetProgress(UnityEngine.UI.Image fill, float amount)
    {
        if (fill == null)
        {
            return;
        }

        float progress = Mathf.Clamp01(amount);
        RectTransform rect = fill.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(progress, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
