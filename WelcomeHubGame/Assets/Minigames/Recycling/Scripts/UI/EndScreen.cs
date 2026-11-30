using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>End screen: stars, score, counts, pantti lunches and the "You learned" list (§7.3).</summary>
    public sealed class EndScreen : MonoBehaviour
    {
        private static readonly Color StarOn = new Color(1f, 0.78f, 0.15f);
        private static readonly Color StarOff = new Color(0.80f, 0.80f, 0.80f);

        private TextMeshProUGUI _title;
        private string _normalTitle = "";
        private string _failedTitle = "";
        private Image[] _stars;
        private TextMeshProUGUI _score;
        private TextMeshProUGUI _stats;
        private TextMeshProUGUI _money;
        private TextMeshProUGUI _learned;
        private float _lunchPrice;
        private RecyclingGameManager _manager;

        /// <summary>Raised by the Play again button.</summary>
        public event Action PlayAgainClicked;
        /// <summary>Raised by the Back to map button.</summary>
        public event Action BackToMapClicked;

        /// <summary>Assigns the widgets.</summary>
        public void Setup(TextMeshProUGUI title, string normalTitle, string failedTitle, Image[] stars,
            TextMeshProUGUI score, TextMeshProUGUI stats, TextMeshProUGUI money, TextMeshProUGUI learned,
            Button playAgain, Button backToMap, float lunchPrice)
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
            playAgain.onClick.AddListener(() => PlayAgainClicked?.Invoke());
            backToMap.onClick.AddListener(() => BackToMapClicked?.Invoke());
        }

        /// <summary>Subscribes to <paramref name="manager"/> events.</summary>
        public void Bind(RecyclingGameManager manager)
        {
            _manager = manager;
            manager.OnRoundEnded += Populate;
            manager.OnStateChanged += HandleState;
            HandleState(manager.State);
        }

        private void Populate(RoundResult result)
        {
            _title.text = result.InspectionFailed ? _failedTitle : _normalTitle;

            for (int i = 0; i < _stars.Length; i++)
                _stars[i].color = i < result.Stars ? StarOn : StarOff;

            _score.text = $"Score {result.Score}";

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
        }

        private void HandleState(GameState state) => gameObject.SetActive(state == GameState.Ended);

        private void OnDestroy()
        {
            if (_manager == null) return;
            _manager.OnRoundEnded -= Populate;
            _manager.OnStateChanged -= HandleState;
        }
    }
}
