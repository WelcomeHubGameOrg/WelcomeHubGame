using TMPro;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // Short explanation after a wrong sort or a miss. The game keeps running.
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

        public void Setup(TextMeshProUGUI text, float duration)
        {
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _text = text;
            _duration = duration;
            Hide();
        }

        public void Bind(RecyclingGameManager manager)
        {
            _manager = manager;
            manager.OnFeedback += Show;
            manager.OnRoundStarted += Hide;
            manager.OnRoundEnded += HandleRoundEnded;
        }

        public void Show(string message)
        {
            _text.text = message;
            _timer = _duration;
            _shown = 0f;
            _group.alpha = 1f;
        }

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

            // Pop in with a short shake.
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
