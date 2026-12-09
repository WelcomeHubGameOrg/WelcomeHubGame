using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using global::Minigames.Backend;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// End screen: stars, score, counts, pantti lunches, the "You learned" list and, when the minigame has a
    /// backend id, the online top scores (§7.3).
    /// </summary>
    public sealed class EndScreen : MonoBehaviour
    {
        private static readonly Color StarOn = new Color(1f, 0.78f, 0.15f);
        private static readonly Color StarOff = new Color(0.80f, 0.80f, 0.80f);
        private const float StarDelay = 0.35f;
        private const float StarStep = 0.28f;
        private const float StarPop = 0.4f;
        private const float ScoreCountTime = 0.9f;
        private const float RevealEnd = StarDelay + 3f * StarStep + StarPop + ScoreCountTime;
        private const string BoardTitle = "<b>Top scores</b>";
        private const int MaxNameLength = 16;

        private TextMeshProUGUI _title;
        private string _normalTitle = "";
        private string _failedTitle = "";
        private Image[] _stars;
        private TextMeshProUGUI _score;
        private TextMeshProUGUI _stats;
        private TextMeshProUGUI _money;
        private TextMeshProUGUI _learned;
        private TextMeshProUGUI _board;
        private int _starsEarned;
        private int _finalScore;
        private float _reveal;
        private float _lunchPrice;
        private RecyclingGameManager _manager;

        /// <summary>Raised by the Play again button.</summary>
        public event Action PlayAgainClicked;
        /// <summary>Raised by the Back to map button.</summary>
        public event Action BackToMapClicked;

        /// <summary>Assigns the widgets.</summary>
        public void Setup(TextMeshProUGUI title, string normalTitle, string failedTitle, Image[] stars,
            TextMeshProUGUI score, TextMeshProUGUI stats, TextMeshProUGUI money, TextMeshProUGUI learned,
            Button playAgain, Button backToMap, float lunchPrice, TextMeshProUGUI board = null)
        {
            _title = title;
            _normalTitle = normalTitle;
            _failedTitle = failedTitle;
            _stars = stars;
            _score = score;
            _stats = stats;
            _money = money;
            _learned = learned;
            _lunchPrice = lunchPrice;
            _board = board;
            playAgain.onClick.AddListener(() => PlayAgainClicked?.Invoke());
            backToMap.onClick.AddListener(() => BackToMapClicked?.Invoke());
        }

        /// <summary>Subscribes to <paramref name="manager"/> events.</summary>
        public void Bind(RecyclingGameManager manager)
        {
            _manager = manager;
            manager.OnRoundEnded += Populate;
            manager.OnHighscoresLoaded += ShowHighscores;
            manager.OnStateChanged += HandleState;
            HandleState(manager.State);
        }

        private void Populate(RoundResult result)
        {
            _title.text = result.InspectionFailed ? _failedTitle : _normalTitle;

            for (int i = 0; i < _stars.Length; i++)
                _stars[i].color = i < result.Stars ? StarOn : StarOff;

            // Update reveals the stars one by one and counts the score up.
            _starsEarned = result.Stars;
            _finalScore = result.Score;
            _reveal = 0f;
            ApplyReveal();

            _stats.text = $"Correct {result.Correct}   ·   Wrong {result.Wrong}   ·   Missed {result.Missed}" +
                          $"   ·   of {result.Handled} items";

            var inv = CultureInfo.InvariantCulture;
            string lunchWord = result.Lunches == 1 ? "lunch" : "lunches";
            // Always explain the lunch price; in cents to avoid float rounding (e.g. 3.85 - 2.95).
            int moneyCents = Mathf.RoundToInt(result.Money * 100f);
            int priceCents = Mathf.RoundToInt(_lunchPrice * 100f);
            string price = (priceCents / 100f).ToString("0.00", inv);
            string detail = result.Lunches == 0
                ? $"€{((priceCents - moneyCents) / 100f).ToString("0.00", inv)} more to go!"
                : $"€{((moneyCents - result.Lunches * priceCents) / 100f).ToString("0.00", inv)} left over";
            _money.text = $"Pantti collected: €{result.Money.ToString("0.00", inv)}\n" +
                          $"That's <b>{result.Lunches}</b> student {lunchWord}!\n" +
                          $"<size=85%>(One student lunch costs €{price}, {detail})</size>";

            var sb = new StringBuilder();
            if (result.Learned.Count == 0)
            {
                sb.Append("<b>Perfect sorting!</b> Nothing to correct this time.");
            }
            else
            {
                sb.Append("<b>You learned</b>");
                foreach (var line in result.Learned)
                    sb.Append("\n• ").Append(line);
            }
            _learned.text = sb.ToString();

            if (_board != null) _board.text = BoardTitle + "\nLoading…";
        }

        private void ShowHighscores(IReadOnlyList<HighscoreEntry> entries)
        {
            if (_board == null) return;

            var sb = new StringBuilder(BoardTitle);
            if (entries == null)
            {
                sb.Append("\nNot available right now.");
            }
            else if (entries.Count == 0)
            {
                sb.Append("\nNo scores yet. Be the first!");
            }
            else
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    var entry = entries[i];
                    string line = $"{i + 1}. {CleanName(entry.PlayerName)}  {entry.Score}";
                    sb.Append('\n').Append(entry.IsCurrentPlayer ? $"<b>{line} (you)</b>" : line);
                }
            }
            _board.text = sb.ToString();
        }

        // Player names come from the backend: keep them short and stop them from acting as rich-text tags.
        private static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "?";
            name = name.Replace('<', '(').Replace('>', ')');
            return name.Length > MaxNameLength ? name.Substring(0, MaxNameLength) + "…" : name;
        }

        private void HandleState(GameState state) => gameObject.SetActive(state == GameState.Ended);

        private void Update()
        {
            if (_reveal >= RevealEnd) return;
            _reveal += Time.unscaledDeltaTime;
            ApplyReveal();
        }

        private void ApplyReveal()
        {
            for (int i = 0; i < _stars.Length; i++)
            {
                // Earned stars pop in one after another; the others are simply there, grey.
                float t = i < _starsEarned ? (_reveal - StarDelay - i * StarStep) / StarPop : 1f;
                float scale = t <= 0f ? 0f : Mathf.LerpUnclamped(0f, 1f, Ease.OutBack(t));
                _stars[i].rectTransform.localScale = Vector3.one * scale;
            }

            int shown = Mathf.RoundToInt(_finalScore * Ease.OutCubic(_reveal / ScoreCountTime));
            _score.text = $"Score {shown}";
        }

        private void OnDestroy()
        {
            if (_manager == null) return;
            _manager.OnRoundEnded -= Populate;
            _manager.OnHighscoresLoaded -= ShowHighscores;
            _manager.OnStateChanged -= HandleState;
        }
    }
}
