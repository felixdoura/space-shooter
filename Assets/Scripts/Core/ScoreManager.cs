using UnityEngine;
using UnityEngine.Events;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    public int CurrentScore { get; private set; }
    public int HighScore { get; private set; }
    public int Multiplier { get; private set; } = 1;
    public bool BeatHighScoreThisRun { get; private set; }

    [Header("Settings")]
    public int killsPerMultiplierStep = 10;
    public int maxMultiplier = 8;

    public UnityEvent<int> OnScoreChanged = new UnityEvent<int>();
    public UnityEvent<int> OnMultiplierChanged = new UnityEvent<int>();
    public UnityEvent<int> OnHighScoreBeaten = new UnityEvent<int>();

    const string HighScoreKey = "SpaceShooter.HighScore";
    int killStreak;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        HighScore = PlayerPrefs.GetInt(HighScoreKey, 0);
    }

    // Points from a kill: multiplied, and they build the kill streak.
    public void AddKill(int basePoints)
    {
        killStreak++;
        if (killStreak % killsPerMultiplierStep == 0) SetMultiplier(Multiplier + 1);
        Add(basePoints * Multiplier);
    }

    // Flat points (pickups, bonuses).
    public void AddBonus(int points) => Add(points);

    void Add(int points)
    {
        CurrentScore += points;
        if (CurrentScore > HighScore)
        {
            HighScore = CurrentScore;
            PlayerPrefs.SetInt(HighScoreKey, HighScore);
            if (!BeatHighScoreThisRun)
            {
                BeatHighScoreThisRun = true;
                OnHighScoreBeaten.Invoke(HighScore);
            }
        }
        OnScoreChanged.Invoke(CurrentScore);
    }

    public void ResetMultiplier()
    {
        killStreak = 0;
        SetMultiplier(1);
    }

    void SetMultiplier(int value)
    {
        int clamped = Mathf.Clamp(value, 1, maxMultiplier);
        if (clamped == Multiplier) return;
        Multiplier = clamped;
        OnMultiplierChanged.Invoke(Multiplier);
    }

    public void ResetScore()
    {
        CurrentScore = 0;
        killStreak = 0;
        BeatHighScoreThisRun = false;
        Multiplier = 1;
        OnMultiplierChanged.Invoke(1);
        OnScoreChanged.Invoke(0);
    }

    void OnApplicationQuit() => PlayerPrefs.Save();
}
