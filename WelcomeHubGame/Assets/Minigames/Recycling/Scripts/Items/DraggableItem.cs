using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WelcomeHub.Minigames.Recycling
{
    // Drag and drop for one item, mouse and touch.
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class DraggableItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform _rect;
        private CanvasGroup _canvasGroup;
        private RectTransform _dragLayer;
        private bool _dragging;

        public event Action<DraggableItem> DragStarted;

        // The target is null when the item was dropped outside the bins.
        public event Action<DraggableItem, SortTarget> Dropped;

        public WasteItem Item { get; private set; }
        public bool Interactable { get; set; } = true;

        public void Setup(WasteItem item, RectTransform dragLayer)
        {
            Item = item;
            _rect = (RectTransform)transform;
            _canvasGroup = GetComponent<CanvasGroup>();
            _dragLayer = dragLayer;
        }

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

        public void OnDrag(PointerEventData eventData)
        {
            if (_dragging) FollowPointer(eventData);
        }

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
