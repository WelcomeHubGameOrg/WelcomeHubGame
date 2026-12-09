using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Easing curves for the hand-animated effects (§7.2.2). All take and clamp t in 0–1.</summary>
    public static class Ease
    {
        /// <summary>Fast start, soft landing.</summary>
        public static float OutCubic(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }

        /// <summary>Overshoots the end a little, then settles (a "pop").</summary>
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        /// <summary>Springs past the end a few times before settling.</summary>
        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * (2f * Mathf.PI / 3f)) + 1f;
        }

        /// <summary>A bump that goes 0 → peak → 0, strongest early (for squashes).</summary>
        public static float Punch(float t)
        {
            t = Mathf.Clamp01(t);
            return Mathf.Sin(t * Mathf.PI) * (1f - t);
        }
    }
}
