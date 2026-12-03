using System;
using System.Collections;
using System.Threading.Tasks;
using Minigames.SelfCheckoutGame.Backend;
using TMPro;
using UnityEngine;

public class SelfCheckoutGame : MinigameController
{
    private float _timer = 60f;
    private decimal _totalPrice = 0.0m;
    private int _score;
    private bool _timerRunning = false;
    private bool _winGame = false;
    private Coroutine _warnRoutine;

    [Header("Scanner UI components")]
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI totalPriceText;
    [SerializeField] private TextMeshProUGUI warnText;
    [SerializeField] private GameObject warnPanel;
    [SerializeField] private GameObject startButton;
    [SerializeField] private GameObject payButton;
    
    [Header("Game components")]
    [SerializeField] private SpawnManager spawnManager;
    [SerializeField] private GameObject scannerObject;

    [Header("UI components")]
    [SerializeField] private GameObject losePanel;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private TextMeshProUGUI scoreText;

    [Header("Backend")]
    [SerializeField] private int minigameId = 3;
    [SerializeField] private TextMeshProUGUI submitStatusText;
    
    [Header("Leaderboard")]
    [SerializeField] private Leaderboard leaderboard;
    [SerializeField] private int leaderboardSize = 10;
    
    private DateTime _startedAt;
    private bool _scoreSubmitted = false;
    private SelfCheckoutHighscores _highscores;
    
    private int ScannedCount = 0;
    private int TotalCount = 10;
    public event Action<int, string> ScannedItem;

    private void Awake()
    {
        _highscores = new SelfCheckoutHighscores(minigameId);
    }

    private void Update()
    {
        if (_timerRunning)
        {
            _timer -= Time.deltaTime;
            timerText.SetText("Timer: {0:0}", _timer);
            if (_timer <= 0f)
            {
                _timerRunning = false;
                _timer = 0f;
                timerText.SetText("Timer: {0:0}", _timer);
                EndGame();
            }
        }
    }

    public void NotifyScannedItem(int price, string productName)
    {
        ScannedCount++;
        ScannedItem?.Invoke(price, productName);
        _totalPrice += (price / 100m);
        totalPriceText.SetText("Total: " + _totalPrice +"€");
    }

    private void CalculateScore()
    {
        _score = Mathf.RoundToInt((_timer * 100f));
        Debug.Log($"Score : {_score}");
    }
    
    public void StartGame()
    {
        _startedAt = DateTime.UtcNow;
        _timerRunning = true;
        spawnManager.SpawnItems();
        startButton.SetActive(false);
        payButton.SetActive(true);
    }
    
    public void EndGame()
    {
        if (_warnRoutine != null) StopCoroutine(_warnRoutine);
        warnPanel.SetActive(false);
        scannerObject.SetActive(false);
        gameObject.GetComponent<DragObject>().enabled = false;
        
        if (_winGame)
        {
            scoreText.SetText("Score: {0}", _score);
            winPanel.SetActive(true);
        }
        else
        {
            losePanel.SetActive(true);
        }
    }
    
    public void CheckWinCondition()
    {
        if (!_timerRunning) return;
        
        if (ScannedCount >= TotalCount)
        {
            _timerRunning = false;
            _winGame = true;
            CalculateScore();
            EndGame();
            _ = SubmitAndShowLeaderboardAsync();
        }
        else
        {
            ShowWarnPanel(TotalCount - ScannedCount);
        }
    }

    private void ShowWarnPanel(int remaining)
    {
        warnText.SetText("{0} item(s) still not scanned!", remaining);
        
        if (_warnRoutine != null) StopCoroutine(_warnRoutine);
        _warnRoutine = StartCoroutine(WarnPanel());
    }

    private IEnumerator WarnPanel()
    {
        warnPanel.SetActive(true);
        yield return new WaitForSeconds(2f);
        warnPanel.SetActive(false);
        _warnRoutine = null;
    }

    private async Task SubmitScoreAsync()
    {
        if (_scoreSubmitted) return;

        int score = _score;
        DateTime endedAt = DateTime.UtcNow;

        SetSubmitStatus("Saving score...");
        try
        {
            _scoreSubmitted = await _highscores.SubmitAsync(score, _startedAt, endedAt);
            SetSubmitStatus(_scoreSubmitted ? "Score saved" : "Couldn't save score.");
        }
        catch (Exception e)
        {
            Debug.LogError($"Score submission threw: {e}");
            SetSubmitStatus("Couldn't save score.");
        }
    }

    private async Task SubmitAndShowLeaderboardAsync()
    {
        await SubmitScoreAsync();
        if (this == null) return;
        await ShowLeaderboardAsync();
    }

    private async Task ShowLeaderboardAsync()
    {
        leaderboard.ShowLoading();

        try
        {
            var top = await _highscores.GetTopAsync(leaderboardSize);
            if (this == null) return;

            if (top == null)
                leaderboard.ShowError("Couldn't load leaderboard.");
            else
                leaderboard.ShowEntries(top);
        }
        catch (Exception e)
        {
            Debug.LogError($"Leaderboard load threw: {e}");
            if (this != null) leaderboard.ShowError("Couldn't load leaderboard.");
        }
    }

    public void OnRetryClicked()
    {
        _ = SubmitAndShowLeaderboardAsync();
    }

    private void SetSubmitStatus(string status)
    {
        if (submitStatusText != null) submitStatusText.SetText(status);
    }
}
