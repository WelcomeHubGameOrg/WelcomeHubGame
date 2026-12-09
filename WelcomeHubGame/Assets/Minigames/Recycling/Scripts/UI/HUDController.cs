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
        private TextMeshProUGUI _scoreText;
        private TextMeshProUGUI _combo;
        private TextMeshProUGUI _money;
        private static readonly Color MessLow = new Color(0.35f, 0.75f, 0.40f);
        private static readonly Color MessMid = new Color(0.95f, 0.75f, 0.20f);
        private static readonly Color MessHigh = new Color(0.90f, 0.25f, 0.22f);

        private const float PunchTime = 0.3f;

        private RecyclingGameManager _manager;
        private float _rushDuration;
        private Image _messFill;
        private int _score;
        private float _shownScore;
        private float _scorePunch = 1f;
        private float _moneyPunch = 1f;
        private float _lastMoney;
        private float _mess;
        private float _messFlash;
        private float _seconds;
        private bool _rush;

        /// <summary>Raised when the pause button is clicked.</summary>
        public event Action PauseClicked;

        /// <summary>Assigns the HUD widgets.</summary>
        public void Setup(TextMeshProUGUI timer, TextMeshProUGUI score, TextMeshProUGUI combo,
            TextMeshProUGUI money, Button pauseButton, Image messFill)
        {
            _messFill = messFill;
            HandleMess(0f);
            _timer = timer;
            _scoreText = score;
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
            if (fill > _mess) _messFlash = 1f; // the bar flashes when the mess grows
            _mess = fill;
            var rt = _messFill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
            ApplyMessColor();
        }

        private void ApplyMessColor()
        {
            var color = _mess < 0.5f
                ? Color.Lerp(MessLow, MessMid, _mess * 2f)
                : Color.Lerp(MessMid, MessHigh, (_mess - 0.5f) * 2f);
            _messFill.color = Color.Lerp(color, Color.white, _messFlash * 0.8f);
        }

        // Numbers count up and bump when they change; the timer beats once a second during the rush (§7.2.2).
        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _scoreText == null) return;

            if (_shownScore < _score)
            {
                float speed = Mathf.Max(400f, (_score - _shownScore) * 9f);
                _shownScore = Mathf.Min(_score, _shownScore + speed * dt);
                _scoreText.text = $"Score {Mathf.RoundToInt(_shownScore)}";
            }

            _scorePunch = Mathf.Min(1f, _scorePunch + dt / PunchTime);
            _scoreText.rectTransform.localScale = Vector3.one * (1f + 0.16f * (1f - Ease.OutBack(_scorePunch)));
            _moneyPunch = Mathf.Min(1f, _moneyPunch + dt / PunchTime);
            _money.rectTransform.localScale = Vector3.one * (1f + 0.3f * (1f - Ease.OutBack(_moneyPunch)));

            if (_messFlash > 0f)
            {
                _messFlash = Mathf.Max(0f, _messFlash - dt / 0.35f);
                ApplyMessColor();
            }

            float beat = 1f - (_seconds - Mathf.Floor(_seconds)); // 0 → 1 within each second
            _timer.rectTransform.localScale = Vector3.one * (_rush ? 1f + 0.12f * (1f - Ease.OutCubic(beat)) : 1f);
        }

        private void HandleTime(float seconds)
        {
            int total = Mathf.CeilToInt(seconds);
            _timer.text = $"{total / 60}:{total % 60:00}";
            // Red during the final rush; not at round start (seconds equals the full duration there).
            bool rush = seconds > 0f && seconds <= _rushDuration;
            _timer.color = rush ? LowTimeColor : NormalTimeColor;
            _seconds = seconds;
            _rush = rush;
        }

        private void HandleScore(int score)
        {
            if (score > _score) _scorePunch = 0f;
            // Gains count up in Update; a penalty or a new round shows at once.
            if (score <= _shownScore)
            {
                _shownScore = score;
                _scoreText.text = $"Score {score}";
            }
            _score = score;
        }

        private void HandleCombo(int combo) => _combo.text = combo >= 2 ? $"Combo x{combo}" : "";

        private void HandleMoney(float euros)
        {
            if (euros > _lastMoney) _moneyPunch = 0f;
            _lastMoney = euros;
            _money.text = "€" + euros.ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
