using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Combo juice (§7.2.1, §7.2.2): counter "xN" that springs and grows with the streak, floating points, paper
    /// confetti thrown out of the bin, milestone banners with screen shake, a pulsing edge glow at high combos, and
    /// a "Combo lost" break effect.
    /// Listens to manager events only.
    /// </summary>
    public sealed class ComboFeedback : MonoBehaviour
    {
        private sealed class Fx
        {
            public RectTransform Rect;
            public Graphic Graphic;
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
        private const float BannerTilt = -3f;
        private static readonly Color PaperCream = new Color(0.97f, 0.95f, 0.89f);
        private static readonly Color HazardYellow = new Color(0.98f, 0.78f, 0.16f);

        private readonly List<Fx> _fx = new List<Fx>();
        private ComboFeedbackConfig _cfg;
        private UiFactory _ui;
        private RectTransform _shakeRoot;
        private RectTransform _effects;
        private TextMeshProUGUI _counter;
        private TextMeshProUGUI _banner;
        private Image[] _edges;
        private RecyclingGameManager _manager;

        private int _combo;
        private float _popTimer;
        private float _bannerTimer;
        private float _shakeTimer;
        private float _shakeAmplitude;
        private float _time;

        /// <summary>Assigns the widgets and the layer that shakes.</summary>
        public void Setup(ComboFeedbackConfig cfg, UiFactory ui, RectTransform shakeRoot, RectTransform effects,
            TextMeshProUGUI counter, TextMeshProUGUI banner, Image[] edges)
        {
            _cfg = cfg;
            _ui = ui;
            _shakeRoot = shakeRoot;
            _effects = effects;
            _counter = counter;
            _banner = banner;
            _edges = edges;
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

            _counter.gameObject.SetActive(true);
            _counter.text = "x" + combo;
            _counter.fontSize = size;
            _counter.color = color;
            _popTimer = _cfg.PopDuration;

            SpawnPopup("+" + points, TopCenterOf(target), color, Mathf.Max(36f, size * 0.55f));
            SpawnConfetti(LocalOf(target.DropPoint), _cfg.SparklesOf(combo), target.Data.Color, color);

            if (!_cfg.IsMilestone(combo)) return;
            _shakeAmplitude = _cfg.ShakeOf(combo);
            _shakeTimer = _cfg.ShakeDuration;
            _banner.text = _cfg.BannerOf(combo) + "  x" + combo;
            _banner.color = color;
            _bannerTimer = _cfg.BannerDuration;
            _banner.gameObject.SetActive(true);
        }

        private void HandleLost(int previousCombo)
        {
            _combo = 0;
            if (_counter.gameObject.activeSelf)
            {
                // The counter "breaks": a copy falls and spins away.
                var shard = _ui.CreateText("CounterShard", _effects, "x" + previousCombo, _counter.fontSize,
                    _counter.color, TextAlignmentOptions.Center, FontStyles.Bold);
                shard.textWrappingMode = TextWrappingModes.NoWrap;
                shard.rectTransform.sizeDelta = _counter.rectTransform.sizeDelta;
                shard.rectTransform.position = _counter.rectTransform.position;
                AddFx(shard.rectTransform, shard, new Vector2(Random.Range(-90f, 90f), 160f), 1300f,
                    Random.Range(-260f, 260f), 0.8f);
            }

            _counter.gameObject.SetActive(false);
            SpawnPopupAt(_counter.rectTransform.position, _cfg.LostText, _cfg.LostColor, 40f);
        }

        // Small combos (below LostFrom) break without the shatter effect: just hide the counter so it never shows
        // a combo the player no longer has. Larger ones were already handled by HandleLost (raised first).
        private void HandleComboChanged(int combo)
        {
            if (combo > 0) return;
            _combo = 0;
            _counter.gameObject.SetActive(false);
        }

        private void HandleRoundEnded(RoundResult _) => ResetAll();

        private void ResetAll()
        {
            foreach (var fx in _fx)
                if (fx.Rect != null) Destroy(fx.Rect.gameObject);
            _fx.Clear();
            _combo = 0;
            _popTimer = _bannerTimer = _shakeTimer = 0f;
            if (_counter != null) _counter.gameObject.SetActive(false);
            if (_banner != null) _banner.gameObject.SetActive(false);
            if (_shakeRoot != null) _shakeRoot.anchoredPosition = Vector2.zero;
            if (_counter != null) _counter.rectTransform.localRotation = Quaternion.Euler(0f, 0f, CounterTilt);
            if (_banner != null) _banner.rectTransform.localRotation = Quaternion.Euler(0f, 0f, BannerTilt);
            SetEdgeAlpha(0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused
            _time += dt;

            UpdateCounter(dt);
            UpdateBanner(dt);
            UpdateShake(dt);
            SetEdgeAlpha(_combo >= _cfg.Tier3From
                ? _cfg.EdgeGlowAlpha * (0.6f + 0.4f * Mathf.Sin(_time * 6f))
                : 0f);
            UpdateFx(dt);
        }

        private void UpdateCounter(float dt)
        {
            if (!_counter.gameObject.activeSelf) return;
            float scale = 1f;
            if (_popTimer > 0f)
            {
                _popTimer -= dt;
                // Starts big and springs back to its size instead of shrinking evenly.
                float t = 1f - Mathf.Clamp01(_popTimer / _cfg.PopDuration);
                scale = Mathf.LerpUnclamped(_cfg.PopScale, 1f, Ease.OutBack(t));
            }

            if (_combo >= _cfg.Tier3From)
            {
                scale *= 1f + 0.06f * Mathf.Sin(_time * 8f);
                _counter.color = Color.Lerp(_cfg.ColorOf(_combo), _cfg.Tier3Pulse, 0.5f + 0.5f * Mathf.Sin(_time * 8f));
            }
            _counter.rectTransform.localScale = Vector3.one * scale;
        }

        private void UpdateBanner(float dt)
        {
            if (_bannerTimer <= 0f) return;
            _bannerTimer -= dt;
            float t = 1f - Mathf.Clamp01(_bannerTimer / _cfg.BannerDuration); // 0 → 1
            float scale = Mathf.LerpUnclamped(0.3f, 1f, Ease.OutElastic(t / 0.45f));
            _banner.rectTransform.localScale = Vector3.one * scale;
            var c = _banner.color;
            c.a = t > 0.75f ? Mathf.Clamp01((1f - t) / 0.25f) : 1f;
            _banner.color = c;
            if (_bannerTimer <= 0f) _banner.gameObject.SetActive(false);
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
                var c = fx.Color;
                c.a *= 1f - fx.Age / fx.Life;
                fx.Graphic.color = c;
            }
        }

        private void SpawnPopup(string text, Vector2 localPos, Color color, float size)
        {
            var label = _ui.CreateText("Popup", _effects, text, size, color, TextAlignmentOptions.Center,
                FontStyles.Bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var rt = label.rectTransform;
            UiFactory.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), localPos, new Vector2(320f, size * 1.4f));
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-7f, 7f));
            rt.localScale = Vector3.one * 0.4f;
            AddFx(rt, label, new Vector2(0f, _cfg.PopupRise / _cfg.PopupDuration), 0f, 0f, _cfg.PopupDuration)
                .PopTime = 0.2f;
        }

        private void SpawnPopupAt(Vector3 worldPos, string text, Color color, float size)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_effects, screen, null, out var local);
            SpawnPopup(text, local, color, size);
        }

        // Scraps of paper in the bin's own colour, thrown up out of the bin, tumbling as they fall.
        private void SpawnConfetti(Vector2 localPos, int count, Color binColor, Color comboColor)
        {
            for (int i = 0; i < count; i++)
            {
                Color tint;
                switch (Random.Range(0, 5))
                {
                    case 0: tint = PaperCream; break;
                    case 1: tint = HazardYellow; break;
                    case 2: tint = comboColor; break;
                    case 3: tint = Color.Lerp(binColor, Color.white, 0.45f); break;
                    default: tint = binColor; break;
                }

                var scrap = _ui.CreateImage("Confetti", _effects, tint, false);
                var rt = scrap.rectTransform;
                UiFactory.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), localPos,
                    new Vector2(Random.Range(10f, 20f), Random.Range(6f, 11f)));
                rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));

                float angle = Random.Range(35f, 145f) * Mathf.Deg2Rad;
                float speed = Random.Range(380f, 760f);
                float spin = (Random.value < 0.5f ? -1f : 1f) * Random.Range(300f, 900f);
                var fx = AddFx(rt, scrap, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, ConfettiGravity,
                    spin, Random.Range(0.7f, 1.1f));
                fx.Drag = 1.2f;
                fx.Age = -ConfettiDelay;
                rt.gameObject.SetActive(false);
            }
        }

        private Fx AddFx(RectTransform rt, Graphic graphic, Vector2 velocity, float gravity, float spin, float life,
            Color? color = null)
        {
            var fx = new Fx
            {
                Rect = rt, Graphic = graphic, Velocity = velocity, Gravity = gravity, Spin = spin, Life = life,
                Color = color ?? graphic.color
            };
            _fx.Add(fx);
            if (color.HasValue) graphic.color = color.Value;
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
            Vector3 top = (corners[1] + corners[2]) * 0.5f;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, top);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_effects, screen, null, out var local);
            return local;
        }

        private void SetEdgeAlpha(float alpha)
        {
            if (_edges == null) return;
            foreach (var edge in _edges)
            {
                var c = edge.color;
                c.a = alpha;
                edge.color = c;
            }
        }
    }
}
