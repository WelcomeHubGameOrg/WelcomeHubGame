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

        /// <summary>True while the item is dragged: its belt position keeps advancing, but a miss is not reported until release.</summary>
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

        /// <summary>Places the card at its current belt position. Does nothing while the card is not on the lane (being dragged).</summary>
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
            if (_reachedEnd || _lane == null) return;

            // The belt keeps moving while the item is held, so every item keeps the same spacing and a
            // released item never lands on top of the next one. A held card is not on the lane, so
            // ApplyPosition leaves it under the pointer.
            _progress = Mathf.Min(1f, _progress + Time.deltaTime / _travelTime);
            ApplyPosition();

            // An item that ran off the belt while held only counts as missed once it is released.
            if (_progress < 1f || IsHeld) return;
            _reachedEnd = true;
            ReachedEnd?.Invoke(this);
        }
    }
}
