using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Thresholds, colours, sizes and timings of the combo effects (§7.2.1). Visual/audio only; scoring is in <see cref="RoundConfig"/>.</summary>
    [CreateAssetMenu(fileName = "ComboFeedbackConfig", menuName = "Recycling/Combo Feedback Config")]
    public sealed class ComboFeedbackConfig : ScriptableObject
    {
        [Header("Tiers")]
        [Tooltip("Combo where tier 2 (orange, first stamp text) starts.")]
        [SerializeField, Min(2)] private int tier2From = 5;
        [Tooltip("Combo where tier 3 (red, second stamp text) starts.")]
        [SerializeField, Min(3)] private int tier3From = 10;
        [Tooltip("A milestone (banner, shake, jingle) every this many combos, from tier 2.")]
        [SerializeField, Min(1)] private int milestoneEvery = 5;
        [Tooltip("Losing a combo of at least this size shows 'Combo lost'.")]
        [SerializeField, Min(2)] private int lostFrom = 3;

        [Header("Colours")]
        [SerializeField] private Color tier1Start = Color.white;
        [SerializeField] private Color tier1End = new Color(1f, 0.86f, 0.25f);
        [SerializeField] private Color tier2 = new Color(1f, 0.56f, 0.12f);
        [SerializeField] private Color tier3 = new Color(1f, 0.24f, 0.2f);
        [Tooltip("Ink of the milestone stamp in tier 2 (dark, readable on cream paper).")]
        [SerializeField] private Color stampInkTier2 = new Color(0.13f, 0.42f, 0.27f);
        [Tooltip("Ink of the milestone stamp in tier 3.")]
        [SerializeField] private Color stampInkTier3 = new Color(0.72f, 0.13f, 0.11f);
        [SerializeField] private Color lost = new Color(0.65f, 0.67f, 0.7f);

        [Header("Counter")]
        [SerializeField, Min(10f)] private float tier1Size = 64f;
        [SerializeField, Min(10f)] private float tier2Size = 84f;
        [SerializeField, Min(10f)] private float tier3Size = 104f;
        [SerializeField, Min(1f)] private float popScale = 1.45f;
        [SerializeField, Min(0.01f)] private float popDuration = 0.25f;

        [Header("Effects")]
        [SerializeField, Min(0)] private int tier1Sparkles = 6;
        [SerializeField, Min(0)] private int tier2Sparkles = 14;
        [SerializeField, Min(0)] private int tier3Sparkles = 26;
        [SerializeField, Min(0f)] private float popupRise = 120f;
        [SerializeField, Min(0.1f)] private float popupDuration = 0.8f;
        [SerializeField, Min(0f)] private float tier2Shake = 6f;
        [SerializeField, Min(0f)] private float tier3Shake = 12f;
        [SerializeField, Min(0.01f)] private float shakeDuration = 0.2f;
        [Tooltip("How long the milestone stamp stays on the wall, seconds.")]
        [SerializeField, Min(0.6f)] private float bannerDuration = 1.5f;

        [Header("Texts")]
        [SerializeField] private string greatText = "Nice sorting";
        [SerializeField] private string fireText = "Sorting pro";
        [SerializeField] private string lostText = "Combo lost";

        /// <summary>Tier 1, 2 or 3 for <paramref name="combo"/>.</summary>
        public int TierOf(int combo) => combo >= tier3From ? 3 : combo >= tier2From ? 2 : 1;

        /// <summary>True when <paramref name="combo"/> is a milestone (x5, x10, x15… by default).</summary>
        public bool IsMilestone(int combo) => combo >= tier2From && combo % milestoneEvery == 0;

        /// <summary>Colour of the counter for <paramref name="combo"/>.</summary>
        public Color ColorOf(int combo)
        {
            switch (TierOf(combo))
            {
                case 3: return tier3;
                case 2: return tier2;
                default:
                    float t = tier2From <= 2 ? 1f : Mathf.Clamp01((combo - 1f) / (tier2From - 2f));
                    return Color.Lerp(tier1Start, tier1End, t);
            }
        }

        /// <summary>Counter font size for <paramref name="combo"/>.</summary>
        public float SizeOf(int combo) => TierOf(combo) == 3 ? tier3Size : TierOf(combo) == 2 ? tier2Size : tier1Size;

        /// <summary>Sparkle count for <paramref name="combo"/>.</summary>
        public int SparklesOf(int combo) => TierOf(combo) == 3 ? tier3Sparkles : TierOf(combo) == 2 ? tier2Sparkles : tier1Sparkles;

        /// <summary>Shake amplitude (px) at a milestone of <paramref name="combo"/>.</summary>
        public float ShakeOf(int combo) => TierOf(combo) == 3 ? tier3Shake : tier2Shake;

        /// <summary>Ink colour of the stamp at a milestone of <paramref name="combo"/>.</summary>
        public Color StampInkOf(int combo) => TierOf(combo) == 3 ? stampInkTier3 : stampInkTier2;

        /// <summary>Banner text at a milestone of <paramref name="combo"/>.</summary>
        public string BannerOf(int combo) => TierOf(combo) == 3 ? fireText : greatText;

        /// <summary>Combo where tier 3 starts.</summary>
        public int Tier3From => tier3From;
        /// <summary>Minimum combo for the "Combo lost" effect.</summary>
        public int LostFrom => lostFrom;
        /// <summary>Colour of the "Combo lost" text.</summary>
        public Color LostColor => lost;
        /// <summary>Counter pop scale.</summary>
        public float PopScale => popScale;
        /// <summary>Counter pop duration, seconds.</summary>
        public float PopDuration => popDuration;
        /// <summary>Floating points rise distance, px.</summary>
        public float PopupRise => popupRise;
        /// <summary>Floating points lifetime, seconds.</summary>
        public float PopupDuration => popupDuration;
        /// <summary>Shake duration, seconds.</summary>
        public float ShakeDuration => shakeDuration;
        /// <summary>Lifetime of the milestone stamp, seconds.</summary>
        public float BannerDuration => bannerDuration;
        /// <summary>"Combo lost" text.</summary>
        public string LostText => lostText;
    }
}
