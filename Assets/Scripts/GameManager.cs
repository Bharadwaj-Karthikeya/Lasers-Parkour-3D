using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Level Settings")]
    [SerializeField] private int levelNumber = 1;
    [SerializeField] private string levelTitle = "First Reflection";
    [TextArea(2, 4)]
    [SerializeField] private string levelObjective = "";
    [SerializeField] private float requiredIlluminationTime = 3.0f;

    public int LevelNumber => levelNumber;
    public string LevelTitle => levelTitle;
    public string LevelObjective => levelObjective;
    public float RequiredIlluminationTime => requiredIlluminationTime;

    public LevelState CurrentState { get; private set; } = LevelState.Playing;
    public LevelState StateBeforePause { get; private set; } = LevelState.Playing;
    public float CurrentProgress { get; private set; }
    public float ElapsedTime { get; private set; }
    public RadiationType LastDeathCause { get; private set; } = RadiationType.None;

    public bool IsGameplayActive =>
        CurrentState == LevelState.Playing || CurrentState == LevelState.Charging;

    public int TotalPlantCount => registeredPlants.Count;
    public int SatisfiedPlantCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < registeredPlants.Count; i++)
            {
                if (registeredPlants[i] != null && registeredPlants[i].IsSatisfied)
                    count++;
            }
            return count;
        }
    }

    public event Action<LevelState> OnStateChanged;

    private readonly List<ReactivePlant> registeredPlants = new List<ReactivePlant>();
    private LevelHUDController hud;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;

        if (levelNumber <= 0)
            levelNumber = LevelProgress.GetLevelNumberFromSceneName(SceneManager.GetActiveScene().name);

        LevelMetadata meta = LevelProgress.GetMetadata(levelNumber);
        if (string.IsNullOrWhiteSpace(levelTitle))
            levelTitle = meta.Title;
        if (string.IsNullOrWhiteSpace(levelObjective))
            levelObjective = meta.Objective;
    }

    private void Start()
    {
        GameAudioManager.EnsureExists().PlayGameplayMusic();
        hud = FindFirstObjectByType<LevelHUDController>();
        SetState(LevelState.Playing);
        FirstPersonCamera.LockCursor();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (CurrentState == LevelState.Paused)
                ResumeGame();
            else if (IsGameplayActive)
                PauseGame();
        }

        if (!IsGameplayActive)
            return;

        ElapsedTime += Time.deltaTime;

        bool allSatisfied = registeredPlants.Count > 0 && SatisfiedPlantCount == registeredPlants.Count;

        if (allSatisfied)
        {
            if (CurrentState != LevelState.Charging)
                SetState(LevelState.Charging);

            GameAudioManager.Instance?.SetPlantCharging(true);
            CurrentProgress += Time.deltaTime;

            if (CurrentProgress >= requiredIlluminationTime)
            {
                CurrentProgress = requiredIlluminationTime;
                CompleteLevel();
            }
        }
        else
        {
            if (CurrentState != LevelState.Playing)
                SetState(LevelState.Playing);

            GameAudioManager.Instance?.SetPlantCharging(false);
            CurrentProgress = Mathf.Max(0f, CurrentProgress - Time.deltaTime * 1.5f);
        }
    }

    public void ConfigureLevel(int number, string title, string objective, float chargeSeconds = 3.0f)
    {
        levelNumber = number;
        levelTitle = title;
        levelObjective = objective;
        requiredIlluminationTime = chargeSeconds;
    }

    public void RegisterPlant(ReactivePlant plant)
    {
        if (plant != null && !registeredPlants.Contains(plant))
            registeredPlants.Add(plant);
    }

    public void UnregisterPlant(ReactivePlant plant)
    {
        if (plant != null)
            registeredPlants.Remove(plant);
    }

    public void NotifyPlantStateChanged()
    {
        // Evaluated each frame in Update.
    }

    // Kept for backward compatibility with older scenes.
    public void SetPlantIlluminated(bool illuminated)
    {
        if (!IsGameplayActive)
            return;

        if (registeredPlants.Count == 0 && illuminated)
            SetState(LevelState.Charging);
    }

    public void PauseGame()
    {
        if (!IsGameplayActive)
            return;

        StateBeforePause = CurrentState;
        Time.timeScale = 0f;
        GameAudioManager.Instance?.StopAllGameplayLoops();
        SetState(LevelState.Paused);
        FirstPersonCamera.UnlockCursor();
    }

    public void ResumeGame()
    {
        if (CurrentState != LevelState.Paused)
            return;

        Time.timeScale = 1f;
        SetState(StateBeforePause == LevelState.Charging ? LevelState.Charging : LevelState.Playing);
        FirstPersonCamera.LockCursor();
    }

    public void TriggerRadiationDeath(RadiationType cause)
    {
        if (!IsGameplayActive)
            return;

        LastDeathCause = cause;
        Time.timeScale = 1f;
        GameAudioManager.Instance?.StopAllGameplayLoops();
        GameAudioManager.Instance?.PlayRadiationDeath();
        SetState(LevelState.Failed);
        FirstPersonCamera.UnlockCursor();
    }

    public void ForceWinForVerification()
    {
        CurrentProgress = requiredIlluminationTime;
        CompleteLevel();
    }

    private void CompleteLevel()
    {
        if (CurrentState == LevelState.Completed)
            return;

        Time.timeScale = 1f;
        GameAudioManager.Instance?.StopAllGameplayLoops();
        GameAudioManager.Instance?.PlayLevelComplete();

        if (levelNumber < LevelProgress.TotalLevels)
            LevelProgress.UnlockLevel(levelNumber + 1);

        SetState(LevelState.Completed);
        FirstPersonCamera.UnlockCursor();
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        GameAudioManager.Instance?.StopAllGameplayLoops();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadNextLevel()
    {
        Time.timeScale = 1f;
        GameAudioManager.Instance?.StopAllGameplayLoops();

        int nextNumber = levelNumber + 1;
        if (nextNumber <= LevelProgress.TotalLevels)
        {
            LevelMetadata next = LevelProgress.GetMetadata(nextNumber);
            SceneManager.LoadScene(next.SceneName);
        }
        else
        {
            LoadMainMenu();
        }
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        GameAudioManager.Instance?.StopAllGameplayLoops();
        SceneManager.LoadScene("MainMenu");
    }

    private void SetState(LevelState newState)
    {
        CurrentState = newState;
        OnStateChanged?.Invoke(newState);
        hud?.RefreshState(newState);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        if (Instance == this)
            Instance = null;
    }
}
