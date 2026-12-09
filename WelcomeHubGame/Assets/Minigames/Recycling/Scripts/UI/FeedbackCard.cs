using TMPro;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Short explanation shown after a wrong sort or a miss: slaps in, then fades out on its own.
    /// The game keeps running.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FeedbackCard : MonoBehaviour
    {
        private const float FadeTime = 0.3f;
        private const float PopTime = 0.28f;

        private CanvasGroup _group;
        private TextMeshProUGUI _text;
        private float _duration = 2.5f;
        private float _timer;
        private float _shown;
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
            _shown = 0f;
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
            float dt = Time.deltaTime;
            _timer -= dt;
            _shown += dt;
            _group.alpha = Mathf.Clamp01(_timer / FadeTime);

            // Slaps onto the wall: pops in a little too big and settles, with a short sideways rattle.
            float t = Mathf.Clamp01(_shown / PopTime);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.86f, 1f, Ease.OutBack(t));
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_shown * 40f) * 2.2f * (1f - t));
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
