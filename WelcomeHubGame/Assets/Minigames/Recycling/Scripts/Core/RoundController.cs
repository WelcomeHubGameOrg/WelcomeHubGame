using System.Collections.Generic;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Owns the round's item queue, timer and belt speed (§4.1).</summary>
    public sealed class RoundController
    {
        private readonly RoundConfig _config;
        private List<WasteItemData> _queue = new List<WasteItemData>();
        private int _nextIndex;
        private float _elapsed;

        /// <summary>Creates a controller using <paramref name="config"/>.</summary>
        public RoundController(RoundConfig config) => _config = config;

        /// <summary>Seconds left in the round.</summary>
        public float TimeRemaining { get; private set; }

        /// <summary>Number of items planned for this round.</summary>
        public int TotalItems => _queue.Count;

        /// <summary>True once every planned item has been spawned.</summary>
        public bool AllSpawned => _nextIndex >= _queue.Count;

        /// <summary>True when the timer has reached 0.</summary>
        public bool IsTimeUp => TimeRemaining <= 0f;

        /// <summary>True during the final rush (last <see cref="RoundConfig.RushDuration"/> seconds).</summary>
        public bool IsRush => TimeRemaining <= _config.RushDuration;

        /// <summary>Current belt speed in px/s: ramps from start to end speed, multiplied during the rush.</summary>
        public float CurrentBeltSpeed
        {
            get
            {
                float speed = Mathf.Lerp(_config.BeltSpeedStart, _config.BeltSpeedEnd, _elapsed / _config.RoundDuration);
                return IsRush ? speed * _config.RushSpeedMultiplier : speed;
            }
        }

        /// <summary>Builds a new item list (pantti items spread out) and resets the timer.</summary>
        public void Begin(System.Random rng)
        {
            var items = RoundItemPicker.Pick(_config.ItemPool, _config.GuaranteedItems, _config.ItemsPerRound,
                _config.MinPanttiItems, _config.MinTrapItems, rng);
            _queue = RoundItemPicker.SpreadPantti(items, _config.MinGapBetweenPantti, rng);
            _nextIndex = 0;
            _elapsed = 0f;
            TimeRemaining = _config.RoundDuration;
        }

        /// <summary>Advances the timer by <paramref name="deltaTime"/> seconds.</summary>
        public void Tick(float deltaTime)
        {
            _elapsed += deltaTime;
            TimeRemaining = Mathf.Max(0f, TimeRemaining - deltaTime);
        }

        /// <summary>Returns the next item when the belt start has room for it.</summary>
        public bool TryTakeNextItem(bool beltHasRoom, out WasteItemData item)
        {
            item = null;
            if (AllSpawned || !beltHasRoom) return false;
            item = _queue[_nextIndex++];
            return true;
        }
    }
}
