using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Mouse/touch drag for an item card. On drop it reports the <see cref="SortTarget"/> under the pointer.</summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class DraggableItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform _rect;
        private CanvasGroup _canvasGroup;
        private RectTransform _dragLayer;
        private bool _dragging;

        /// <summary>Raised when a drag starts.</summary>
        public event Action<DraggableItem> DragStarted;

        /// <summary>Raised on release; the target is null when dropped outside any target.</summary>
        public event Action<DraggableItem, SortTarget> Dropped;

        /// <summary>The item this handler belongs to.</summary>
        public WasteItem Item { get; private set; }

        /// <summary>When false new drags are refused (pause, end of round).</summary>
        public bool Interactable { get; set; } = true;

        /// <summary>Sets the layer the card is moved to while dragged (drawn above everything in the game).</summary>
        public void Setup(WasteItem item, RectTransform dragLayer)
        {
            Item = item;
            _rect = (RectTransform)transform;
            _canvasGroup = GetComponent<CanvasGroup>();
            _dragLayer = dragLayer;
        }

        /// <inheritdoc />
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!Interactable || _dragLayer == null)
            {
                eventData.pointerDrag = null;
                return;
            }

            _dragging = true;
            _canvasGroup.blocksRaycasts = false;
            _rect.SetParent(_dragLayer, true);
            _rect.SetAsLastSibling();
            DragStarted?.Invoke(this);
            FollowPointer(eventData);
        }

        /// <inheritdoc />
        public void OnDrag(PointerEventData eventData)
        {
            if (_dragging) FollowPointer(eventData);
        }

        /// <inheritdoc />
        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            _dragging = false;
            _canvasGroup.blocksRaycasts = true;

            var hit = eventData.pointerCurrentRaycast.gameObject;
            var target = hit != null ? hit.GetComponentInParent<SortTarget>() : null;
            Dropped?.Invoke(this, target);
        }

        private void FollowPointer(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_dragLayer, eventData.position,
                    eventData.pressEventCamera, out var local))
                _rect.localPosition = local;
        }
    }
}
