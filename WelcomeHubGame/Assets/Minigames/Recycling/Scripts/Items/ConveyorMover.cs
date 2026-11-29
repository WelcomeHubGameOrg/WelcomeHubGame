using System;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Belt position of one item card. <see cref="ItemSpawner"/> advances every item by the same distance each
    /// frame, so items keep their spacing (also while one is held) and never overlap.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class ConveyorMover : MonoBehaviour
    {
        private RectTransform _rect;
        private RectTransform _lane;
        private float _edgePadding;
        private bool _reachedEnd;

        /// <summary>Raised once when the item reaches the end of the belt (not while held).</summary>
        public event Action<ConveyorMover> ReachedEnd;

        /// <summary>The item this mover belongs to.</summary>
        public WasteItem Item { get; private set; }

        /// <summary>True while the item is dragged: its belt position keeps advancing, but a miss is not reported until release.</summary>
        public bool IsHeld { get; set; }

        /// <summary>Distance travelled from the belt start, px.</summary>
        public float Distance { get; private set; }

        /// <summary>Configures the mover and places the item at the start of the belt.</summary>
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

        /// <summary>Moves the item <paramref name="pixels"/> along the belt and reports the end if reached.</summary>
        public void Advance(float pixels)
        {
            if (_reachedEnd || _lane == null) return;

            Distance = Mathf.Min(Distance + pixels, PathLength);
            ApplyPosition();

            // An item that ran off the belt while held only counts as missed once it is released.
            if (Distance < PathLength || IsHeld) return;
            _reachedEnd = true;
            ReachedEnd?.Invoke(this);
        }

        /// <summary>Places the card at its current belt position. Does nothing while the card is not on the lane (being dragged).</summary>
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
