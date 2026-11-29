using System;
using System.Collections.Generic;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Spawns item cards on the conveyor, tracks them and forwards drops and misses.</summary>
    public sealed class ItemSpawner : MonoBehaviour
    {
        private readonly List<WasteItem> _active = new List<WasteItem>();
        private RectTransform _lane;
        private RectTransform _dragLayer;
        private UiFactory _ui;
        private Vector2 _itemSize;
        private float _edgePadding;
        private bool _interactable = true;

        /// <summary>Raised when an item is released over a target.</summary>
        public event Action<WasteItem, SortTarget> ItemDropped;

        /// <summary>Raised when an item reaches the end of the conveyor.</summary>
        public event Action<WasteItem> ItemMissed;

        /// <summary>Items currently on screen.</summary>
        public int ActiveCount => _active.Count;

        /// <summary>Configures the spawner.</summary>
        public void Setup(RectTransform lane, RectTransform dragLayer, UiFactory ui, Vector2 itemSize,
            float edgePadding)
        {
            _lane = lane;
            _dragLayer = dragLayer;
            _ui = ui;
            _itemSize = itemSize;
            _edgePadding = edgePadding;
        }

        /// <summary>Creates a card for <paramref name="data"/> at the start of the conveyor.</summary>
        public WasteItem Spawn(WasteItemData data, float travelTime)
        {
            var item = WasteItem.Create(_ui, _lane, data, _itemSize);
            item.Mover.Setup(item, _lane, travelTime, _edgePadding);
            item.Mover.ReachedEnd += HandleReachedEnd;
            item.Drag.Setup(item, _dragLayer);
            item.Drag.Interactable = _interactable;
            item.Drag.DragStarted += HandleDragStarted;
            item.Drag.Dropped += HandleDropped;
            _active.Add(item);
            return item;
        }

        /// <summary>Puts a dragged item back on the conveyor at its current position.</summary>
        public void ReturnToConveyor(WasteItem item)
        {
            if (item == null || !_active.Contains(item)) return;
            item.transform.SetParent(_lane, false);
            item.Mover.IsHeld = false;
            item.Mover.ApplyPosition();
        }

        /// <summary>Removes and destroys an item.</summary>
        public void Remove(WasteItem item)
        {
            if (item == null || !_active.Remove(item)) return;
            Destroy(item.gameObject);
        }

        /// <summary>Removes every item.</summary>
        public void Clear()
        {
            foreach (var item in _active)
                if (item != null) Destroy(item.gameObject);
            _active.Clear();
        }

        /// <summary>Enables or disables dragging for all current and future items.</summary>
        public void SetInteractable(bool interactable)
        {
            _interactable = interactable;
            foreach (var item in _active)
                item.Drag.Interactable = interactable;
        }

        private void HandleDragStarted(DraggableItem drag)
        {
            drag.Item.Mover.IsHeld = true;
        }

        private void HandleDropped(DraggableItem drag, SortTarget target)
        {
            var item = drag.Item;
            if (!_active.Contains(item)) return;

            if (target == null) ReturnToConveyor(item);
            else ItemDropped?.Invoke(item, target);
        }

        private void HandleReachedEnd(ConveyorMover mover)
        {
            if (_active.Contains(mover.Item)) ItemMissed?.Invoke(mover.Item);
        }
    }
}
