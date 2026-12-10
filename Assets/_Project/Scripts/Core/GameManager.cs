using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns the current gameplay state and basic pause/restart actions.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public sealed class GameManager : MonoBehaviour
{
    public enum DifficultyLevel { Easy, Medium, Hard }

    private const string DifficultyPreferenceKey = "DontStare.Difficulty";

    public enum GameState
    {
        Playing,
        Paused,
        Resetting,
        LevelComplete,
        GameOver
    }

    [Header("Progress Reset")]
    [SerializeField, Min(0f)] private float resetDuration = 0.75f;
    [SerializeField] private GameObject resetEffectPrefab;
    [SerializeField, Min(0f)] private float resetEffectLifetime = 3f;

    [Header("Respawn Recovery")]
    [SerializeField, Min(0f)] private float respawnProtectionDuration = 3f;
    [SerializeField, Min(1f)] private float respawnSafetyRadius = 10f;

    [Header("Level Defaults")]
    [SerializeField] private string startingCheckpointName = "Starting Area";

    public static GameManager Instance { get; private set; }

    public GameState CurrentState { get; private set; } = GameState.Playing;
    public DifficultyLevel CurrentDifficulty { get; private set; } = DifficultyLevel.Medium;
    public float MonsterSpawnIntervalSeconds => CurrentDifficulty switch
    {
        DifficultyLevel.Easy => 90f,
        DifficultyLevel.Hard => 30f,
        _ => 60f
    };
    public bool IsPlayerRespawnProtected => GetIsPlayerRespawnProtected();

    /// <summary>Raised whenever the game enters or leaves a state.</summary>
    public event Action<GameState> StateChanged;

    /// <summary>Raised when a hazard requests a checkpoint reset.</summary>
    public event Action ProgressReset;

    /// <summary>Raised when the player reaches a checkpoint.</summary>
    public event Action<string> CheckpointReached;

    /// <summary>Raised once when the level exit is reached.</summary>
    public event Action LevelCompleted;

    /// <summary>Raised when a system explicitly ends the current attempt.</summary>
    public event Action GameOverReached;

    public string CurrentCheckpointName { get; private set; }
    public float Progress { get; private set; }
    private float respawnProtectionEndsAt;
    private Vector3 respawnSafetyCenter;
    private PlayerController respawnProtectedPlayer;
    private bool hasRespawnSafetyZone;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Only one GameManager should be active in a scene.", this);
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;
        CurrentDifficulty = (DifficultyLevel)Mathf.Clamp(
            PlayerPrefs.GetInt(DifficultyPreferenceKey, (int)DifficultyLevel.Medium),
            (int)DifficultyLevel.Easy, (int)DifficultyLevel.Hard);
        CurrentCheckpointName = GetStartingCheckpointName();
    }

    /// <summary>Sets and remembers the difficulty selected before starting a run.</summary>
    public void SetDifficulty(DifficultyLevel difficulty)
    {
        CurrentDifficulty = (DifficultyLevel)Mathf.Clamp((int)difficulty,
            (int)DifficultyLevel.Easy, (int)DifficultyLevel.Hard);
        PlayerPrefs.SetInt(DifficultyPreferenceKey, (int)CurrentDifficulty);
        PlayerPrefs.Save();
    }

    /// <summary>Pauses or resumes gameplay. A pause menu can call this later.</summary>
    public void SetPaused(bool paused)
    {
        if (CurrentState == GameState.Resetting || CurrentState == GameState.LevelComplete || CurrentState == GameState.GameOver)
        {
            return;
        }

        GameState nextState = paused ? GameState.Paused : GameState.Playing;
        SetState(nextState);
    }

    /// <summary>Begins a single reset and notifies listeners such as PlayerController.</summary>
    public bool RequestProgressReset(Vector3 effectPosition)
    {
        if (CurrentState != GameState.Playing || IsPlayerRespawnProtected)
        {
            return false;
        }

        SetState(GameState.Resetting);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayProgressReset();
        }

        SpawnResetEffect(effectPosition);
        ProgressReset?.Invoke();
        StartCoroutine(CompleteProgressReset());
        return true;
    }

    /// <summary>Records a checkpoint and notifies future HUD listeners.</summary>
    public void NotifyCheckpointReached(string checkpointName, float progress)
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        CurrentCheckpointName = checkpointName;
        Progress = Mathf.Clamp01(progress);
        CheckpointReached?.Invoke(checkpointName);
    }

    /// <summary>Clears checkpoint and level progress for a newly generated maze attempt.</summary>
    public void ResetProgressForNewRun()
    {
        respawnProtectionEndsAt = 0f;
        hasRespawnSafetyZone = false;
        respawnProtectedPlayer = null;
        CurrentCheckpointName = GetStartingCheckpointName();
        Progress = 0f;
        CheckpointReached?.Invoke(CurrentCheckpointName);
    }

    /// <summary>Protects a player around their checkpoint spawn until they have moved clear.</summary>
    public void RegisterRespawnSafetyZone(PlayerController player, Vector3 position)
    {
        respawnProtectedPlayer = player;
        respawnSafetyCenter = position;
        hasRespawnSafetyZone = player != null;
    }

    /// <summary>Marks the current level complete and pauses gameplay.</summary>
    public bool CompleteLevel()
    {
        if (CurrentState != GameState.Playing)
        {
            return false;
        }

        Progress = 1f;
        SetState(GameState.LevelComplete);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayLevelComplete();
        }

        LevelCompleted?.Invoke();
        return true;
    }

    /// <summary>Opens the game-over state for systems that end an attempt.</summary>
    public bool TriggerGameOver()
    {
        if (CurrentState != GameState.Playing)
        {
            return false;
        }

        SetState(GameState.GameOver);
        GameOverReached?.Invoke();
        return true;
    }

    /// <summary>Reloads the currently open scene.</summary>
    public void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void SetState(GameState nextState)
    {
        if (CurrentState == nextState)
        {
            return;
        }

        CurrentState = nextState;
        Time.timeScale = nextState == GameState.Paused || nextState == GameState.LevelComplete ||
                         nextState == GameState.GameOver ? 0f : 1f;
        StateChanged?.Invoke(CurrentState);
    }

    private IEnumerator CompleteProgressReset()
    {
        yield return new WaitForSecondsRealtime(resetDuration);
        respawnProtectionEndsAt = Time.unscaledTime + respawnProtectionDuration;
        SetState(GameState.Playing);
    }

    private bool GetIsPlayerRespawnProtected()
    {
        bool recoveryTimeActive = Time.unscaledTime < respawnProtectionEndsAt;
        bool playerStillInSafetyZone = hasRespawnSafetyZone && respawnProtectedPlayer != null &&
            (respawnProtectedPlayer.transform.position - respawnSafetyCenter).sqrMagnitude <
            respawnSafetyRadius * respawnSafetyRadius;

        if (recoveryTimeActive || playerStillInSafetyZone)
        {
            return true;
        }

        hasRespawnSafetyZone = false;
        respawnProtectedPlayer = null;
        return false;
    }

    private void SpawnResetEffect(Vector3 position)
    {
        if (resetEffectPrefab == null)
        {
            return;
        }

        GameObject effect = Instantiate(resetEffectPrefab, position, Quaternion.identity);
        if (resetEffectLifetime > 0f)
        {
            Destroy(effect, resetEffectLifetime);
        }
    }

    private string GetStartingCheckpointName()
    {
        return string.IsNullOrWhiteSpace(startingCheckpointName)
            ? "Starting Area"
            : startingCheckpointName.Trim();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }
}
