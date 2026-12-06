using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject menuPanel;
    public GameObject hudPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;

    [Header("HUD")]
    public Text scoreText;
    public Text multiplierText;
    public Text waveText;
    public Text livesText;
    public Text weaponText;
    public Text bannerText;
    public GameObject bossBar;
    public RectTransform bossBarFill;

    [Header("Menu")]
    public Text menuHighScoreText;

    [Header("Game Over")]
    public Text finalScoreText;
    public Text highScoreText;
    public GameObject newHighScoreLabel;

    [Header("Touch / portrait")]
    public Text menuControlsText;
    public Text pauseHintText;
    public Text gameOverHintText;
    public Button pauseButton;

    [Header("Buttons")]
    public Button startButton;
    public Button resumeButton;
    public Button restartButton;
    public Button menuButton;

    public float bannerDuration = 1.8f;

    float bannerTimer;
    CanvasScaler scaler;
    bool? lastTouchMode;
    bool? lastPortrait;

    const string DesktopControls = "MOVE  WASD / ARROWS      SHOOT  SPACE / CLICK      PAUSE  P / ESC\n\nPRESS ENTER TO START";
    const string TouchControls = "DRAG ANYWHERE TO MOVE\nAUTO-FIRE WHILE TOUCHING\n\nTAP PLAY TO START";

    void Start()
    {
        var score = ScoreManager.Instance;
        if (score != null)
        {
            score.OnScoreChanged.AddListener(UpdateScore);
            score.OnMultiplierChanged.AddListener(UpdateMultiplier);
        }

        if (WaveManager.Instance != null) WaveManager.Instance.OnWaveStart.AddListener(ShowWaveBanner);
        if (PlayerController.Instance != null) PlayerController.Instance.OnLivesChanged.AddListener(UpdateLives);

        var game = GameManager.Instance;
        if (game != null)
        {
            game.OnGameStart.AddListener(ShowHUD);
            game.OnGameOver.AddListener(ShowGameOver);
            game.OnGamePause.AddListener(() => SetActive(pausePanel, true));
            game.OnGameResume.AddListener(() => SetActive(pausePanel, false));
        }

        if (startButton != null) startButton.onClick.AddListener(() => { ClearSelection(); if (GameManager.Instance != null) GameManager.Instance.StartGame(); });
        if (resumeButton != null) resumeButton.onClick.AddListener(() => { ClearSelection(); if (GameManager.Instance != null) GameManager.Instance.TogglePause(); });
        if (restartButton != null) restartButton.onClick.AddListener(() => { ClearSelection(); if (GameManager.Instance != null) GameManager.Instance.RestartGame(); });
        if (menuButton != null) menuButton.onClick.AddListener(() => { ClearSelection(); if (GameManager.Instance != null) GameManager.Instance.BackToMenu(); });
        if (pauseButton != null) pauseButton.onClick.AddListener(() => { ClearSelection(); if (GameManager.Instance != null) GameManager.Instance.TogglePause(); });

        scaler = GetComponent<CanvasScaler>();
        RefreshLayout();

        if (game != null && game.IsPlaying()) ShowHUD();
        else ShowMenu();
    }

    void Update()
    {
        RefreshLayout();

        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.unscaledDeltaTime;
            if (bannerTimer <= 0f) SetActive(bannerText != null ? bannerText.gameObject : null, false);
        }

        if (hudPanel != null && hudPanel.activeSelf)
        {
            var player = PlayerController.Instance;
            if (weaponText != null && player != null && player.Weapon != null)
                weaponText.text = "WEAPON  " + player.Weapon.Mode.ToString().ToUpperInvariant();

            var boss = WaveManager.Instance != null ? WaveManager.Instance.ActiveBoss : null;
            SetActive(bossBar, boss != null);
            if (boss != null && bossBarFill != null)
            {
                float t = Mathf.Clamp01(boss.CurrentHealth / (float)Mathf.Max(1, boss.MaxHealthScaled));
                bossBarFill.localScale = new Vector3(t, 1f, 1f);
            }
        }
    }

    // Adapts texts to touch screens and the canvas scale to portrait screens. A PC in landscape keeps the original layout.
    void RefreshLayout()
    {
        bool touch = PlayerController.TouchMode;
        if (lastTouchMode != touch)
        {
            lastTouchMode = touch;
            if (menuControlsText != null) menuControlsText.text = touch ? TouchControls : DesktopControls;
            if (pauseHintText != null) pauseHintText.text = touch ? "TAP RESUME TO CONTINUE" : "P / ESC TO RESUME";
            if (gameOverHintText != null) gameOverHintText.gameObject.SetActive(!touch);
        }

        if (pauseButton != null)
        {
            bool show = touch && hudPanel != null && hudPanel.activeSelf;
            if (pauseButton.gameObject.activeSelf != show) pauseButton.gameObject.SetActive(show);
        }

        bool portrait = Screen.height > Screen.width;
        if (scaler != null && lastPortrait != portrait)
        {
            lastPortrait = portrait;
            scaler.referenceResolution = portrait ? new Vector2(700f, 1120f) : new Vector2(960f, 600f);
            scaler.matchWidthOrHeight = portrait ? 0f : 0.5f;
        }
    }

    public void ShowMenu()
    {
        SetActive(menuPanel, true);
        SetActive(hudPanel, false);
        SetActive(pausePanel, false);
        SetActive(gameOverPanel, false);
        if (menuHighScoreText != null && ScoreManager.Instance != null)
            menuHighScoreText.text = "BEST  " + ScoreManager.Instance.HighScore.ToString("N0");
    }

    public void ShowHUD()
    {
        SetActive(menuPanel, false);
        SetActive(hudPanel, true);
        SetActive(pausePanel, false);
        SetActive(gameOverPanel, false);
        SetActive(bossBar, false);
        if (bannerText != null) bannerText.gameObject.SetActive(false);

        var score = ScoreManager.Instance;
        UpdateScore(score != null ? score.CurrentScore : 0);
        UpdateMultiplier(score != null ? score.Multiplier : 1);
        UpdateLives(PlayerController.Instance != null ? PlayerController.Instance.CurrentLives : 0);
        if (waveText != null) waveText.text = "";
    }

    void ShowGameOver()
    {
        SetActive(hudPanel, false);
        SetActive(pausePanel, false);
        SetActive(gameOverPanel, true);

        var score = ScoreManager.Instance;
        if (score == null) return;
        if (finalScoreText != null) finalScoreText.text = score.CurrentScore.ToString("N0");
        if (highScoreText != null) highScoreText.text = "BEST  " + score.HighScore.ToString("N0");
        SetActive(newHighScoreLabel, score.BeatHighScoreThisRun && score.CurrentScore > 0);
    }

    void UpdateScore(int value)
    {
        if (scoreText != null) scoreText.text = value.ToString("N0");
    }

    void UpdateMultiplier(int value)
    {
        if (multiplierText != null) multiplierText.text = value > 1 ? "x" + value : "";
    }

    void UpdateLives(int lives)
    {
        if (livesText != null) livesText.text = "SHIPS  " + lives;
    }

    void ShowWaveBanner(int wave)
    {
        if (waveText != null) waveText.text = "WAVE " + wave;
        if (bannerText == null) return;
        string waveName = WaveManager.Instance != null ? WaveManager.Instance.CurrentWaveName : "";
        bannerText.text = "WAVE " + wave + (string.IsNullOrEmpty(waveName) ? "" : "\n<size=22>" + waveName.ToUpperInvariant() + "</size>");
        bannerText.gameObject.SetActive(true);
        bannerTimer = bannerDuration;
    }

    static void SetActive(GameObject go, bool value)
    {
        if (go != null && go.activeSelf != value) go.SetActive(value);
    }

    static void ClearSelection()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}
