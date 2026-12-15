using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // Goes up on misses and wrong sorts, down on correct ones. When it's full the inspection fails.
    public sealed class MessMeter
    {
        private readonly RoundConfig _config;

        public MessMeter(RoundConfig config) => _config = config;

        public float Value { get; private set; }
        public float Normalized => _config.MessMax > 0f ? Mathf.Clamp01(Value / _config.MessMax) : 0f;
        public bool IsFull => _config.MessMax > 0f && Value >= _config.MessMax - 0.0001f;

        public void Reset() => Value = 0f;

        public void AddMiss() => Change(_config.MessPerMiss);

        public void AddWrong() => Change(_config.MessPerWrong);

        public void Clean() => Change(-_config.MessCleanPerCorrect);

        private void Change(float delta) => Value = Mathf.Clamp(Value + delta, 0f, Mathf.Max(0f, _config.MessMax));
    }
}
