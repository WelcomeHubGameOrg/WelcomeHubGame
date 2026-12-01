using TMPro;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Short explanation shown after a wrong sort or a miss; fades out on its own. The game keeps running.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FeedbackCard : MonoBehaviour
    {
        private const float FadeTime = 0.3f;

        private CanvasGroup _group;
        private TextMeshProUGUI _text;
        private float _duration = 2.5f;
        private float _timer;
        private RecyclingGameManager _manager;

        /// <summary>Assigns the label and how long the card stays visible.</summary>
        public void Setup(TextMeshProUGUI text, float duration)
        {
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _text = text;
            _duration = duration;
            Hide();
        }

        /// <summary>Subscribes to <paramref name="manager"/> events.</summary>
        public void Bind(RecyclingGameManager manager)
        {
            _manager = manager;
            manager.OnFeedback += Show;
            manager.OnRoundStarted += Hide;
            manager.OnRoundEnded += HandleRoundEnded;
        }

        /// <summary>Shows <paramref name="message"/> and restarts the auto-hide timer.</summary>
        public void Show(string message)
        {
            _text.text = message;
            _timer = _duration;
            _group.alpha = 1f;
        }

        /// <summary>Hides the card immediately.</summary>
        public void Hide()
        {
            _timer = 0f;
            _group.alpha = 0f;
        }

        private void Update()
        {
            if (_timer <= 0f) return;
            _timer -= Time.deltaTime;
            _group.alpha = Mathf.Clamp01(_timer / FadeTime);
        }

        private void HandleRoundEnded(RoundResult _) => Hide();

        private void OnDestroy()
        {
            if (_manager == null) return;
            _manager.OnFeedback -= Show;
            _manager.OnRoundStarted -= Hide;
            _manager.OnRoundEnded -= HandleRoundEnded;
        }
    }
}
