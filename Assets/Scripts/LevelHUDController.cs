using TMPro;
using UnityEngine;

public class LevelHUDController : MonoBehaviour
{
    [Header("Header Info")]
    [SerializeField] private TMP_Text levelTitleText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text targetCountText;
    [SerializeField] private UnityEngine.UI.Slider progressBar;
    [SerializeField] private TMP_Text progressText;

    [Header("Interaction & Placement")]
    [SerializeField] private UnityEngine.UI.Image crosshairImage;
    [SerializeField] private GameObject promptContainer;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private GameObject placementHintContainer;
    [SerializeField] private TMP_Text placementHintText;

    [Header("Radiation Hazard")]
    [SerializeField] private GameObject radiationPanel;
    [SerializeField] private UnityEngine.UI.Image radiationVignette;
    [SerializeField] private UnityEngine.UI.Slider radiationBar;
    [SerializeField] private TMP_Text radiationWarningText;

    [Header("Overlay Screens")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject pauseControlsPanel;
    [SerializeField] private GameObject completedPanel;
    [SerializeField] private TMP_Text completedTitleText;
    [SerializeField] private TMP_Text completedStatsText;
    [SerializeField] private UnityEngine.UI.Button nextLevelButton;
    [SerializeField] private TMP_Text nextLevelButtonText;

    [SerializeField] private GameObject failedPanel;
    [SerializeField] private TMP_Text failedReasonText;

    [Header("Menu Buttons")]
    [SerializeField] private UnityEngine.UI.Button resumeButton;
    [SerializeField] private UnityEngine.UI.Button pauseRestartButton;
    [SerializeField] private UnityEngine.UI.Button pauseControlsButton;
    [SerializeField] private UnityEngine.UI.Button pauseControlsBackButton;
    [SerializeField] private UnityEngine.UI.Button pauseMenuButton;
    [SerializeField] private UnityEngine.UI.Button completeReplayButton;
    [SerializeField] private UnityEngine.UI.Button completeMenuButton;
    [SerializeField] private UnityEngine.UI.Button failRetryButton;
    [SerializeField] private UnityEngine.UI.Button failMenuButton;

    private PlayerInteraction playerInteraction;
    private PlayerPlacementSystem playerPlacement;
    private PlayerRadiationHazard playerRadiation;

    public void BindReferences(
        TMP_Text title,
        TMP_Text objective,
        TMP_Text targetCount,
        UnityEngine.UI.Slider progSlider,
        TMP_Text progText,
        UnityEngine.UI.Image crosshair,
        GameObject promptBox,
        TMP_Text promptLbl,
        GameObject placeHintBox,
        TMP_Text placeHintLbl,
        GameObject radPanel,
        UnityEngine.UI.Image radVignette,
        UnityEngine.UI.Slider radSlider,
        TMP_Text radText,
        GameObject pausePnl,
        GameObject pauseCtrlPnl,
        GameObject compPnl,
        TMP_Text compTitle,
        TMP_Text compStats,
        UnityEngine.UI.Button nextBtn,
        TMP_Text nextBtnTxt,
        GameObject failPnl,
        TMP_Text failReason,
        UnityEngine.UI.Button resBtn,
        UnityEngine.UI.Button pRestartBtn,
        UnityEngine.UI.Button pCtrlBtn,
        UnityEngine.UI.Button pCtrlBackBtn,
        UnityEngine.UI.Button pMenuBtn,
        UnityEngine.UI.Button cReplayBtn,
        UnityEngine.UI.Button cMenuBtn,
        UnityEngine.UI.Button fRetryBtn,
        UnityEngine.UI.Button fMenuBtn)
    {
        levelTitleText = title;
        objectiveText = objective;
        targetCountText = targetCount;
        progressBar = progSlider;
        progressText = progText;
        crosshairImage = crosshair;
        promptContainer = promptBox;
        promptText = promptLbl;
        placementHintContainer = placeHintBox;
        placementHintText = placeHintLbl;
        radiationPanel = radPanel;
        radiationVignette = radVignette;
        radiationBar = radSlider;
        radiationWarningText = radText;
        pausePanel = pausePnl;
        pauseControlsPanel = pauseCtrlPnl;
        completedPanel = compPnl;
        completedTitleText = compTitle;
        completedStatsText = compStats;
        nextLevelButton = nextBtn;
        nextLevelButtonText = nextBtnTxt;
        failedPanel = failPnl;
        failedReasonText = failReason;
        resumeButton = resBtn;
        pauseRestartButton = pRestartBtn;
        pauseControlsButton = pCtrlBtn;
        pauseControlsBackButton = pCtrlBackBtn;
        pauseMenuButton = pMenuBtn;
        completeReplayButton = cReplayBtn;
        completeMenuButton = cMenuBtn;
        failRetryButton = fRetryBtn;
        failMenuButton = fMenuBtn;
    }

    private void Awake()
    {
        WireButtons();
    }

    private void Start()
    {
        playerInteraction = FindFirstObjectByType<PlayerInteraction>();
        playerPlacement = FindFirstObjectByType<PlayerPlacementSystem>();
        playerRadiation = FindFirstObjectByType<PlayerRadiationHazard>();

        if (GameManager.Instance != null)
        {
            if (levelTitleText != null)
                levelTitleText.text = $"LEVEL {GameManager.Instance.LevelNumber} — {GameManager.Instance.LevelTitle.ToUpperInvariant()}";

            if (objectiveText != null)
                objectiveText.text = GameManager.Instance.LevelObjective;

            RefreshState(GameManager.Instance.CurrentState);
        }
    }

    private void WireButtons()
    {
        BindClick(resumeButton, () => GameManager.Instance?.ResumeGame());
        BindClick(pauseRestartButton, () => GameManager.Instance?.RestartLevel());
        BindClick(pauseControlsButton, () =>
        {
            if (pauseControlsPanel != null) pauseControlsPanel.SetActive(true);
        });
        BindClick(pauseControlsBackButton, () =>
        {
            if (pauseControlsPanel != null) pauseControlsPanel.SetActive(false);
        });
        BindClick(pauseMenuButton, () => GameManager.Instance?.LoadMainMenu());

        BindClick(nextLevelButton, () => GameManager.Instance?.LoadNextLevel());
        BindClick(completeReplayButton, () => GameManager.Instance?.RestartLevel());
        BindClick(completeMenuButton, () => GameManager.Instance?.LoadMainMenu());

        BindClick(failRetryButton, () => GameManager.Instance?.RestartLevel());
        BindClick(failMenuButton, () => GameManager.Instance?.LoadMainMenu());
    }

    private static void BindClick(UnityEngine.UI.Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            GameAudioManager.Instance?.PlayUIClick();
            action?.Invoke();
        });
    }

    private void Update()
    {
        UpdateProgressHUD();
        UpdatePromptsAndCrosshair();
        UpdateRadiationHUD();
    }

    private void UpdateProgressHUD()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (targetCountText != null)
            targetCountText.text = $"Targets Illuminated: {gm.SatisfiedPlantCount} / {gm.TotalPlantCount}";

        if (progressBar != null)
        {
            float req = Mathf.Max(0.1f, gm.RequiredIlluminationTime);
            progressBar.value = Mathf.Clamp01(gm.CurrentProgress / req);
        }

        if (progressText != null)
        {
            progressText.text = $"Charging: {gm.CurrentProgress:F1} / {gm.RequiredIlluminationTime:F1} s";
        }
    }

    private void UpdatePromptsAndCrosshair()
    {
        bool active = GameManager.Instance == null || GameManager.Instance.IsGameplayActive;

        string prompt = active && playerInteraction != null ? playerInteraction.GetCurrentPrompt() : string.Empty;
        bool showPrompt = !string.IsNullOrEmpty(prompt);

        if (promptContainer != null)
            promptContainer.SetActive(showPrompt);
        if (promptText != null && showPrompt)
            promptText.text = prompt;

        bool canPlace = active && !showPrompt && playerPlacement != null && playerPlacement.IsReadyToPlace;
        if (placementHintContainer != null)
            placementHintContainer.SetActive(canPlace);
        if (placementHintText != null && canPlace)
            placementHintText.text = "[F / Click] Place   •   [Q / R] Rotate   •   [Z / X] Tilt";

        if (crosshairImage != null)
        {
            if (showPrompt)
                crosshairImage.color = Palette.AccentAmber;
            else if (canPlace)
                crosshairImage.color = Palette.AccentCyan;
            else
                crosshairImage.color = new Color(1f, 1f, 1f, 0.78f);
        }
    }

    private void UpdateRadiationHUD()
    {
        if (playerRadiation == null) return;

        float exposure = playerRadiation.ExposureNormalized;
        bool visible = exposure > 0.01f && (GameManager.Instance == null || GameManager.Instance.IsGameplayActive);

        if (radiationPanel != null)
            radiationPanel.SetActive(visible);

        if (radiationVignette != null)
        {
            Color c = playerRadiation.CurrentHazardType == RadiationType.XR
                ? Palette.DangerRed
                : Palette.HazardUV;
            c.a = visible ? exposure * 0.48f : 0f;
            radiationVignette.color = c;
        }

        if (!visible) return;

        if (radiationBar != null)
            radiationBar.value = exposure;

        if (radiationWarningText != null)
        {
            radiationWarningText.text = playerRadiation.CurrentHazardType == RadiationType.XR
                ? $"DANGER: X-RAY RADIATION ({Mathf.RoundToInt(exposure * 100f)}%)"
                : $"WARNING: UV RADIATION ({Mathf.RoundToInt(exposure * 100f)}%)";
        }
    }

    public void RefreshState(LevelState state)
    {
        if (pausePanel != null)
            pausePanel.SetActive(state == LevelState.Paused);
        if (pauseControlsPanel != null && state != LevelState.Paused)
            pauseControlsPanel.SetActive(false);

        if (completedPanel != null)
            completedPanel.SetActive(state == LevelState.Completed);

        if (failedPanel != null)
            failedPanel.SetActive(state == LevelState.Failed);

        if (state == LevelState.Completed && GameManager.Instance != null)
        {
            bool isLast = GameManager.Instance.LevelNumber >= LevelProgress.TotalLevels;
            if (completedTitleText != null)
                completedTitleText.text = isLast ? "ALL 7 LABS COMPLETED!" : $"LEVEL {GameManager.Instance.LevelNumber} COMPLETE";

            if (completedStatsText != null)
                completedStatsText.text = $"{GameManager.Instance.LevelTitle}\nTime: {GameManager.Instance.ElapsedTime:F1} s";

            if (nextLevelButtonText != null)
                nextLevelButtonText.text = isLast ? "Finish & Menu" : "Next Level";
        }

        if (state == LevelState.Failed && GameManager.Instance != null)
        {
            if (failedReasonText != null)
            {
                failedReasonText.text = GameManager.Instance.LastDeathCause == RadiationType.XR
                    ? "Fatal Ionizing X-Ray Radiation Exposure!\nStay clear of cyan X-Ray beams when routing optics."
                    : "Fatal Ultraviolet (UV) Radiation Exposure!\nUse platforms to jump over or steer around UV beams.";
            }
        }
    }
}
