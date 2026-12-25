using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject homePanel;
    [SerializeField] private GameObject levelSelectPanel;
    [SerializeField] private GameObject controlsPanel;

    [Header("Home Buttons")]
    [SerializeField] private UnityEngine.UI.Button playButton;
    [SerializeField] private TMP_Text playButtonText;
    [SerializeField] private UnityEngine.UI.Button levelSelectButton;
    [SerializeField] private UnityEngine.UI.Button controlsButton;
    [SerializeField] private UnityEngine.UI.Button quitButton;

    [Header("Sub-panel Back Buttons")]
    [SerializeField] private UnityEngine.UI.Button levelSelectBackButton;
    [SerializeField] private UnityEngine.UI.Button controlsBackButton;

    [Header("Level Select Buttons")]
    [SerializeField] private UnityEngine.UI.Button[] levelButtons;
    [SerializeField] private TMP_Text[] levelButtonTexts;

    public void BindReferences(
        GameObject home,
        GameObject levelSelect,
        GameObject controls,
        UnityEngine.UI.Button playBtn,
        TMP_Text playTxt,
        UnityEngine.UI.Button lvlSelectBtn,
        UnityEngine.UI.Button ctrlBtn,
        UnityEngine.UI.Button qBtn,
        UnityEngine.UI.Button lvlBackBtn,
        UnityEngine.UI.Button ctrlBackBtn,
        UnityEngine.UI.Button[] lvlBtns,
        TMP_Text[] lvlTxts)
    {
        homePanel = home;
        levelSelectPanel = levelSelect;
        controlsPanel = controls;
        playButton = playBtn;
        playButtonText = playTxt;
        levelSelectButton = lvlSelectBtn;
        controlsButton = ctrlBtn;
        quitButton = qBtn;
        levelSelectBackButton = lvlBackBtn;
        controlsBackButton = ctrlBackBtn;
        levelButtons = lvlBtns;
        levelButtonTexts = lvlTxts;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        FirstPersonCamera.UnlockCursor();
        GameAudioManager.EnsureExists().PlayMenuMusic();

        WireButtons();
        ShowHome();
        RefreshLevelButtons();
    }

    private void WireButtons()
    {
        if (playButton != null)
        {
            playButton.onClick.RemoveAllListeners();
            playButton.onClick.AddListener(() =>
            {
                GameAudioManager.Instance?.PlayUIClick();
                int targetLevel = LevelProgress.GetUnlockedLevel();
                LoadLevel(targetLevel);
            });
        }

        if (levelSelectButton != null)
        {
            levelSelectButton.onClick.RemoveAllListeners();
            levelSelectButton.onClick.AddListener(() =>
            {
                GameAudioManager.Instance?.PlayUIClick();
                ShowLevelSelect();
            });
        }

        if (controlsButton != null)
        {
            controlsButton.onClick.RemoveAllListeners();
            controlsButton.onClick.AddListener(() =>
            {
                GameAudioManager.Instance?.PlayUIClick();
                ShowControls();
            });
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(() =>
            {
                GameAudioManager.Instance?.PlayUIClick();
                Application.Quit();
            });
        }

        if (levelSelectBackButton != null)
        {
            levelSelectBackButton.onClick.RemoveAllListeners();
            levelSelectBackButton.onClick.AddListener(() =>
            {
                GameAudioManager.Instance?.PlayUIClick();
                ShowHome();
            });
        }

        if (controlsBackButton != null)
        {
            controlsBackButton.onClick.RemoveAllListeners();
            controlsBackButton.onClick.AddListener(() =>
            {
                GameAudioManager.Instance?.PlayUIClick();
                ShowHome();
            });
        }

        if (levelButtons != null)
        {
            for (int i = 0; i < levelButtons.Length; i++)
            {
                if (levelButtons[i] == null) continue;
                int levelNum = i + 1;
                levelButtons[i].onClick.RemoveAllListeners();
                levelButtons[i].onClick.AddListener(() =>
                {
                    if (LevelProgress.IsLevelUnlocked(levelNum))
                    {
                        GameAudioManager.Instance?.PlayUIClick();
                        LoadLevel(levelNum);
                    }
                });
            }
        }
    }

    private void RefreshLevelButtons()
    {
        int unlocked = LevelProgress.GetUnlockedLevel();

        if (playButtonText != null)
            playButtonText.text = unlocked > 1 ? $"Continue (Level {unlocked})" : "Play Game";

        if (levelButtons == null) return;

        for (int i = 0; i < levelButtons.Length; i++)
        {
            int levelNum = i + 1;
            bool isUnlocked = LevelProgress.IsLevelUnlocked(levelNum);
            LevelMetadata meta = LevelProgress.GetMetadata(levelNum);

            if (levelButtons[i] != null)
                levelButtons[i].interactable = isUnlocked;

            if (levelButtonTexts != null && i < levelButtonTexts.Length && levelButtonTexts[i] != null)
            {
                levelButtonTexts[i].text = isUnlocked
                    ? $"Level {meta.Number}: {meta.Title}\n<size=72%><color=#94A3B8>{meta.Concepts}</color></size>"
                    : $"Level {meta.Number}: Locked\n<size=72%><color=#64748B>Complete Level {meta.Number - 1} to unlock</color></size>";
            }
        }
    }

    private void ShowHome()
    {
        if (homePanel != null) homePanel.SetActive(true);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(false);
    }

    private void ShowLevelSelect()
    {
        RefreshLevelButtons();
        if (homePanel != null) homePanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
        if (controlsPanel != null) controlsPanel.SetActive(false);
    }

    private void ShowControls()
    {
        if (homePanel != null) homePanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(true);
    }

    private void LoadLevel(int levelNumber)
    {
        LevelMetadata meta = LevelProgress.GetMetadata(levelNumber);
        SceneManager.LoadScene(meta.SceneName);
    }
}
