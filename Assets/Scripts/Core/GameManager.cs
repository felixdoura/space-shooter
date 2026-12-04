using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public enum GameState { Menu, Playing, Paused, GameOver }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public GameState CurrentState { get; private set; } = GameState.Menu;

    public UnityEvent OnGameStart = new UnityEvent();
    public UnityEvent OnGameOver = new UnityEvent();
    public UnityEvent OnGamePause = new UnityEvent();
    public UnityEvent OnGameResume = new UnityEvent();

    // Set by RestartGame so the reloaded scene skips the main menu.
    static bool startOnLoad;
    bool restarting;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Time.timeScale = 1f;
        Application.targetFrameRate = 60;
    }

    void Start()
    {
        if (startOnLoad)
        {
            startOnLoad = false;
            StartGame();
        }
    }

    void Update()
    {
        switch (CurrentState)
        {
            case GameState.Menu:
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) StartGame();
                break;
            case GameState.Playing:
            case GameState.Paused:
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) TogglePause();
                break;
            case GameState.GameOver:
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) RestartGame();
                break;
        }
    }

    public void StartGame()
    {
        if (CurrentState != GameState.Menu) return;
        CurrentState = GameState.Playing;
        Time.timeScale = 1f;
        if (ScoreManager.Instance != null) ScoreManager.Instance.ResetScore();
        OnGameStart.Invoke();
        if (WaveManager.Instance != null) WaveManager.Instance.StartWaves();
    }

    public void TriggerGameOver()
    {
        if (CurrentState == GameState.GameOver) return;
        CurrentState = GameState.GameOver;
        if (WaveManager.Instance != null) WaveManager.Instance.StopWaves();
        if (AudioManager.Instance != null) AudioManager.Instance.Play("GameOver");
        OnGameOver.Invoke();
    }

    public void TogglePause()
    {
        if (CurrentState == GameState.Playing)
        {
            CurrentState = GameState.Paused;
            Time.timeScale = 0f;
            OnGamePause.Invoke();
        }
        else if (CurrentState == GameState.Paused)
        {
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            OnGameResume.Invoke();
        }
    }

    public void RestartGame()
    {
        if (restarting) return;
        restarting = true;
        startOnLoad = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void BackToMenu()
    {
        if (restarting) return;
        restarting = true;
        startOnLoad = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public bool IsPlaying() => CurrentState == GameState.Playing;

    // Convenience for scripts that may run before or after the manager exists.
    public static bool Playing => Instance != null && Instance.IsPlaying();
}
