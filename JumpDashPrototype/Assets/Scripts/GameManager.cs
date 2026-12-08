using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI bestScoreText;
    public GameObject restartText;
    public GameObject gameOverPanel;

    private float score;
    private int bestScorePoints;
    private int lastDisplayedScore = -1;
    private TextMeshProUGUI gameOverScoreText;
    private TextMeshProUGUI gameOverBestText;
    private TextMeshProUGUI newRecordText;
    private TextMeshProUGUI leaderboardPromptText;
    private TextMeshProUGUI recordSaveStatusText;
    private TMP_Text gameOverTitle;
    private TextMeshProUGUI speedValueText;
    private TextMeshProUGUI powerupStatusText;
    private TextMeshProUGUI jumpStatusText;
    private Image jumpBar;
    private string jumpHudLabel;
    private TextMeshProUGUI flowHudText;
    private TextMeshProUGUI survivalTimeText;
    private TextMeshProUGUI nearMissToastText;
    private CanvasGroup nearMissToastGroup;
    private RectTransform nearMissToastRect;
    private int nearMissCombo;
    private int nearMissBonus;
    private int coinBonusPoints;
    private int pickupToastCoins;
    private bool showingPickup;
    private float nearMissComboRemaining;
    private float nearMissToastRemaining;
    private const int MaxNearMissCombo = 5;
    private const float NearMissComboWindow = 2.5f;
    private const float NearMissToastDuration = 0.9f;
    private TMP_InputField nicknameInput;
    private Button submitRecordButton;
    private Image restartGlow;
    private TMP_Text restartButtonLabel;
    private TMP_Text restartHint;
    private readonly Image[] leaderboardRowBackgrounds = new Image[ArcadeLeaderboard.MaxEntries];
    private readonly TextMeshProUGUI[] leaderboardRankTexts = new TextMeshProUGUI[ArcadeLeaderboard.MaxEntries];
    private readonly TextMeshProUGUI[] leaderboardNameTexts = new TextMeshProUGUI[ArcadeLeaderboard.MaxEntries];
    private readonly TextMeshProUGUI[] leaderboardScoreTexts = new TextMeshProUGUI[ArcadeLeaderboard.MaxEntries];
    private List<ArcadeLeaderboard.ScoreEntry> leaderboardEntries;
    private PlayerController playerController;
    private float nextSpeedRefreshTime;
    private float nextScoreRefreshTime;
    private int lastDisplayedSecond = -1;
    private int pendingScorePoints;
    private int pendingSurvivalSeconds;
    private int pendingLeaderboardRank;
    private bool isRestarting;
    private bool waitingForNickname;
    private bool scoreWasSaved;

    public bool IsGameOver { get; private set; }

    private void Start()
    {
        if (!TitleManager.IsAttractMode)
            GameMusic.PlayRide();
        Time.timeScale = 1f;
        score = 0f;
        coinBonusPoints = 0;
        leaderboardEntries = ArcadeLeaderboard.Load();
        bestScorePoints = ArcadeLeaderboard.BestScorePoints(leaderboardEntries);
        playerController = FindFirstObjectByType<PlayerController>();

        Canvas canvas = scoreText != null ? scoreText.canvas : FindFirstObjectByType<Canvas>();
        SnowUIFactory.ConfigureCanvas(canvas);
        ConfigureHud(canvas);
        ConfigureGameOverUI(canvas);
        if (GetComponent<PauseMenu>() == null)
            gameObject.AddComponent<PauseMenu>();
        RefreshScoreText(true);

        if (TitleManager.IsAttractMode && canvas != null)
        {
            CanvasGroup hudGroup = canvas.GetComponent<CanvasGroup>();
            if (hudGroup == null)
                hudGroup = canvas.gameObject.AddComponent<CanvasGroup>();
            hudGroup.alpha = 0f;
            hudGroup.interactable = false;
            hudGroup.blocksRaycasts = false;
        }

        if (restartText != null)
            restartText.SetActive(false);
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    private void Update()
    {
        if (TitleManager.IsAttractMode)
            return;

        if (!IsGameOver)
        {
            score += Time.deltaTime;
            GameMusic.SetRunTime(score);
            RefreshScoreText(false);
            RefreshSpeedText(false);
            UpdateNearMissFeedback();
            return;
        }

        if (restartGlow != null)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.6f);
            restartGlow.color = new Color(1f, 0.72f, 0.24f, Mathf.Lerp(0.22f, 0.74f, pulse));
        }

        if (waitingForNickname)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                GameSfx.Play("sfx_ui_confirm", 0.48f);
                RestartGame();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Escape))
        {
            GameSfx.Play("sfx_ui_confirm", 0.48f);
            RestartGame();
        }
    }

    private void LateUpdate()
    {
        if (!IsGameOver)
            UpdateJumpHud();
    }

    public void GameOver()
    {
        if (IsGameOver || TitleManager.IsAttractMode)
            return;

        IsGameOver = true;
        HideNearMissToast();
        pendingSurvivalSeconds = Mathf.Max(0, Mathf.FloorToInt(score));
        pendingScorePoints = Mathf.Max(0, Mathf.FloorToInt(score * ArcadeLeaderboard.PointsPerSecond)) + nearMissBonus + coinBonusPoints;
        leaderboardEntries = ArcadeLeaderboard.Load();
        pendingLeaderboardRank = ArcadeLeaderboard.GetQualifyingRank(pendingScorePoints, leaderboardEntries);
        bestScorePoints = ArcadeLeaderboard.BestScorePoints(leaderboardEntries);
        waitingForNickname = pendingLeaderboardRank > 0;
        scoreWasSaved = false;

        RefreshScoreText(true);
        RefreshSpeedText(true);
        if (gameOverScoreText != null)
            gameOverScoreText.text = GameLocalization.Translate("TOTAL SCORE   " + FormatPoints(pendingScorePoints) + "\nTIME SURVIVED   " + FormatDuration(score) + "\nFLOW BONUS   " + FormatPoints(nearMissBonus) + "\nCOIN BONUS   " + FormatPoints(coinBonusPoints));
        if (gameOverBestText != null)
            gameOverBestText.text = GameLocalization.Translate("ARCADE BEST SCORE   " + FormatPoints(bestScorePoints));
        if (newRecordText != null)
        {
            newRecordText.text = GameLocalization.Translate("NEW ARCADE RECORD!");
            newRecordText.gameObject.SetActive(waitingForNickname && pendingLeaderboardRank == 1);
        }
        if (leaderboardPromptText != null)
        {
            leaderboardPromptText.text = GameLocalization.Translate(waitingForNickname
                ? "ENTER A NICKNAME TO SAVE AS #" + pendingLeaderboardRank
                : "ONLY THE TOP FIVE RUNS ARE KEPT");
            leaderboardPromptText.color = waitingForNickname ? SnowUIFactory.Cyan : SnowUIFactory.MutedIce;
        }
        if (nicknameInput != null)
        {
            nicknameInput.text = string.Empty;
            nicknameInput.interactable = waitingForNickname;
            nicknameInput.gameObject.SetActive(waitingForNickname);
        }
        if (submitRecordButton != null)
        {
            submitRecordButton.interactable = waitingForNickname;
            submitRecordButton.gameObject.SetActive(waitingForNickname);
        }
        if (recordSaveStatusText != null)
            recordSaveStatusText.text = string.Empty;
        RefreshLeaderboardRows(leaderboardEntries, 0);

        if (restartText != null)
            restartText.SetActive(true);
        SetRestartHint(waitingForNickname
            ? "ENTER SAVES   /   ESC SKIPS"
            : "PRESS R OR CLICK TO RIDE AGAIN");
        RefreshRestartLabel();
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            gameOverPanel.transform.SetAsLastSibling();
        }

        if (waitingForNickname && nicknameInput != null)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(nicknameInput.gameObject);
            nicknameInput.Select();
            nicknameInput.ActivateInputField();
        }

        Time.timeScale = 0f;
    }

    public void SubmitLeaderboardScore()
    {
        if (!IsGameOver || !waitingForNickname || scoreWasSaved || nicknameInput == null)
            return;

        string nickname = nicknameInput.text.Trim();
        if (nickname.Length == 0)
        {
            GameSfx.Play("sfx_ui_error", 0.55f);
            if (recordSaveStatusText != null)
            {
                recordSaveStatusText.text = GameLocalization.Translate("TYPE A NICKNAME BEFORE SAVING");
                recordSaveStatusText.color = new Color(1f, 0.69f, 0.35f, 1f);
            }
            nicknameInput.ActivateInputField();
            return;
        }

        int savedRank;
        if (!ArcadeLeaderboard.Submit(nickname, pendingScorePoints, pendingSurvivalSeconds, out savedRank))
        {
            GameSfx.Play("sfx_ui_error", 0.55f);
            leaderboardEntries = ArcadeLeaderboard.Load();
            waitingForNickname = false;
            pendingLeaderboardRank = -1;
            if (leaderboardPromptText != null)
            {
                leaderboardPromptText.text = GameLocalization.Translate("THIS RUN NO LONGER QUALIFIES FOR TOP 5");
                leaderboardPromptText.color = SnowUIFactory.MutedIce;
            }
            if (nicknameInput != null)
                nicknameInput.gameObject.SetActive(false);
            if (submitRecordButton != null)
                submitRecordButton.gameObject.SetActive(false);
            RefreshLeaderboardRows(leaderboardEntries, 0);
            SetRestartHint("PRESS R OR CLICK TO RIDE AGAIN");
            RefreshRestartLabel();
            return;
        }

        GameSfx.Play("sfx_ui_confirm", 0.62f);
        scoreWasSaved = true;
        waitingForNickname = false;
        leaderboardEntries = ArcadeLeaderboard.Load();
        bestScorePoints = ArcadeLeaderboard.BestScorePoints(leaderboardEntries);
        RefreshScoreText(true);
        if (gameOverBestText != null)
            gameOverBestText.text = GameLocalization.Translate("ARCADE BEST SCORE   " + FormatPoints(bestScorePoints));
        if (leaderboardPromptText != null)
        {
            leaderboardPromptText.text = GameLocalization.Translate("SAVED TO LOCAL TOP 5  •  RANK #" + savedRank);
            leaderboardPromptText.color = SnowUIFactory.Cyan;
        }
        if (recordSaveStatusText != null)
            recordSaveStatusText.text = GameLocalization.Translate("THANKS, " + nickname.ToUpperInvariant());
        SetRestartHint("PRESS R OR CLICK TO RIDE AGAIN");
        RefreshRestartLabel();
        if (nicknameInput != null)
            nicknameInput.interactable = false;
        if (submitRecordButton != null)
            submitRecordButton.interactable = false;
        RefreshLeaderboardRows(leaderboardEntries, savedRank);
    }

    public void RestartGame()
    {
        if (isRestarting)
            return;

        isRestarting = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void RefreshScoreText(bool force)
    {
        if (!force && Time.time < nextScoreRefreshTime)
            return;

        nextScoreRefreshTime = Time.time + .1f;
        int displayedScore = CurrentScorePoints();
        if (!force && displayedScore == lastDisplayedScore)
            return;

        lastDisplayedScore = displayedScore;
        if (scoreText != null)
            scoreText.text = GameLocalization.Translate("SCORE   " + FormatPoints(displayedScore));
        int displayedSecond = Mathf.FloorToInt(score);
        if (survivalTimeText != null && (force || displayedSecond != lastDisplayedSecond))
            survivalTimeText.text = GameLocalization.Translate("TIME   " + FormatDuration(score));
        lastDisplayedSecond = displayedSecond;
        if (force && bestScoreText != null)
            bestScoreText.text = GameLocalization.Translate("BEST SCORE   " + FormatPoints(bestScorePoints));
    }

    private void ConfigureHud(Canvas canvas)
    {
        if (canvas == null)
            return;

        Transform canvasRoot = canvas.transform;
        if (scoreText != null || bestScoreText != null)
        {
            Image scoreCard = SnowUIFactory.CreatePanel(
                canvasRoot,
                "ScoreCard",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(350f, 188f),
                new Vector2(28f, -28f),
                SnowUIFactory.Navy);
            scoreCard.transform.SetAsFirstSibling();

            if (scoreText != null)
            {
                scoreText.transform.SetParent(scoreCard.transform, false);
                SnowUIFactory.SetRect(
                    scoreText.rectTransform,
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(306f, 52f),
                    new Vector2(25f, -14f));
                StyleText(scoreText, 36f, SnowUIFactory.Ice, TextAlignmentOptions.Left, FontStyles.Bold);
            }

            if (bestScoreText != null)
            {
                bestScoreText.transform.SetParent(scoreCard.transform, false);
                SnowUIFactory.SetRect(
                    bestScoreText.rectTransform,
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(306f, 38f),
                    new Vector2(27f, -104f));
                StyleText(bestScoreText, 20f, SnowUIFactory.MutedIce, TextAlignmentOptions.Left);
            }
            survivalTimeText = SnowUIFactory.CreateText(
                scoreCard.transform,
                "SurvivalTimeText",
                "TIME   00:00",
                22f,
                SnowUIFactory.MutedIce,
                TextAlignmentOptions.Left,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(306f, 30f),
                new Vector2(27f, -67f),
                FontStyles.Bold);
            flowHudText = SnowUIFactory.CreateText(
                scoreCard.transform,
                "FlowBonusText",
                "FLOW x0   BONUS 0   COIN +0",
                16f,
                SnowUIFactory.Cyan,
                TextAlignmentOptions.Left,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(306f, 30f),
                new Vector2(27f, -148f),
                FontStyles.Bold);
            flowHudText.characterSpacing = 0f;
        }

        PlayerController player = FindFirstObjectByType<PlayerController>();
        TextMeshProUGUI jumpText = player != null
            ? player.doubleJumpText
            : GameObject.Find("DoubleJumpText")?.GetComponent<TextMeshProUGUI>();
        if (jumpText != null)
        {
            Image jumpCard = SnowUIFactory.CreatePanel(
                canvasRoot,
                "DoubleJumpCard",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(350f, 132f),
                new Vector2(-28f, -28f),
                SnowUIFactory.Navy);

            Image itemIcon = SnowUIFactory.CreateImage(jumpCard.transform, "DoubleJumpIcon");
            itemIcon.sprite = PowerupIconFactory.Get(RunPowerupType.DoubleJump);
            itemIcon.preserveAspect = true;
            SnowUIFactory.SetRect(
                itemIcon.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(58f, 58f),
                new Vector2(20f, -17f));
            if (itemIcon.sprite == null)
                itemIcon.gameObject.SetActive(false);

            jumpText.transform.SetParent(jumpCard.transform, false);
            SnowUIFactory.SetRect(
                jumpText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(250f, 58f),
                new Vector2(91f, -19f));
            StyleText(jumpText, 24f, SnowUIFactory.Ice, TextAlignmentOptions.Left, FontStyles.Bold);
            powerupStatusText = SnowUIFactory.CreateText(
                jumpCard.transform,
                "ActivePowerupText",
                "SHIELD READY",
                18f,
                SnowUIFactory.Cyan,
                TextAlignmentOptions.Left,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(306f, 26f),
                new Vector2(22f, 12f),
                FontStyles.Bold);
            powerupStatusText.characterSpacing = 0.2f;
            powerupStatusText.gameObject.SetActive(false);
        }

        ConfigureDashHud(canvasRoot);
        ConfigureJumpHud(canvasRoot);
        ConfigureRideSpeedHud(canvasRoot);
        ConfigureNearMissToast(canvasRoot);
    }

    public void SetPowerupStatus(string message, Color color)
    {
        if (powerupStatusText == null)
            return;

        bool visible = !string.IsNullOrEmpty(message);
        powerupStatusText.gameObject.SetActive(visible);
        if (!visible)
            return;

        powerupStatusText.text = GameLocalization.Translate(message);
        powerupStatusText.color = color;
    }

    public void AwardCoinBonus(int points)
    {
        if (IsGameOver || TitleManager.IsAttractMode)
            return;

        int awarded = Mathf.Max(0, points);
        if (awarded == 0)
            return;

        coinBonusPoints += awarded;
        RefreshScoreText(true);
        RefreshNearMissHud();
        pickupToastCoins += awarded;
        ShowRunToast("COIN +" + pickupToastCoins, new Color(1f, .8f, .23f), true);
    }

    public void ShowPickupFeedback(RunPowerupType type)
    {
        pickupToastCoins = 0;
        string label = type switch
        {
            RunPowerupType.DoubleJump => "DOUBLE JUMP PICKED UP",
            RunPowerupType.Shield => "SHIELD PICKED UP",
            _ => "BOOST PICKED UP"
        };
        ShowRunToast(label, SnowUIFactory.Ice, true);
    }

    public void ShowBoostEnded()
    {
        RefreshSpeedText(true);
        pickupToastCoins = 0;
        ShowRunToast("BOOST ENDED", new Color(1f, 0.83f, 0.45f), true);
    }

    public void RegisterNearMiss()
    {
        if (IsGameOver || TitleManager.IsAttractMode)
            return;

        nearMissCombo = nearMissComboRemaining > 0f
            ? Mathf.Min(MaxNearMissCombo, nearMissCombo + 1)
            : 1;
        nearMissComboRemaining = NearMissComboWindow;

        int awardedBonus = 100 * nearMissCombo;
        nearMissBonus += awardedBonus;
        RefreshScoreText(true);
        GameSfx.Play("sfx_nearmiss", nearMissCombo >= MaxNearMissCombo ? 0.62f : 0.44f);
        RefreshNearMissHud();

        if (!showingPickup)
            ShowRunToast(nearMissCombo > 1 ? "FLOW x" + nearMissCombo + "   +" + awardedBonus
                : "NEAR MISS   +" + awardedBonus, SnowUIFactory.Cyan, false);
    }

    private void ShowRunToast(string label, Color color, bool isPickup)
    {
        if (nearMissToastGroup == null || nearMissToastText == null)
            return;

        showingPickup = isPickup;
        nearMissToastText.text = GameLocalization.Translate(label);
        nearMissToastText.color = color;
        nearMissToastGroup.gameObject.SetActive(true);
        nearMissToastGroup.alpha = 1f;
        nearMissToastRemaining = isPickup ? 1.45f : NearMissToastDuration;
        nearMissToastRect.localScale = Vector3.one;
    }

    private void UpdateNearMissFeedback()
    {
        if (nearMissComboRemaining > 0f)
        {
            nearMissComboRemaining = Mathf.Max(0f, nearMissComboRemaining - Time.deltaTime);
            if (nearMissComboRemaining <= 0f && nearMissCombo != 0)
            {
                nearMissCombo = 0;
                RefreshNearMissHud();
            }
        }

        if (nearMissToastGroup == null || !nearMissToastGroup.gameObject.activeSelf)
            return;

        nearMissToastRemaining -= Time.deltaTime;
        float elapsed = 1f - Mathf.Clamp01(nearMissToastRemaining / (showingPickup ? 1.45f : NearMissToastDuration));
        nearMissToastGroup.alpha = 1f - Mathf.SmoothStep(0.35f, 1f, elapsed);
        nearMissToastRect.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, Mathf.Clamp01(elapsed * 4f));

        if (nearMissToastRemaining <= 0f)
            HideNearMissToast();
    }

    private void RefreshNearMissHud()
    {
        if (flowHudText == null)
            return;

        flowHudText.text = GameLocalization.Translate("FLOW x" + nearMissCombo + "   BONUS " + nearMissBonus.ToString("N0") + "   COIN +" + coinBonusPoints.ToString("N0"));
    }

    private void HideNearMissToast()
    {
        showingPickup = false;
        pickupToastCoins = 0;
        if (nearMissToastGroup == null)
            return;

        nearMissToastGroup.alpha = 0f;
        nearMissToastGroup.gameObject.SetActive(false);
    }

    private void ConfigureNearMissToast(Transform canvasRoot)
    {
        if (canvasRoot == null)
            return;

        Image toastCard = SnowUIFactory.CreatePanel(
            canvasRoot,
            "NearMissToast",
            new Vector2(0.26f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(430f, 70f),
            new Vector2(0f, 28f),
            new Color(SnowUIFactory.Navy.r, SnowUIFactory.Navy.g, SnowUIFactory.Navy.b, 0.94f));
        nearMissToastGroup = toastCard.gameObject.AddComponent<CanvasGroup>();
        nearMissToastGroup.alpha = 0f;
        nearMissToastGroup.interactable = false;
        nearMissToastGroup.blocksRaycasts = false;
        nearMissToastRect = toastCard.rectTransform;

        nearMissToastText = SnowUIFactory.CreateText(
            toastCard.transform,
            "NearMissToastLabel",
            "NEAR MISS   +100",
            24f,
            SnowUIFactory.Cyan,
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(400f, 52f),
            Vector2.zero,
            FontStyles.Bold);
        nearMissToastText.characterSpacing = 0.3f;
        toastCard.gameObject.SetActive(false);
    }
    private void ConfigureRideSpeedHud(Transform canvasRoot)
    {
        if (canvasRoot == null)
            return;

        Image speedCard = SnowUIFactory.CreatePanel(
            canvasRoot,
            "RideSpeedCard",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(228f, 96f),
            new Vector2(0f, -28f),
            SnowUIFactory.Navy);

        TextMeshProUGUI label = SnowUIFactory.CreateText(
            speedCard.transform,
            "RideSpeedLabel",
            "TRAIL SPEED",
            16f,
            SnowUIFactory.MutedIce,
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(204f, 28f),
            new Vector2(0f, -10f),
            FontStyles.Bold);
        label.characterSpacing = 0.35f;

        speedValueText = SnowUIFactory.CreateText(
            speedCard.transform,
            "RideSpeedValue",
            "1.0x",
            36f,
            SnowUIFactory.Cyan,
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(204f, 48f),
            new Vector2(0f, 8f),
            FontStyles.Bold);
        RefreshSpeedText(true);
    }

    private void RefreshSpeedText(bool force)
    {
        if (speedValueText == null || (!force && Time.unscaledTime < nextSpeedRefreshTime))
            return;

        nextSpeedRefreshTime = Time.unscaledTime + 0.1f;
        float multiplier = playerController != null ? playerController.CurrentRunSpeed / playerController.StartingMoveSpeed : 1f;
        speedValueText.text = multiplier.ToString("0.0") + "x";
    }

    private void ConfigureDashHud(Transform canvasRoot)
    {
        DashCooldownUI dashUI = FindFirstObjectByType<DashCooldownUI>();
        if (dashUI == null || dashUI.dashBar == null)
            return;

        Transform card = CreateActionCard(canvasRoot, "Dash", "DASH READY", "TAB", false, out var status);
        dashUI.statusText = status;

        Image background = GameObject.Find("DashCooldownBar_Background")?.GetComponent<Image>();
        ConfigureActionBar(card, background, dashUI.dashBar);
    }

    private void ConfigureJumpHud(Transform canvasRoot)
    {
        if (playerController == null)
            return;

        Transform card = CreateActionCard(canvasRoot, "Jump", "JUMP READY", "SPACE", true, out jumpStatusText);
        Image background = SnowUIFactory.CreateImage(card, "JumpCooldownBar_Background");
        jumpBar = SnowUIFactory.CreateImage(card, "JumpCooldownBar");
        ConfigureActionBar(card, background, jumpBar);
    }

    private static Transform CreateActionCard(Transform parent, string name, string initialStatus, string key,
        bool onRight, out TextMeshProUGUI status)
    {
        Vector2 anchor = onRight ? Vector2.right : Vector2.zero;
        var card = SnowUIFactory.CreatePanel(
            parent, name + "StatusCard", anchor, anchor, new Vector2(410f, 106f),
            new Vector2(onRight ? -30f : 30f, 30f), SnowUIFactory.Navy).transform;

        status = SnowUIFactory.CreateText(
            card, name + "StatusText", initialStatus, 19f, SnowUIFactory.Cyan, TextAlignmentOptions.Left,
            Vector2.up, Vector2.up, new Vector2(250f, 35f), new Vector2(24f, -15f), FontStyles.Bold);
        status.characterSpacing = 0.3f;

        float keyWidth = key == "SPACE" ? 94f : 70f;
        Image keyCap = SnowUIFactory.CreatePanel(
            card, name + "Key", Vector2.one, Vector2.one, new Vector2(keyWidth, 34f),
            new Vector2(-22f, -14f), new Color(0.18f, 0.4f, 0.53f, 0.86f));
        SnowUIFactory.CreateText(
            keyCap.transform, name + "KeyLabel", key, 17f, SnowUIFactory.Ice, TextAlignmentOptions.Center,
            Vector2.one * .5f, Vector2.one * .5f, new Vector2(keyWidth - 4f, 30f), Vector2.zero, FontStyles.Bold);
        return card;
    }

    private static void ConfigureActionBar(Transform card, Image background, Image fill)
    {
        if (background != null)
        {
            background.transform.SetParent(card, false);
            background.sprite = SnowUIFactory.RoundedSprite;
            background.type = Image.Type.Sliced;
            background.color = new Color(0.11f, 0.22f, 0.32f, 1f);
            background.raycastTarget = false;
            SnowUIFactory.SetRect(background.rectTransform, Vector2.zero, Vector2.zero,
                new Vector2(360f, 17f), new Vector2(24f, 21f));
        }

        fill.transform.SetParent(card, false);
        fill.sprite = SnowUIFactory.RoundedSprite;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.color = SnowUIFactory.Cyan;
        fill.raycastTarget = false;
        SnowUIFactory.SetRect(fill.rectTransform, Vector2.zero, Vector2.zero,
            new Vector2(360f, 17f), new Vector2(24f, 21f));
    }

    private void UpdateJumpHud()
    {
        if (jumpBar == null || playerController == null)
            return;

        bool groundReady = playerController.CanGroundJump;
        bool airReady = playerController.CanAirJump;
        jumpBar.fillAmount = groundReady || airReady ? 1f : playerController.JumpRecoveryProgress;

        string label = groundReady ? "JUMP READY"
            : airReady ? "DOUBLE JUMP READY"
            : playerController.IsGroundedForVisuals ? "WAITING FOR DASH" : "WAITING FOR LANDING";
        if (label == jumpHudLabel)
            return;

        jumpHudLabel = label;
        jumpStatusText.text = GameLocalization.Translate(label);
        Color color = airReady ? new Color(1f, .82f, .40f) : groundReady ? SnowUIFactory.Cyan : SnowUIFactory.MutedIce;
        jumpBar.color = color;
        jumpStatusText.color = color;
    }

    private void ConfigureGameOverUI(Canvas canvas)
    {
        if (gameOverPanel == null)
            return;

        Image overlay = gameOverPanel.GetComponent<Image>();
        if (overlay != null)
        {
            overlay.color = new Color(0.015f, 0.055f, 0.11f, 0.86f);
            overlay.raycastTarget = false;
        }

        Image resultCard = SnowUIFactory.CreatePanel(
            gameOverPanel.transform,
            "GameOverCard",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(1080f, 660f),
            Vector2.zero,
            new Color(0.035f, 0.13f, 0.22f, 0.97f));

        Image resultColumn = SnowUIFactory.CreatePanel(
            resultCard.transform,
            "RunResultColumn",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(480f, 500f),
            new Vector2(-263f, -25f),
            new Color(0.02f, 0.085f, 0.15f, 0.76f));
        Image leaderboardPanel = SnowUIFactory.CreatePanel(
            resultCard.transform,
            "ArcadeLeaderboardPanel",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(480f, 500f),
            new Vector2(263f, -25f),
            new Color(0.02f, 0.085f, 0.15f, 0.76f));

        gameOverTitle = FindText(gameOverPanel.transform, "GameOverText");
        if (gameOverTitle == null)
        {
            gameOverTitle = SnowUIFactory.CreateText(
                resultCard.transform,
                "GameOverText",
                "RUN OVER",
                55f,
                SnowUIFactory.Ice,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(980f, 74f),
                new Vector2(0f, -24f),
                FontStyles.Bold);
        }
        else
        {
            gameOverTitle.transform.SetParent(resultCard.transform, false);
            SnowUIFactory.SetRect(
                gameOverTitle.rectTransform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(980f, 74f),
                new Vector2(0f, -24f));
            gameOverTitle.text = GameLocalization.Translate("RUN OVER");
            StyleText(gameOverTitle, 55f, SnowUIFactory.Ice, TextAlignmentOptions.Center, FontStyles.Bold);
        }

        gameOverScoreText = SnowUIFactory.CreateText(
            resultColumn.transform,
            "RunTimeResult",
            "TOTAL SCORE   0\nTIME SURVIVED   00:00\nFLOW BONUS   0\nCOIN BONUS   0",
            19f,
            SnowUIFactory.Cyan,
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(430f, 100f),
            new Vector2(0f, 180f),
            FontStyles.Bold);
        gameOverBestText = SnowUIFactory.CreateText(
            resultColumn.transform,
            "RunBestResult",
            "ARCADE BEST SCORE   0",
            22f,
            SnowUIFactory.Ice,
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(430f, 36f),
            new Vector2(0f, 105f),
            FontStyles.Normal);
        newRecordText = SnowUIFactory.CreateText(
            resultColumn.transform,
            "NewRecordNotice",
            "NEW ARCADE RECORD!",
            19f,
            SnowUIFactory.Cyan,
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(430f, 28f),
            new Vector2(0f, 70f),
            FontStyles.Bold);
        newRecordText.gameObject.SetActive(false);

        leaderboardPromptText = SnowUIFactory.CreateText(
            resultColumn.transform,
            "NicknamePrompt",
            "ENTER A NICKNAME TO SAVE",
            16f,
            SnowUIFactory.Cyan,
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(430f, 28f),
            new Vector2(0f, 32f),
            FontStyles.Bold);

        Image nicknameFieldImage = SnowUIFactory.CreatePanel(
            resultColumn.transform,
            "NicknameInputField",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(400f, 56f),
            new Vector2(0f, -17f),
            new Color(0.09f, 0.24f, 0.33f, 1f));
        nicknameFieldImage.raycastTarget = true;
        nicknameInput = nicknameFieldImage.gameObject.AddComponent<TMP_InputField>();
        nicknameInput.targetGraphic = nicknameFieldImage;
        nicknameInput.characterLimit = ArcadeLeaderboard.NicknameLimit;
        nicknameInput.lineType = TMP_InputField.LineType.SingleLine;
        nicknameInput.contentType = TMP_InputField.ContentType.Standard;
        nicknameInput.textViewport = nicknameFieldImage.rectTransform;
        nicknameInput.caretColor = SnowUIFactory.Cyan;
        nicknameInput.selectionColor = new Color(SnowUIFactory.Cyan.r, SnowUIFactory.Cyan.g, SnowUIFactory.Cyan.b, 0.32f);

        TextMeshProUGUI inputText = SnowUIFactory.CreateText(
            nicknameFieldImage.transform,
            "NicknameText",
            string.Empty,
            22f,
            SnowUIFactory.Ice,
            TextAlignmentOptions.Left,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero);
        SnowUIFactory.SetStretch(inputText.rectTransform);
        inputText.rectTransform.offsetMin = new Vector2(18f, 5f);
        inputText.rectTransform.offsetMax = new Vector2(-18f, -5f);
        nicknameInput.textComponent = inputText;

        TextMeshProUGUI inputPlaceholder = SnowUIFactory.CreateText(
            nicknameFieldImage.transform,
            "NicknamePlaceholder",
            "TYPE YOUR NICKNAME",
            18f,
            SnowUIFactory.MutedIce,
            TextAlignmentOptions.Left,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero);
        SnowUIFactory.SetStretch(inputPlaceholder.rectTransform);
        inputPlaceholder.rectTransform.offsetMin = new Vector2(18f, 5f);
        inputPlaceholder.rectTransform.offsetMax = new Vector2(-18f, -5f);
        nicknameInput.placeholder = inputPlaceholder;
        nicknameInput.onSubmit.AddListener(delegate { SubmitLeaderboardScore(); });

        submitRecordButton = SnowUIFactory.CreateButton(
            resultColumn.transform,
            "SaveArcadeScoreButton",
            "SAVE ARCADE SCORE",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(400f, 58f),
            new Vector2(0f, -86f),
            SubmitLeaderboardScore);
        submitRecordButton.GetComponentInChildren<TextMeshProUGUI>().fontSize = 21f;

        Vector2 restartPosition = new Vector2(0f, -159f);
        restartGlow = SnowUIFactory.CreatePanel(resultColumn.transform, "RestartGlow",
            Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(414f, 72f), restartPosition,
            new Color(1f, 0.72f, 0.24f, 0.52f));
        Button restartButton = SnowUIFactory.CreateButton(
            resultColumn.transform,
            "RestartButton",
            "SKIP  /  RIDE AGAIN",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(400f, 58f),
            restartPosition,
            RestartGame);
        restartButton.targetGraphic.color = Color.white;
        ColorBlock retryColors = restartButton.colors;
        retryColors.normalColor = new Color(1f, 0.76f, 0.31f);
        retryColors.highlightedColor = new Color(1f, 0.9f, 0.63f);
        retryColors.selectedColor = retryColors.highlightedColor;
        retryColors.pressedColor = new Color(0.93f, 0.61f, 0.19f);
        restartButton.colors = retryColors;
        restartButtonLabel = restartButton.GetComponentInChildren<TMP_Text>();

        recordSaveStatusText = SnowUIFactory.CreateText(
            resultColumn.transform,
            "RecordSaveStatus",
            string.Empty,
            15f,
            SnowUIFactory.MutedIce,
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(430f, 22f),
            new Vector2(0f, 28f),
            FontStyles.Bold);

        TextMeshProUGUI boardHeading = SnowUIFactory.CreateText(
            leaderboardPanel.transform,
            "GameOverTopFiveHeading",
            "ARCADE TOP 5",
            22f,
            SnowUIFactory.Cyan,
            TextAlignmentOptions.Left,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(430f, 38f),
            new Vector2(24f, -22f),
            FontStyles.Bold);
        boardHeading.characterSpacing = 0.35f;
        SnowUIFactory.CreateText(
            leaderboardPanel.transform,
            "GameOverTopFiveColumns",
            "RANK                       RIDER                         SCORE",
            16f,
            SnowUIFactory.MutedIce,
            TextAlignmentOptions.Left,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(430f, 26f),
            new Vector2(24f, -72f),
            FontStyles.Bold);

        for (int i = 0; i < ArcadeLeaderboard.MaxEntries; i++)
        {
            float y = 126f - i * 57f;
            Image row = SnowUIFactory.CreatePanel(
                leaderboardPanel.transform,
                "TopFiveRow_" + (i + 1),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(430f, 48f),
                new Vector2(0f, y),
                new Color(0.04f, 0.15f, 0.23f, 0.72f));
            leaderboardRowBackgrounds[i] = row;
            leaderboardRankTexts[i] = SnowUIFactory.CreateText(
                row.transform,
                "Rank",
                (i + 1).ToString("00"),
                20f,
                SnowUIFactory.Cyan,
                TextAlignmentOptions.Left,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(54f, 32f),
                new Vector2(17f, 0f),
                FontStyles.Bold);
            leaderboardNameTexts[i] = SnowUIFactory.CreateText(
                row.transform,
                "Nickname",
                "---",
                19f,
                SnowUIFactory.Ice,
                TextAlignmentOptions.Left,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(245f, 32f),
                new Vector2(80f, 0f),
                FontStyles.Bold);
            leaderboardScoreTexts[i] = SnowUIFactory.CreateText(
                row.transform,
                "Score",
                "--:--",
                19f,
                SnowUIFactory.Ice,
                TextAlignmentOptions.Right,
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(84f, 32f),
                new Vector2(-17f, 0f),
                FontStyles.Bold);
        }

        RefreshLeaderboardRows(ArcadeLeaderboard.Load(), 0);

        if (restartText != null)
        {
            restartText.transform.SetParent(resultColumn.transform, false);
            restartHint = restartText.GetComponent<TMP_Text>() ?? restartText.GetComponentInChildren<TMP_Text>(true);
            if (restartHint != null)
            {
                SnowUIFactory.SetRect(
                    restartHint.rectTransform,
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(430f, 22f),
                    new Vector2(0f, 7f));
                restartHint.text = GameLocalization.Translate("ENTER SAVES   /   ESC SKIPS");
                StyleText(restartHint, 16f, SnowUIFactory.MutedIce, TextAlignmentOptions.Center, FontStyles.Bold);
            }
        }

        if (canvas != null)
            gameOverPanel.transform.SetAsLastSibling();
    }

    private void RefreshLeaderboardRows(IList<ArcadeLeaderboard.ScoreEntry> entries, int highlightedRank)
    {
        for (int i = 0; i < ArcadeLeaderboard.MaxEntries; i++)
        {
            bool hasEntry = entries != null && i < entries.Count;
            if (leaderboardRankTexts[i] != null)
                leaderboardRankTexts[i].text = (i + 1).ToString("00");
            if (leaderboardNameTexts[i] != null)
                leaderboardNameTexts[i].text = hasEntry ? entries[i].nickname : "---";
            if (leaderboardScoreTexts[i] != null)
                leaderboardScoreTexts[i].text = hasEntry ? FormatPoints(entries[i].scorePoints) : "---";
            if (leaderboardRowBackgrounds[i] != null)
            {
                bool highlight = highlightedRank == i + 1;
                leaderboardRowBackgrounds[i].color = highlight
                    ? new Color(SnowUIFactory.Cyan.r, SnowUIFactory.Cyan.g, SnowUIFactory.Cyan.b, 0.22f)
                    : new Color(0.04f, 0.15f, 0.23f, i % 2 == 0 ? 0.78f : 0.5f);
            }
            if (leaderboardRankTexts[i] != null)
                leaderboardRankTexts[i].color = highlightedRank == i + 1 ? SnowUIFactory.Cyan : SnowUIFactory.MutedIce;
            if (leaderboardNameTexts[i] != null)
                leaderboardNameTexts[i].color = hasEntry ? SnowUIFactory.Ice : SnowUIFactory.MutedIce;
            if (leaderboardScoreTexts[i] != null)
                leaderboardScoreTexts[i].color = hasEntry ? SnowUIFactory.Ice : SnowUIFactory.MutedIce;
        }
    }

    private void RefreshRestartLabel()
    {
        if (restartButtonLabel != null)
            restartButtonLabel.text = GameLocalization.Translate(waitingForNickname ? "SKIP  /  RIDE AGAIN" : "RIDE AGAIN   [R]");
    }

    private void SetRestartHint(string message)
    {
        if (restartHint != null)
            restartHint.text = GameLocalization.Translate(message);
    }

    private static TMP_Text FindText(Transform root, string objectName)
    {
        if (root == null)
            return null;

        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i].gameObject.name == objectName)
                return texts[i];
        }

        return null;
    }

    private static void StyleText(TMP_Text text, float size, Color color, TextAlignmentOptions alignment, FontStyles fontStyle = FontStyles.Normal)
    {
        if (text == null)
            return;

        SnowUIFactory.ApplyFontStyle(text, fontStyle);
        text.fontSize = size;

        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
    }

    private int CurrentScorePoints()
    {
        return Mathf.Max(0, Mathf.FloorToInt(score * ArcadeLeaderboard.PointsPerSecond)) + nearMissBonus + coinBonusPoints;
    }

    private static string FormatPoints(int points)
    {
        return Mathf.Max(0, points).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string FormatDuration(float seconds)
    {
        int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return string.Format("{0:00}:{1:00}", totalSeconds / 60, totalSeconds % 60);
    }
}
