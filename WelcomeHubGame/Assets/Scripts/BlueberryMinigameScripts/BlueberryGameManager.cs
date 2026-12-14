using UnityEngine;
using TMPro; // used instead of UnityEngine.UI.Text for nicer text rendering
using System.Collections.Generic;

public class BlueberryGameManager : MonoBehaviour
{
    public static BlueberryGameManager Instance;

    [System.Serializable]
    public class LevelConfig
    {
        public string levelName = "Level";
        public GameObject content;      // root GameObject holding this level's platforms/bushes/rocks (SetActive toggled per level)
        public Transform spawnPoint;    // where the player appears when this level (re)starts
        public int targetScore = 35;    // berries needed to clear this level
        public float totalTime = 60f;   // seconds allowed for this level
    }

    [Header("Levels")]
    public LevelConfig[] levels;

    [Header("Penalty")]
    public int badBerryScorePenalty = 5; // each bad berry eaten takes this many berries away from the ones already collected

    [Header("Highscore (same 0-1000 scale as the Hiking minigame)")]
    [Tooltip("Points for the whole game. Each level gets an equal share: half for berries, half for time left.")]
    public int maxRunPoints = 1000;

    // sprites for artists, if empty the game draws it with code (sizes are in README_Blueberry.md)
    [Header("Art (optional)")]
    public Sprite skySprite;
    public Sprite sunSprite;
    public Sprite[] cloudSprites;
    public Sprite farHillsSprite;
    public Sprite nearHillsSprite;
    public Sprite grassSprite;
    public Sprite undergroundSprite; // set Mesh Type to Full Rect, it is tiled
    public Sprite berryDotsSprite;   // same size as bush_world.png

    [Header("Player")]
    [SerializeField] private Rigidbody2D playerRb; // teleported to each level's spawn point, velocity reset on (re)load

    [Header("UI References")]
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private GameObject resultPanel;       // shown when a level attempt fails (time runs out) — its Retry button is wired to RestartGame()
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private GameObject gameCompletePanel; // shown ONLY after the LAST level is cleared — separate from resultPanel

    private int currentLevelIndex = 0;
    private float currentTime;
    private int currentScore;
    private int currentTargetScore;
    private bool isGameOver;
    private bool gameWon;
    private int penaltyCount;

    // Highscore run state. A "run" starts at Level 1 and ends when the time runs out or the last level is cleared.
    // "Try Again" continues the same run from the failed level (cleared levels keep their points);
    // "Play Again" starts a new run.
    private float clearedLevelPoints;
    private System.DateTime runStartedAt;

    // Read by EndScreen.cs
    public int RunScore { get; private set; }
    public enum SubmitStatus { None, Sending, Sent, Failed }
    public SubmitStatus ScoreSubmitStatus { get; private set; }
    public List<BlueberryHighscores.Entry> TopScores { get; private set; } // null while loading / on error
    public bool TopScoresLoaded { get; private set; } // true once the top-list request finished (TopScores may still be null on error)
    public int SubmitVersion { get; private set; } // increments when status or top list changes
    private int submitToken; // ignores answers from an older submit if a new run ended meanwhile

    // Read-only state for the HUD / pause menu (GameHud.cs, PauseMenu.cs)
    public float TimeRemaining => currentTime;
    public float TimeTotal => (levels != null && currentLevelIndex < levels.Length) ? levels[currentLevelIndex].totalTime : 0f;
    public int Score => currentScore;
    public int TargetScore => currentTargetScore;
    public int LevelIndex => currentLevelIndex;
    public int LevelCount => levels != null ? levels.Length : 0;
    public bool IsGameOver => isGameOver;
    public bool GameWon => gameWon; // true once the LAST level has been cleared
    public int PenaltyCount => penaltyCount; // increments on every bad berry (the HUD watches it to play the "lost berries" effect)

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (resultPanel) resultPanel.SetActive(false);
        if (gameCompletePanel) gameCompletePanel.SetActive(false);

        if (levels == null || levels.Length == 0)
        {
            Debug.LogError($"[{nameof(BlueberryGameManager)}] No levels configured in the Inspector — nothing to play.", this);
            return;
        }

        StartNewRun();
        LoadLevel(0);
    }

    void Update()
    {
        if (isGameOver) return;

        currentTime -= Time.deltaTime;
        if (currentTime <= 0)
        {
            currentTime = 0;
            EndLevelFail("Time is up! Try again.");
        }
        UpdateUI();
    }

    public void AddGoodBerry()
    {
        if (isGameOver) return;
        currentScore++;
        CheckWin();
        UpdateUI();
    }

    public void AddBadBerryPenalty()
    {
        if (isGameOver) return;
        // A bad berry takes berries away from the ones already collected (never below zero);
        // the target stays the same.
        currentScore = Mathf.Max(0, currentScore - badBerryScorePenalty);
        penaltyCount++;
        UpdateUI();
    }

    private void CheckWin()
    {
        if (currentScore < currentTargetScore) return;

        clearedLevelPoints += LevelPoints(1f, currentTime / Mathf.Max(0.01f, TimeTotal));

        if (currentLevelIndex >= levels.Length - 1)
            EndGameComplete();
        else
            LoadLevel(currentLevelIndex + 1);
    }

    // Activates only this level's content, resets its bushes, respawns the player at its
    // spawn point, and resets the timer/score/target for a fresh attempt. Used both to
    // advance to the next level and to retry the current one after a failed attempt.
    // Nothing here loads a new Unity scene — every level lives in this same scene and is
    // just toggled active/inactive.
    private void LoadLevel(int index)
    {
        currentLevelIndex = index;
        LevelConfig level = levels[index];

        foreach (LevelConfig lvl in levels)
            if (lvl.content) lvl.content.SetActive(false);
        if (level.content) level.content.SetActive(true);

        if (level.content)
        {
            // SetActive doesn't re-run Start(), so bushes need an explicit reset for a clean attempt
            foreach (Bush bush in level.content.GetComponentsInChildren<Bush>(true))
                bush.ResetBush();
        }

        if (playerRb)
        {
            playerRb.linearVelocity = Vector2.zero;
            if (level.spawnPoint) playerRb.position = level.spawnPoint.position;
        }

        currentTargetScore = level.targetScore;
        currentTime = level.totalTime;
        currentScore = 0;
        isGameOver = false;
        gameWon = false;

        if (resultPanel) resultPanel.SetActive(false);
        if (gameCompletePanel) gameCompletePanel.SetActive(false);

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (timeText) timeText.text = $"Time: {Mathf.CeilToInt(currentTime)}s";
        if (scoreText) scoreText.text = $"Berries: {currentScore} / {currentTargetScore}";
        if (levelText && levels != null && levels.Length > 0)
            levelText.text = $"Level {currentLevelIndex + 1} / {levels.Length}";
    }

    // ------------------------------------------------------------------ highscore

    private void StartNewRun()
    {
        clearedLevelPoints = 0f;
        runStartedAt = System.DateTime.UtcNow;
    }

    // Share of maxRunPoints for one level: half for berry progress (0..1), half for time left (0..1).
    private float LevelPoints(float berryProgress, float timeLeftFraction)
    {
        float perLevel = (float)maxRunPoints / Mathf.Max(1, LevelCount);
        return perLevel * 0.5f * Mathf.Clamp01(berryProgress) + perLevel * 0.5f * Mathf.Clamp01(timeLeftFraction);
    }

    private async void SubmitRun(int score)
    {
        int token = ++submitToken;
        RunScore = score;
        ScoreSubmitStatus = SubmitStatus.Sending;
        TopScores = null;
        TopScoresLoaded = false;
        SubmitVersion++;

        bool ok = await BlueberryHighscores.SubmitAsync(score, runStartedAt, System.DateTime.UtcNow);
        if (this == null || token != submitToken) return; // scene was left / a newer run ended while waiting
        ScoreSubmitStatus = ok ? SubmitStatus.Sent : SubmitStatus.Failed;
        SubmitVersion++;

        List<BlueberryHighscores.Entry> top = await BlueberryHighscores.GetTopAsync(5);
        if (this == null || token != submitToken) return;
        TopScores = top;
        TopScoresLoaded = true;
        SubmitVersion++;
    }

    private void EndLevelFail(string message)
    {
        isGameOver = true;
        gameWon = false;
        // Run ends here: cleared levels + berry progress on the failed one (no time bonus)
        float progress = currentTargetScore > 0 ? (float)currentScore / currentTargetScore : 0f;
        SubmitRun(Mathf.RoundToInt(clearedLevelPoints + LevelPoints(progress, 0f)));
        if (EndScreen.Instance != null) return; // the styled end screen takes over (EndScreen.cs)
        if (resultPanel)
        {
            resultPanel.SetActive(true);
            if (resultText) resultText.text = message;
        }
    }

    private void EndGameComplete()
    {
        isGameOver = true;
        gameWon = true;
        SubmitRun(Mathf.RoundToInt(clearedLevelPoints));
        if (EndScreen.Instance != null) return; // the styled end screen takes over (EndScreen.cs)
        if (gameCompletePanel) gameCompletePanel.SetActive(true);
    }

    // Wired to the Retry button on resultPanel — retries the SAME level from scratch (not the whole game).
    public void RestartGame()
    {
        LoadLevel(currentLevelIndex);
    }

    // Optional: wire to a "Play Again" button on gameCompletePanel to replay from Level 1.
    public void RestartFullGame()
    {
        StartNewRun();
        LoadLevel(0);
    }
}
