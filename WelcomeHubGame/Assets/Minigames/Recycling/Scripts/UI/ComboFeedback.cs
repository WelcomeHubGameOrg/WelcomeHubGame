using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Combo juice (§7.2.1): counter "xN" that pops and grows with the streak, floating points, sparkles from the bin,
    /// milestone banners with screen shake, a pulsing edge glow at high combos, and a "Combo lost" break effect.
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
        }

        private const float SparkleGravity = 900f;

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

            Vector2 at = TopCenterOf(target);
            SpawnPopup("+" + points, at, color, Mathf.Max(36f, size * 0.55f));
            SpawnSparkles(at, _cfg.SparklesOf(combo), color);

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
                scale = Mathf.Lerp(1f, _cfg.PopScale, Mathf.Clamp01(_popTimer / _cfg.PopDuration));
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
            float scale = t < 0.15f ? Mathf.Lerp(0.4f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, (t - 0.15f) / 0.2f);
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
            _shakeRoot.anchoredPosition = _shakeTimer > 0f ? Random.insideUnitCircle * strength : Vector2.zero;
        }

        private void UpdateFx(float dt)
        {
            for (int i = _fx.Count - 1; i >= 0; i--)
            {
                var fx = _fx[i];
                fx.Age += dt;
                if (fx.Rect == null || fx.Age >= fx.Life)
                {
                    if (fx.Rect != null) Destroy(fx.Rect.gameObject);
                    _fx.RemoveAt(i);
                    continue;
                }

                fx.Velocity.y -= fx.Gravity * dt;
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
            AddFx(rt, label, new Vector2(0f, _cfg.PopupRise / _cfg.PopupDuration), 0f, 0f, _cfg.PopupDuration);
        }

        private void SpawnPopupAt(Vector3 worldPos, string text, Color color, float size)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_effects, screen, null, out var local);
            SpawnPopup(text, local, color, size);
        }

        private void SpawnSparkles(Vector2 localPos, int count, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                var dot = _ui.CreateImage("Sparkle", _effects, color, false);
                dot.sprite = _ui.CircleSprite;
                float s = Random.Range(10f, 22f);
                UiFactory.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), localPos,
                    new Vector2(s, s));
                float angle = Random.Range(20f, 160f) * Mathf.Deg2Rad;
                float speed = Random.Range(220f, 520f);
                var tint = Color.Lerp(color, Color.white, Random.Range(0f, 0.5f));
                AddFx(dot.rectTransform, dot, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, SparkleGravity,
                    0f, Random.Range(0.45f, 0.75f), tint);
            }
        }

        private void AddFx(RectTransform rt, Graphic graphic, Vector2 velocity, float gravity, float spin, float life,
            Color? color = null)
        {
            _fx.Add(new Fx
            {
                Rect = rt, Graphic = graphic, Velocity = velocity, Gravity = gravity, Spin = spin, Life = life,
                Color = color ?? graphic.color
            });
            if (color.HasValue) graphic.color = color.Value;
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
