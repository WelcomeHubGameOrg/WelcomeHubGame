using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Top bar: timer, score, combo, pantti money and pause button. Only listens to manager events.
    /// The captions ("Inspection in", "Pantti") are separate labels made by the UI builder.
    /// </summary>
    public sealed class HUDController : MonoBehaviour
    {
        private static readonly Color NormalTimeColor = Color.white;
        private static readonly Color LowTimeColor = new Color(1f, 0.45f, 0.40f);

        private TextMeshProUGUI _timer;
        private TextMeshProUGUI _score;
        private TextMeshProUGUI _combo;
        private TextMeshProUGUI _money;
        private static readonly Color MessLow = new Color(0.35f, 0.75f, 0.40f);
        private static readonly Color MessMid = new Color(0.95f, 0.75f, 0.20f);
        private static readonly Color MessHigh = new Color(0.90f, 0.25f, 0.22f);

        private RecyclingGameManager _manager;
        private float _rushDuration;
        private Image _messFill;

        /// <summary>Raised when the pause button is clicked.</summary>
        public event Action PauseClicked;

        /// <summary>Assigns the HUD widgets.</summary>
        public void Setup(TextMeshProUGUI timer, TextMeshProUGUI score, TextMeshProUGUI combo,
            TextMeshProUGUI money, Button pauseButton, Image messFill)
        {
            _messFill = messFill;
            HandleMess(0f);
            _timer = timer;
            _score = score;
            _combo = combo;
            _money = money;
            pauseButton.onClick.AddListener(() => PauseClicked?.Invoke());
        }

        /// <summary>Subscribes to <paramref name="manager"/> events.</summary>
        public void Bind(RecyclingGameManager manager)
        {
            _manager = manager;
            _rushDuration = manager.Config.RushDuration;
            manager.OnTimeChanged += HandleTime;
            manager.OnScoreChanged += HandleScore;
            manager.OnComboChanged += HandleCombo;
            manager.OnMoneyChanged += HandleMoney;
            manager.OnMessChanged += HandleMess;
        }

        private void OnDestroy()
        {
            if (_manager == null) return;
            _manager.OnTimeChanged -= HandleTime;
            _manager.OnScoreChanged -= HandleScore;
            _manager.OnComboChanged -= HandleCombo;
            _manager.OnMoneyChanged -= HandleMoney;
            _manager.OnMessChanged -= HandleMess;
        }

        private void HandleMess(float fill)
        {
            var rt = _messFill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
            _messFill.color = fill < 0.5f
                ? Color.Lerp(MessLow, MessMid, fill * 2f)
                : Color.Lerp(MessMid, MessHigh, (fill - 0.5f) * 2f);
        }

        private void HandleTime(float seconds)
        {
            int total = Mathf.CeilToInt(seconds);
            _timer.text = $"{total / 60}:{total % 60:00}";
            // Red during the final rush; not at round start (seconds equals the full duration there).
            bool rush = seconds > 0f && seconds <= _rushDuration;
            _timer.color = rush ? LowTimeColor : NormalTimeColor;
        }

        private void HandleScore(int score) => _score.text = $"Score {score}";

        private void HandleCombo(int combo) => _combo.text = combo >= 2 ? $"Combo x{combo}" : "";

        private void HandleMoney(float euros) =>
            _money.text = "€" + euros.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
