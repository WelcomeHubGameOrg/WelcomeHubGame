using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>How an item leaves the screen.</summary>
    public enum ItemExit
    {
        /// <summary>Removed at once, no animation.</summary>
        None,
        /// <summary>Correct sort: drops into the bin.</summary>
        IntoBin,
        /// <summary>Wrong sort: the bin throws it back out.</summary>
        Rejected,
        /// <summary>Missed: tumbles off the end of the belt.</summary>
        FellOff
    }

    /// <summary>
    /// The physical feel of one item (§7.2.2): lands on the belt with a pop, lies slightly crooked, grows and leans
    /// when carried, squashes when put back, and leaves with a short animation. Looks only; rules are elsewhere.
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class ItemVisual : MonoBehaviour
    {
        private const float SpawnScale = 0.55f;
        private const float SpawnTime = 0.28f;
        private const float HeldScale = 1.12f;
        private const float PlopTime = 0.22f;
        private const float MaxRestTilt = 5f;
        private const float MaxLean = 16f;
        private const float LeanPerSpeed = 0.012f;

        private RectTransform _rect;
        private CanvasGroup _group;
        private float _age;
        private float _scale = 1f;
        private float _tilt;
        private float _restTilt;
        private float _plop = 1f;
        private float _lastX;
        private bool _held;

        private ItemExit _exit = ItemExit.None;
        private float _exitAge;
        private float _exitLife;
        private Vector3 _from;
        private Vector3 _to;
        private Vector3 _velocity;
        private float _gravity;
        private float _spin;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            _restTilt = Random.Range(-MaxRestTilt, MaxRestTilt);
            _tilt = _restTilt;
            _rect.localScale = Vector3.one * SpawnScale;
            _rect.localRotation = Quaternion.Euler(0f, 0f, _tilt);
        }

        /// <summary>Call when the player picks the item up (true) or it goes back on the belt (false).</summary>
        public void SetHeld(bool held)
        {
            if (_held == held) return;
            _held = held;
            _lastX = _rect.localPosition.x;
            if (!held) _plop = 0f;
        }

        /// <summary>
        /// Starts the leaving animation; the object destroys itself when it ends. The item must already be
        /// parented to the layer it animates in.
        /// </summary>
        /// <param name="localTarget">Where it lands (parent space); used by <see cref="ItemExit.IntoBin"/>.</param>
        /// <param name="beltSpeed">Belt speed in px/s; gives a missed item its sideways motion.</param>
        public void PlayExit(ItemExit exit, Vector3 localTarget, float beltSpeed)
        {
            _exit = exit;
            _exitAge = 0f;
            _from = _rect.localPosition;
            _to = localTarget;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            switch (exit)
            {
                case ItemExit.IntoBin:
                    _exitLife = 0.24f;
                    _spin = Random.Range(-220f, 220f);
                    break;
                case ItemExit.Rejected:
                    _exitLife = 0.85f;
                    _velocity = new Vector3((Random.value < 0.5f ? -1f : 1f) * Random.Range(160f, 320f), 760f, 0f);
                    _gravity = 2800f;
                    _spin = (Random.value < 0.5f ? -1f : 1f) * Random.Range(360f, 720f);
                    break;
                case ItemExit.FellOff:
                    _exitLife = 0.7f;
                    _velocity = new Vector3(Mathf.Max(beltSpeed, 120f), 60f, 0f);
                    _gravity = 2600f;
                    _spin = -Random.Range(200f, 420f);
                    break;
                default:
                    Destroy(gameObject);
                    break;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused

            if (_exit != ItemExit.None)
            {
                UpdateExit(dt);
                return;
            }

            _age += dt;
            float pop = Mathf.LerpUnclamped(SpawnScale, 1f, Ease.OutBack(_age / SpawnTime));
            _scale = Mathf.Lerp(_scale, _held ? HeldScale : 1f, 1f - Mathf.Exp(-18f * dt));

            float squash = 0f;
            if (_plop < 1f)
            {
                _plop += dt / PlopTime;
                squash = 0.14f * Ease.Punch(_plop);
            }

            float s = pop * _scale;
            _rect.localScale = new Vector3(s * (1f + squash), s * (1f - squash), 1f);

            // Carried items lean against the direction they are moved, like something dangling from the hand.
            float targetTilt = _restTilt;
            if (_held)
            {
                float x = _rect.localPosition.x;
                targetTilt = Mathf.Clamp(-(x - _lastX) / dt * LeanPerSpeed, -MaxLean, MaxLean);
                _lastX = x;
            }

            _tilt = Mathf.Lerp(_tilt, targetTilt, 1f - Mathf.Exp(-12f * dt));
            _rect.localRotation = Quaternion.Euler(0f, 0f, _tilt);
        }

        private void UpdateExit(float dt)
        {
            _exitAge += dt;
            float t = Mathf.Clamp01(_exitAge / _exitLife);
            _tilt += _spin * dt;

            if (_exit == ItemExit.IntoBin)
            {
                float fall = t * t;
                var p = Vector3.LerpUnclamped(_from, _to, fall);
                p.y += 70f * Mathf.Sin(t * Mathf.PI);
                _rect.localPosition = p;
                _rect.localScale = Vector3.one * Mathf.Lerp(_scale, 0.3f, fall);
                _group.alpha = t > 0.8f ? (1f - t) / 0.2f : 1f;
            }
            else
            {
                _velocity.y -= _gravity * dt;
                _rect.localPosition += _velocity * dt;
                _group.alpha = Mathf.Clamp01((1f - t) / 0.35f);
            }

            _rect.localRotation = Quaternion.Euler(0f, 0f, _tilt);
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
