using System;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Moves an item card left → right across the conveyor lane and reports when it reaches the end.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class ConveyorMover : MonoBehaviour
    {
        private RectTransform _rect;
        private RectTransform _lane;
        private float _travelTime = 1f;
        private float _edgePadding;
        private float _progress;
        private bool _reachedEnd;

        /// <summary>Raised once when the item reaches the end of the conveyor.</summary>
        public event Action<ConveyorMover> ReachedEnd;

        /// <summary>The item this mover belongs to.</summary>
        public WasteItem Item { get; private set; }

        /// <summary>While true (item is being dragged) the item does not advance.</summary>
        public bool IsHeld { get; set; }

        /// <summary>Configures the mover and places the item at the start of the lane.</summary>
        public void Setup(WasteItem item, RectTransform lane, float travelTime, float edgePadding)
        {
            Item = item;
            _rect = (RectTransform)transform;
            _lane = lane;
            _travelTime = Mathf.Max(0.01f, travelTime);
            _edgePadding = edgePadding;
            _progress = 0f;
            _reachedEnd = false;
            ApplyPosition();
        }

        /// <summary>Puts the card back at its current conveyor position (after a drag).</summary>
        public void ApplyPosition()
        {
            if (_lane == null || _rect.parent != _lane) return;
            float half = _rect.rect.width * 0.5f;
            float start = _edgePadding + half;
            float end = Mathf.Max(start, _lane.rect.width - _edgePadding - half);
            _rect.anchoredPosition = new Vector2(Mathf.Lerp(start, end, Mathf.Clamp01(_progress)), 0f);
        }

        private void Update()
        {
            if (IsHeld || _reachedEnd || _lane == null) return;

            _progress += Time.deltaTime / _travelTime;
            ApplyPosition();

            if (_progress < 1f) return;
            _reachedEnd = true;
            ReachedEnd?.Invoke(this);
        }
    }
}
