using System;
using System.Collections.Generic;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // Spawns the items, moves the belt and reports drops and misses.
    public sealed class ItemSpawner : MonoBehaviour
    {
        private readonly List<WasteItem> _active = new List<WasteItem>();
        private readonly List<WasteItem> _iteration = new List<WasteItem>();
        // Already sorted or missed, only playing the last animation.
        private readonly List<WasteItem> _leaving = new List<WasteItem>();
        private RectTransform _lane;
        private RectTransform _dragLayer;
        private UiFactory _ui;
        private Vector2 _itemSize;
        private float _edgePadding;
        private Sprite _panttiBadge;
        private bool _interactable = true;

        private RectTransform _beltSurface;
        private float _beltPeriod;
        private float _beltOffset;

        public event Action<WasteItem, SortTarget> ItemDropped;

        public event Action<WasteItem> ItemPickedUp;

        public event Action<WasteItem> ItemMissed;

        public float BeltSpeed { get; set; }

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

        // period = width of one belt tile
        public void SetBeltSurface(RectTransform surface, float period)
        {
            _beltSurface = surface;
            _beltPeriod = Mathf.Max(1f, period);
            ApplyBeltOffset();
        }

        public bool HasRoomAtStart(float gap)
        {
            float needed = _itemSize.x + gap;
            foreach (var item in _active)
                if (item.Mover.Distance < needed) return false;
            return true;
        }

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

        public void ReturnToConveyor(WasteItem item)
        {
            if (item == null || !_active.Contains(item)) return;
            item.transform.SetParent(_lane, false);
            item.Mover.IsHeld = false;
            item.Mover.ApplyPosition();
            item.Visual.SetHeld(false);
        }

        // worldTarget is only used for IntoBin.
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

        public void Clear()
        {
            foreach (var item in _active)
                if (item != null) Destroy(item.gameObject);
            _active.Clear();
            foreach (var item in _leaving)
                if (item != null) Destroy(item.gameObject);
            _leaving.Clear();
        }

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

            // Loop over a copy, a missed item gets removed from _active.
            _iteration.Clear();
            _iteration.AddRange(_active);
            foreach (var item in _iteration)
                if (item != null) item.Mover.Advance(step);
        }

        // The surface starts one tile too far left, so there is no gap when it moves right.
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
            // It may have reached the end while it was held.
            item.Mover.Advance(0f);
        }

        private void HandleReachedEnd(ConveyorMover mover)
        {
            if (_active.Contains(mover.Item)) ItemMissed?.Invoke(mover.Item);
        }
    }
}
