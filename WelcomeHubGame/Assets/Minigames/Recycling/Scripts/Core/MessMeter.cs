using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Mess meter (§4.4): misses and wrong sorts fill it, correct sorts clean it; full = inspection failed.</summary>
    public sealed class MessMeter
    {
        private readonly RoundConfig _config;

        /// <summary>Creates a meter using the numbers from <paramref name="config"/>.</summary>
        public MessMeter(RoundConfig config) => _config = config;

        /// <summary>Current mess, 0 … <see cref="RoundConfig.MessMax"/>.</summary>
        public float Value { get; private set; }

        /// <summary>Fill level 0–1.</summary>
        public float Normalized => _config.MessMax > 0f ? Mathf.Clamp01(Value / _config.MessMax) : 0f;

        /// <summary>True when the meter is full (the inspection fails).</summary>
        public bool IsFull => _config.MessMax > 0f && Value >= _config.MessMax - 0.0001f;

        /// <summary>Empties the meter.</summary>
        public void Reset() => Value = 0f;

        /// <summary>Adds mess for a missed item.</summary>
        public void AddMiss() => Change(_config.MessPerMiss);

        /// <summary>Adds mess for a wrong sort.</summary>
        public void AddWrong() => Change(_config.MessPerWrong);

        /// <summary>Removes mess for a correct sort.</summary>
        public void Clean() => Change(-_config.MessCleanPerCorrect);

        private void Change(float delta) => Value = Mathf.Clamp(Value + delta, 0f, Mathf.Max(0f, _config.MessMax));
    }
}
