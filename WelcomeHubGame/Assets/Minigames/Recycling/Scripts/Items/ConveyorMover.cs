using System;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // Position of one item on the belt. ItemSpawner moves all items by the same step, so they never overlap.
    [RequireComponent(typeof(RectTransform))]
    public sealed class ConveyorMover : MonoBehaviour
    {
        private RectTransform _rect;
        private RectTransform _lane;
        private float _edgePadding;
        private bool _reachedEnd;

        public event Action<ConveyorMover> ReachedEnd;

        public WasteItem Item { get; private set; }

        // A held item still moves along the belt, but it isn't missed until the player lets go.
        public bool IsHeld { get; set; }
        public float Distance { get; private set; }

        public void Setup(WasteItem item, RectTransform lane, float edgePadding)
        {
            Item = item;
            _rect = (RectTransform)transform;
            _lane = lane;
            _edgePadding = edgePadding;
            Distance = 0f;
            _reachedEnd = false;
            ApplyPosition();
        }

        public void Advance(float pixels)
        {
            if (_reachedEnd || _lane == null) return;

            Distance = Mathf.Min(Distance + pixels, PathLength);
            ApplyPosition();

            if (Distance < PathLength || IsHeld) return;
            _reachedEnd = true;
            ReachedEnd?.Invoke(this);
        }

        // Does nothing while the item is dragged.
        public void ApplyPosition()
        {
            if (_lane == null || _rect.parent != _lane) return;
            _rect.anchoredPosition = new Vector2(StartX + Distance, 0f);
        }

        private float StartX => _edgePadding + _rect.rect.width * 0.5f;

        private float PathLength =>
            Mathf.Max(0f, _lane.rect.width - _edgePadding - _rect.rect.width * 0.5f - StartX);
    }
}
