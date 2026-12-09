using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Combo juice (§7.2.1, §7.2.2), made of things that could be in the waste room: the streak is a sticker tag
    /// that springs and grows, points float up, paper confetti is thrown out of the bin, and at a milestone a
    /// stamped paper slip is slammed onto the wall (rattle, scraps), then drops off. A broken combo lets the tag
    /// fall. Listens to manager events only.
    /// </summary>
    public sealed class ComboFeedback : MonoBehaviour
    {
        private sealed class Fx
        {
            public RectTransform Rect;
            // One of the two fades the element out.
            public Graphic Graphic;
            public CanvasGroup Group;
            public Vector2 Velocity;
            public float Gravity;
            public float Spin;
            public float Life;
            public float Age;
            public Color Color;
            // Air resistance (per second); 0 = none.
            public float Drag;
            // Seconds of the scale-in pop at the start; 0 = none.
            public float PopTime;
        }

        private const float ConfettiGravity = 1500f;
        // Confetti waits until the item has dropped into the bin (see ItemVisual).
        private const float ConfettiDelay = 0.2f;
        private const float CounterTilt = -6f;
        private const float StampTilt = -4f;
        // The slip flies in for this long, then hits the wall.
        private const float SlamTime = 0.12f;
        private const float SlamFromScale = 1.9f;
        private const float SquashTime = 0.22f;
        private const float PeelTime = 0.3f;
        private const int StampScraps = 14;
        private static readonly Color PaperCream = new Color(0.97f, 0.95f, 0.89f);
        private static readonly Color HazardYellow = new Color(0.98f, 0.78f, 0.16f);
        private static readonly Color32 PopupOutline = new Color32(30, 30, 30, 255);

        private readonly List<Fx> _fx = new List<Fx>();
        private ComboFeedbackConfig _cfg;
        private UiFactory _ui;
        private RectTransform _shakeRoot;
        private RectTransform _effects;
        private RectTransform _tag;
        private Image _tagFace;
        private TextMeshProUGUI _tagCaption;
        private TextMeshProUGUI _counter;
        private RectTransform _stamp;
        private CanvasGroup _stampGroup;
        private TextMeshProUGUI _stampText;
        private Graphic[] _stampInk;
        private Vector2 _stampHome;
        private RecyclingGameManager _manager;

        private int _combo;
        private float _popTimer;
        private float _stampAge = -1f;
        private bool _stampLanded;
        private float _stampShake;
        private Color _stampColor;
        private float _shakeTimer;
        private float _shakeAmplitude;
        private float _time;

        /// <summary>Assigns the widgets and the layer that shakes.</summary>
        /// <param name="tagFace">The sticker the combo counter sits on.</param>
        /// <param name="tagCaption">Small "Combo" caption on the sticker.</param>
        /// <param name="counter">The "xN" text on the sticker.</param>
        /// <param name="stamp">The paper slip of the milestone stamp (needs a CanvasGroup).</param>
        /// <param name="stampText">The stamped text.</param>
        /// <param name="stampInk">Everything on the slip that takes the ink colour (text and frame).</param>
        public void Setup(ComboFeedbackConfig cfg, UiFactory ui, RectTransform shakeRoot, RectTransform effects,
            Image tagFace, TextMeshProUGUI tagCaption, TextMeshProUGUI counter, RectTransform stamp,
            TextMeshProUGUI stampText, Graphic[] stampInk)
        {
            _cfg = cfg;
            _ui = ui;
            _shakeRoot = shakeRoot;
            _effects = effects;
            _tagFace = tagFace;
            _tag = tagFace.rectTransform;
            _tagCaption = tagCaption;
            _counter = counter;
            _stamp = stamp;
            _stampGroup = stamp.GetComponent<CanvasGroup>();
            _stampText = stampText;
            _stampInk = stampInk;
            _stampHome = stamp.anchoredPosition;
            ResetAll();
        }

        /// <summary>Subscribes to <paramref name="manager"/> events.</summary>
        public void Bind(RecyclingGameManager manager)
        {
            _manager = manager;
            manager.OnCorrectSorted += HandleCorrect;
            manager.OnComboLost += HandleLost;
            manager.OnComboChanged += HandleComboChanged;
            manager.OnRoundStarted += ResetAll;
            manager.OnRoundEnded += HandleRoundEnded;
        }

        private void OnDestroy()
        {
            if (_manager == null) return;
            _manager.OnCorrectSorted -= HandleCorrect;
            _manager.OnComboLost -= HandleLost;
            _manager.OnComboChanged -= HandleComboChanged;
            _manager.OnRoundStarted -= ResetAll;
            _manager.OnRoundEnded -= HandleRoundEnded;
        }

        private void HandleCorrect(SortTarget target, int points, int combo)
        {
            _combo = combo;
            var color = _cfg.ColorOf(combo);
            float size = _cfg.SizeOf(combo);

            // The sticker takes the tier colour and grows with the tier; the number stays readable on it.
            var ink = UiFactory.ReadableTextOn(color);
            _tag.gameObject.SetActive(true);
            _tagFace.color = color;
            _tagCaption.color = ink;
            _counter.text = "x" + combo;
            _counter.fontSize = size;
            _counter.color = ink;
            _tag.sizeDelta = new Vector2(Mathf.Max(150f, _counter.GetPreferredValues().x + 64f), size * 1.1f + 54f);
            _popTimer = _cfg.PopDuration;

            SpawnPopup("+" + points, TopCenterOf(target), color, Mathf.Max(36f, size * 0.55f));
            SpawnConfetti(LocalOf(target.DropPoint), _cfg.SparklesOf(combo), target.Data.Color, color, 35f, 145f,
                ConfettiDelay);

            if (!_cfg.IsMilestone(combo)) return;
            _stampColor = _cfg.StampInkOf(combo);
            _stampText.text = _cfg.BannerOf(combo).ToUpperInvariant() + "  x" + combo;
            foreach (var graphic in _stampInk) graphic.color = _stampColor;
            _stampShake = _cfg.ShakeOf(combo);
            _stampAge = 0f;
            _stampLanded = false;
            _stamp.gameObject.SetActive(true);
            ApplyStamp();
        }

        private void HandleLost(int previousCombo)
        {
            _combo = 0;
            if (_tag.gameObject.activeSelf)
            {
                // The sticker comes off the wall: a copy falls and spins away.
                var shard = Instantiate(_tag, _effects);
                shard.name = "TagShard";
                shard.position = _tag.position;
                var group = shard.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                _fx.Add(new Fx
                {
                    Rect = shard, Group = group, Velocity = new Vector2(Random.Range(-90f, 90f), 160f),
                    Gravity = 1300f, Spin = Random.Range(-260f, 260f), Life = 0.8f
                });
            }

            _tag.gameObject.SetActive(false);
            SpawnPopup(_cfg.LostText, LocalOf(_tag.position), _cfg.LostColor, 40f);
        }

        // Small combos (below LostFrom) break without the falling sticker: just hide it so it never shows a combo
        // the player no longer has. Larger ones were already handled by HandleLost (raised first).
        private void HandleComboChanged(int combo)
        {
            if (combo > 0) return;
            _combo = 0;
            _tag.gameObject.SetActive(false);
        }

        private void HandleRoundEnded(RoundResult _) => ResetAll();

        private void ResetAll()
        {
            foreach (var fx in _fx)
                if (fx.Rect != null) Destroy(fx.Rect.gameObject);
            _fx.Clear();
            _combo = 0;
            _popTimer = _shakeTimer = 0f;
            _stampAge = -1f;
            if (_tag != null) _tag.gameObject.SetActive(false);
            if (_stamp != null) _stamp.gameObject.SetActive(false);
            if (_shakeRoot != null) _shakeRoot.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused
            _time += dt;

            UpdateTag(dt);
            UpdateStamp(dt);
            UpdateShake(dt);
            UpdateFx(dt);
        }

        private void UpdateTag(float dt)
        {
            if (!_tag.gameObject.activeSelf) return;
            float scale = 1f;
            if (_popTimer > 0f)
            {
                _popTimer -= dt;
                // Starts big and springs back to its size instead of shrinking evenly.
                float t = 1f - Mathf.Clamp01(_popTimer / _cfg.PopDuration);
                scale = Mathf.LerpUnclamped(_cfg.PopScale, 1f, Ease.OutBack(t));
            }

            // At the top tier the sticker keeps swinging on its corner, like something barely held by its glue.
            float tilt = CounterTilt;
            if (_combo >= _cfg.Tier3From) tilt += 4f * Mathf.Sin(_time * 7f);
            _tag.localScale = Vector3.one * scale;
            _tag.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        private void UpdateStamp(float dt)
        {
            if (_stampAge < 0f) return;
            _stampAge += dt;

            if (!_stampLanded && _stampAge >= SlamTime)
            {
                // Impact: the wall rattles and scraps fly out from under the slip.
                _stampLanded = true;
                _shakeAmplitude = _stampShake;
                _shakeTimer = _cfg.ShakeDuration;
                SpawnConfetti(LocalOf(_stamp.position), StampScraps, _stampColor, _stampColor, 0f, 360f, 0f);
            }

            if (_stampAge >= _cfg.BannerDuration)
            {
                _stampAge = -1f;
                _stamp.gameObject.SetActive(false);
                return;
            }

            ApplyStamp();
        }

        private void ApplyStamp()
        {
            float age = _stampAge;
            float scaleX, scaleY, alpha = 1f, tilt = StampTilt;
            var pos = _stampHome;

            if (age < SlamTime)
            {
                // Flies at the wall: starts large, speeds up, no bounce before the hit.
                float t = age / SlamTime;
                scaleX = scaleY = Mathf.Lerp(SlamFromScale, 1f, t * t);
                alpha = Mathf.Clamp01(t * 2.5f);
                tilt += 6f * (1f - t);
            }
            else
            {
                float k = 0.1f * Ease.Punch((age - SlamTime) / SquashTime);
                scaleX = 1f + k;
                scaleY = 1f - k;
            }

            float left = _cfg.BannerDuration - age;
            if (left < PeelTime)
            {
                // Comes unstuck and drops off the wall.
                float u = 1f - Mathf.Clamp01(left / PeelTime);
                pos.y -= 260f * u * u;
                tilt -= 14f * u;
                alpha = 1f - u * u;
            }

            _stamp.anchoredPosition = pos;
            _stamp.localScale = new Vector3(scaleX, scaleY, 1f);
            _stamp.localRotation = Quaternion.Euler(0f, 0f, tilt);
            _stampGroup.alpha = alpha;
        }

        private void UpdateShake(float dt)
        {
            if (_shakeTimer <= 0f) return;
            _shakeTimer -= dt;
            float strength = _shakeAmplitude * Mathf.Clamp01(_shakeTimer / _cfg.ShakeDuration);
            // Two sine waves instead of random jumps: a rattle, not a flicker.
            _shakeRoot.anchoredPosition = _shakeTimer > 0f
                ? new Vector2(Mathf.Sin(_time * 61f), Mathf.Cos(_time * 47f)) * strength
                : Vector2.zero;
        }

        private void UpdateFx(float dt)
        {
            for (int i = _fx.Count - 1; i >= 0; i--)
            {
                var fx = _fx[i];
                bool waiting = fx.Age < 0f;
                fx.Age += dt;
                if (waiting && fx.Rect != null)
                {
                    if (fx.Age < 0f) continue;
                    fx.Rect.gameObject.SetActive(true);
                }

                if (fx.Rect == null || fx.Age >= fx.Life)
                {
                    if (fx.Rect != null) Destroy(fx.Rect.gameObject);
                    _fx.RemoveAt(i);
                    continue;
                }

                if (fx.Drag > 0f) fx.Velocity *= Mathf.Exp(-fx.Drag * dt);
                fx.Velocity.y -= fx.Gravity * dt;
                if (fx.PopTime > 0f)
                    fx.Rect.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, Ease.OutBack(fx.Age / fx.PopTime));
                fx.Rect.anchoredPosition += fx.Velocity * dt;
                fx.Rect.localEulerAngles += new Vector3(0f, 0f, fx.Spin * dt);

                // Stays solid for the first half, then fades.
                float fade = Mathf.Clamp01((1f - fx.Age / fx.Life) * 2f);
                if (fx.Group != null)
                {
                    fx.Group.alpha = fade;
                }
                else
                {
                    var c = fx.Color;
                    c.a *= fade;
                    fx.Graphic.color = c;
                }
            }
        }

        private void SpawnPopup(string text, Vector2 localPos, Color color, float size)
        {
            var label = _ui.CreateText("Popup", _effects, text, size, color, TextAlignmentOptions.Center,
                FontStyles.Bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            // Dark outline: the points stay readable on the wood whatever the tier colour.
            label.outlineWidth = 0.2f;
            label.outlineColor = PopupOutline;
            var rt = label.rectTransform;
            UiFactory.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), localPos, new Vector2(320f, size * 1.4f));
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-7f, 7f));
            rt.localScale = Vector3.one * 0.4f;
            AddFx(rt, label, new Vector2(0f, _cfg.PopupRise / _cfg.PopupDuration), 0f, 0f, _cfg.PopupDuration)
                .PopTime = 0.2f;
        }

        // Scraps of paper thrown out between two angles (degrees, 90 = up), tumbling as they fall.
        private void SpawnConfetti(Vector2 localPos, int count, Color mainColor, Color accent, float minAngle,
            float maxAngle, float delay)
        {
            for (int i = 0; i < count; i++)
            {
                Color tint;
                switch (Random.Range(0, 5))
                {
                    case 0: tint = PaperCream; break;
                    case 1: tint = HazardYellow; break;
                    case 2: tint = accent; break;
                    case 3: tint = Color.Lerp(mainColor, Color.white, 0.45f); break;
                    default: tint = mainColor; break;
                }

                var scrap = _ui.CreateImage("Confetti", _effects, tint, false);
                var rt = scrap.rectTransform;
                UiFactory.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), localPos,
                    new Vector2(Random.Range(10f, 20f), Random.Range(6f, 11f)));
                rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));

                float angle = Random.Range(minAngle, maxAngle) * Mathf.Deg2Rad;
                float speed = Random.Range(380f, 760f);
                float spin = (Random.value < 0.5f ? -1f : 1f) * Random.Range(300f, 900f);
                var fx = AddFx(rt, scrap, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, ConfettiGravity,
                    spin, Random.Range(0.7f, 1.1f));
                fx.Drag = 1.2f;
                if (delay <= 0f) continue;
                fx.Age = -delay;
                rt.gameObject.SetActive(false);
            }
        }

        private Fx AddFx(RectTransform rt, Graphic graphic, Vector2 velocity, float gravity, float spin, float life)
        {
            var fx = new Fx
            {
                Rect = rt, Graphic = graphic, Velocity = velocity, Gravity = gravity, Spin = spin, Life = life,
                Color = graphic.color
            };
            _fx.Add(fx);
            return fx;
        }

        private Vector2 LocalOf(Vector3 worldPos)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_effects, screen, null, out var local);
            return local;
        }

        private Vector2 TopCenterOf(SortTarget target)
        {
            var corners = new Vector3[4];
            ((RectTransform)target.transform).GetWorldCorners(corners);
            return LocalOf((corners[1] + corners[2]) * 0.5f);
        }
    }
}
