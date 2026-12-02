using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>A bin or the pantti machine. Checks dropped items and shows hover / correct / wrong feedback.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SortTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float FlashDuration = 0.45f;
        // Bins are ≥ 226 px wide with 10 px spacing: 1.04 grows ≤ 4.6 px per side, so neighbours never overlap.
        private const float HoverScale = 1.04f;
        private static readonly Color CorrectColor = new Color(0.30f, 0.90f, 0.40f);
        private static readonly Color WrongColor = new Color(0.95f, 0.25f, 0.25f);

        private TargetData _data;
        private Image _highlight;
        private Image _flash;
        private float _flashTimer;
        private Color _flashColor;

        /// <summary>Raised after an item was dropped here: (target, item, isCorrect).</summary>
        public event Action<SortTarget, WasteItem, bool> ItemSorted;

        /// <summary>The category this target accepts.</summary>
        public WasteCategory Category => _data.Category;

        /// <summary>The target's data.</summary>
        public TargetData Data => _data;

        /// <summary>Configures the target with its data and overlay images.</summary>
        public void Setup(TargetData data, Image highlight, Image flash)
        {
            _data = data;
            _highlight = highlight;
            _flash = flash;
            SetHighlight(false);
            SetFlashAlpha(0f);
        }

        /// <summary>Checks <paramref name="item"/>, flashes, and raises <see cref="ItemSorted"/>.</summary>
        /// <returns>True if the item belongs here.</returns>
        public bool Receive(WasteItem item)
        {
            bool isCorrect = item.Data.CorrectTarget == _data.Category;
            SetHighlight(false);
            _flashColor = isCorrect ? CorrectColor : WrongColor;
            _flashTimer = FlashDuration;
            ItemSorted?.Invoke(this, item, isCorrect);
            return isCorrect;
        }

        /// <inheritdoc />
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (eventData.dragging && eventData.pointerDrag != null &&
                eventData.pointerDrag.GetComponent<DraggableItem>() != null)
                SetHighlight(true);
        }

        /// <inheritdoc />
        public void OnPointerExit(PointerEventData eventData) => SetHighlight(false);

        private void Update()
        {
            if (_flashTimer <= 0f) return;
            _flashTimer -= Time.unscaledDeltaTime;
            SetFlashAlpha(Mathf.Clamp01(_flashTimer / FlashDuration) * 0.7f);
        }

        private void SetHighlight(bool on)
        {
            if (_highlight != null) _highlight.enabled = on;
            transform.localScale = on ? Vector3.one * HoverScale : Vector3.one;
        }

        private void SetFlashAlpha(float alpha)
        {
            if (_flash == null) return;
            var c = _flashColor;
            c.a = alpha;
            _flash.color = c;
        }
    }
}
