using System;
using System.Collections.Generic;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Spawns item cards on the belt, moves them at the shared belt speed and forwards drops and misses.</summary>
    public sealed class ItemSpawner : MonoBehaviour
    {
        private readonly List<WasteItem> _active = new List<WasteItem>();
        private readonly List<WasteItem> _iteration = new List<WasteItem>();
        // Items playing their leaving animation: no longer in the game, destroyed by ItemVisual when done.
        private readonly List<WasteItem> _leaving = new List<WasteItem>();
        private RectTransform _beltSurface;
        private float _beltPeriod;
        private float _beltOffset;
        private RectTransform _lane;
        private RectTransform _dragLayer;
        private UiFactory _ui;
        private Vector2 _itemSize;
        private float _edgePadding;
        private Sprite _panttiBadge;
        private bool _interactable = true;

        /// <summary>Raised when an item is released over a target.</summary>
        public event Action<WasteItem, SortTarget> ItemDropped;

        /// <summary>Raised when the player starts dragging an item.</summary>
        public event Action<WasteItem> ItemPickedUp;

        /// <summary>Raised when an item reaches the end of the belt.</summary>
        public event Action<WasteItem> ItemMissed;

        /// <summary>Items currently on screen.</summary>
        public int ActiveCount => _active.Count;

        /// <summary>Belt speed in px/s, set by the manager every frame.</summary>
        public float BeltSpeed { get; set; }

        /// <summary>Configures the spawner.</summary>
        public void Setup(RectTransform lane, RectTransform dragLayer, UiFactory ui, Vector2 itemSize,
            float edgePadding, Sprite panttiBadge)
        {
            _panttiBadge = panttiBadge;
            _lane = lane;
            _dragLayer = dragLayer;
            _ui = ui;
            _itemSize = itemSize;
            _edgePadding = edgePadding;
        }

        /// <summary>
        /// Lets the belt surface scroll with the items. <paramref name="surface"/> must be stretched over the lane
        /// and <paramref name="period"/> is the width after which its pattern repeats.
        /// </summary>
        public void SetBeltSurface(RectTransform surface, float period)
        {
            _beltSurface = surface;
            _beltPeriod = Mathf.Max(1f, period);
            ApplyBeltOffset();
        }

        /// <summary>True when every item has moved at least one item width plus <paramref name="gap"/> from the belt start.</summary>
        public bool HasRoomAtStart(float gap)
        {
            float needed = _itemSize.x + gap;
            foreach (var item in _active)
                if (item.Mover.Distance < needed) return false;
            return true;
        }

        /// <summary>Creates a card for <paramref name="data"/> at the start of the belt.</summary>
        public WasteItem Spawn(WasteItemData data)
        {
            var item = WasteItem.Create(_ui, _lane, data, _itemSize, _panttiBadge);
            item.Mover.Setup(item, _lane, _edgePadding);
            item.Mover.ReachedEnd += HandleReachedEnd;
            item.Drag.Setup(item, _dragLayer);
            item.Drag.Interactable = _interactable;
            item.Drag.DragStarted += HandleDragStarted;
            item.Drag.Dropped += HandleDropped;
            _active.Add(item);
            return item;
        }

        /// <summary>Puts a dragged item back on the belt at its current position.</summary>
        public void ReturnToConveyor(WasteItem item)
        {
            if (item == null || !_active.Contains(item)) return;
            item.transform.SetParent(_lane, false);
            item.Mover.IsHeld = false;
            item.Mover.ApplyPosition();
            item.Visual.SetHeld(false);
        }

        /// <summary>Takes an item out of the game and lets it leave the screen with an animation.</summary>
        /// <param name="exit">How it leaves; <see cref="ItemExit.None"/> destroys it at once.</param>
        /// <param name="worldTarget">Where it lands (world space), for <see cref="ItemExit.IntoBin"/>.</param>
        public void Remove(WasteItem item, ItemExit exit = ItemExit.None, Vector3 worldTarget = default)
        {
            if (item == null || !_active.Remove(item)) return;
            if (exit == ItemExit.None)
            {
                Destroy(item.gameObject);
                return;
            }

            item.Drag.Interactable = false;
            item.transform.SetParent(_dragLayer, true);
            item.Visual.PlayExit(exit, _dragLayer.InverseTransformPoint(worldTarget), BeltSpeed);
            _leaving.RemoveAll(i => i == null);
            _leaving.Add(item);
        }

        /// <summary>Removes every item.</summary>
        public void Clear()
        {
            foreach (var item in _active)
                if (item != null) Destroy(item.gameObject);
            _active.Clear();
            foreach (var item in _leaving)
                if (item != null) Destroy(item.gameObject);
            _leaving.Clear();
        }

        /// <summary>Enables or disables dragging for all current and future items.</summary>
        public void SetInteractable(bool interactable)
        {
            _interactable = interactable;
            foreach (var item in _active)
                item.Drag.Interactable = interactable;
        }

        private void Update()
        {
            float step = BeltSpeed * Time.deltaTime;
            if (step <= 0f) return;

            if (_beltSurface != null)
            {
                _beltOffset = (_beltOffset + step) % _beltPeriod;
                ApplyBeltOffset();
            }

            if (_active.Count == 0) return;

            // Copy: a miss handler removes items from _active.
            _iteration.Clear();
            _iteration.AddRange(_active);
            foreach (var item in _iteration)
                if (item != null) item.Mover.Advance(step);
        }

        // The surface is one period wider than the lane on the left, so sliding it right never shows a gap.
        private void ApplyBeltOffset()
        {
            _beltSurface.offsetMin = new Vector2(_beltOffset - _beltPeriod, 0f);
            _beltSurface.offsetMax = new Vector2(_beltOffset, 0f);
        }

        private void HandleDragStarted(DraggableItem drag)
        {
            drag.Item.Mover.IsHeld = true;
            drag.Item.Visual.SetHeld(true);
            ItemPickedUp?.Invoke(drag.Item);
        }

        private void HandleDropped(DraggableItem drag, SortTarget target)
        {
            var item = drag.Item;
            if (!_active.Contains(item)) return;

            if (target != null)
            {
                ItemDropped?.Invoke(item, target);
                return;
            }

            ReturnToConveyor(item);
            // Ran off the belt while held: count the miss now.
            item.Mover.Advance(0f);
        }

        private void HandleReachedEnd(ConveyorMover mover)
        {
            if (_active.Contains(mover.Item)) ItemMissed?.Invoke(mover.Item);
        }
    }
}
