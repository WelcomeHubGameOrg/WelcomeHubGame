using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// A bin or the pantti machine. Checks dropped items and reacts physically (§7.2.2): it swells a little while
    /// an item hovers, squashes and springs back when it swallows a correct item, and shakes its "head" at a wrong one.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SortTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float FlashDuration = 0.35f;
        // Bins are ≥ 226 px wide with 10 px spacing: 1.04 grows ≤ 4.6 px per side, so neighbours never overlap.
        private const float HoverScale = 1.04f;
        // The bin reacts when the item lands, a moment after the drop (see ItemVisual).
        private const float BounceDelay = 0.2f;
        private const float BounceTime = 0.55f;
        private const float ShakeTime = 0.38f;
        private static readonly Color CorrectColor = new Color(0.30f, 0.90f, 0.40f);
        private static readonly Color WrongColor = new Color(0.95f, 0.25f, 0.25f);

        private TargetData _data;
        private Image _highlight;
        private Image _flash;
        private RectTransform _picture;
        private RectTransform _sign;
        private Vector2 _pictureHome;
        private float _flashTimer;
        private float _flashStrength;
        private Color _flashColor;
        private bool _hovered;
        private float _hover;
        private float _bounce = -1f;
        private float _shake;

        /// <summary>Raised after an item was dropped here: (target, item, isCorrect).</summary>
        public event Action<SortTarget, WasteItem, bool> ItemSorted;

        /// <summary>The category this target accepts.</summary>
        public WasteCategory Category => _data.Category;

        /// <summary>The target's data.</summary>
        public TargetData Data => _data;

        /// <summary>World position of the bin's opening: where sorted items fly to and confetti comes from.</summary>
        public Vector3 DropPoint
        {
            get
            {
                var rt = _picture != null ? _picture : (RectTransform)transform;
                var corners = new Vector3[4];
                rt.GetWorldCorners(corners);
                // Three quarters up between the bottom and top edges.
                return Vector3.Lerp((corners[0] + corners[3]) * 0.5f, (corners[1] + corners[2]) * 0.5f, 0.75f);
            }
        }

        /// <summary>Configures the target with its data and overlay images.</summary>
        /// <param name="picture">The bin picture (pivot at its bottom) that squashes and shakes; may be null.</param>
        /// <param name="sign">The sorting sign that pulses with the bin; may be null.</param>
        public void Setup(TargetData data, Image highlight, Image flash, RectTransform picture = null,
            RectTransform sign = null)
        {
            _data = data;
            _highlight = highlight;
            _flash = flash;
            _picture = picture;
            _sign = sign;
            if (_picture != null) _pictureHome = _picture.anchoredPosition;
            SetHighlight(false);
            SetFlashAlpha(0f);
        }

        /// <summary>Checks <paramref name="item"/>, reacts, and raises <see cref="ItemSorted"/>.</summary>
        /// <returns>True if the item belongs here.</returns>
        public bool Receive(WasteItem item)
        {
            bool isCorrect = item.Data.CorrectTarget == _data.Category;
            SetHighlight(false);
            _flashColor = isCorrect ? CorrectColor : WrongColor;
            _flashStrength = isCorrect ? 0.3f : 0.55f;
            _flashTimer = FlashDuration;
            if (isCorrect) _bounce = 0f;
            else _shake = ShakeTime;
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
            float dt = Time.unscaledDeltaTime;

            _hover = Mathf.Lerp(_hover, _hovered ? 1f : 0f, 1f - Mathf.Exp(-20f * dt));
            transform.localScale = Vector3.one * Mathf.Lerp(1f, HoverScale, _hover);

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                SetFlashAlpha(Mathf.Clamp01(_flashTimer / FlashDuration) * _flashStrength);
            }

            UpdateBounce(dt);
            UpdateShake(dt);
        }

        // Correct: the bin squashes as the item lands, then springs back; the sign pulses with it.
        private void UpdateBounce(float dt)
        {
            if (_bounce < 0f) return;
            _bounce += dt;
            float t = (_bounce - BounceDelay) / BounceTime;
            if (t < 0f) return;

            float k = 1f - Ease.OutElastic(t); // 1 → 0, swinging past 0 on the way
            if (_picture != null) _picture.localScale = new Vector3(1f + 0.12f * k, 1f - 0.16f * k, 1f);
            if (_sign != null) _sign.localScale = Vector3.one * (1f + 0.07f * k);
            if (t >= 1f) _bounce = -1f;
        }

        // Wrong: the bin shakes sideways, like shaking its head.
        private void UpdateShake(float dt)
        {
            if (_shake <= 0f || _picture == null) return;
            _shake -= dt;
            float k = Mathf.Clamp01(_shake / ShakeTime);
            float x = _shake > 0f ? Mathf.Sin((ShakeTime - _shake) * 46f) * 13f * k : 0f;
            _picture.anchoredPosition = _pictureHome + new Vector2(x, 0f);
        }

        private void SetHighlight(bool on)
        {
            _hovered = on;
            if (_highlight != null) _highlight.enabled = on;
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
