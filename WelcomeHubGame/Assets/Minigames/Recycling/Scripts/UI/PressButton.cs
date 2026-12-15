using UnityEngine;
using UnityEngine.EventSystems;

namespace WelcomeHub.Minigames.Recycling
{
    // Moves the button face down while it is pressed.
    public sealed class PressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private RectTransform _face;
        private float _edge;
        private float _travel;

        public void Setup(RectTransform face, float edge, float travel)
        {
            _face = face;
            _edge = edge;
            _travel = Mathf.Min(travel, edge);
            Apply(false);
        }

        public void OnPointerDown(PointerEventData eventData) => Apply(true);

        public void OnPointerUp(PointerEventData eventData) => Apply(false);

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
