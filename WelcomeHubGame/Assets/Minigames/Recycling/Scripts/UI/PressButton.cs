using UnityEngine;
using UnityEngine.EventSystems;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Makes a chunky button's face sink onto its edge while it is pressed (§7.2.2).</summary>
    public sealed class PressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private RectTransform _face;
        private float _edge;
        private float _travel;

        /// <summary>Assigns the face and how far (px) it sinks; <paramref name="edge"/> is the visible edge height.</summary>
        public void Setup(RectTransform face, float edge, float travel)
        {
            _face = face;
            _edge = edge;
            _travel = Mathf.Min(travel, edge);
            Apply(false);
        }

        /// <inheritdoc />
        public void OnPointerDown(PointerEventData eventData) => Apply(true);

        /// <inheritdoc />
        public void OnPointerUp(PointerEventData eventData) => Apply(false);

        /// <inheritdoc />
        public void OnPointerExit(PointerEventData eventData) => Apply(false);

        private void OnDisable() => Apply(false);

        private void Apply(bool pressed)
        {
            if (_face == null) return;
            float sink = pressed ? _travel : 0f;
            _face.offsetMin = new Vector2(0f, _edge - sink);
            _face.offsetMax = new Vector2(0f, -sink);
        }
    }
}
