using System.Collections.Generic;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Owns the round's item queue, timer and belt speed (§4.1). The queue never runs dry: when the first batch
    /// is used up a refill batch is appended, so the round always lasts until the timer ends.
    /// </summary>
    public sealed class RoundController
    {
        private readonly RoundConfig _config;
        private readonly List<WasteItemData> _queue = new List<WasteItemData>();
        private System.Random _rng;
        private int _nextIndex;
        private float _elapsed;

        /// <summary>Creates a controller using <paramref name="config"/>.</summary>
        public RoundController(RoundConfig config) => _config = config;

        /// <summary>Seconds left in the round.</summary>
        public float TimeRemaining { get; private set; }

        /// <summary>True when the timer has reached 0.</summary>
        public bool IsTimeUp => TimeRemaining <= 0f;

        /// <summary>True during the final rush (last <see cref="RoundConfig.RushDuration"/> seconds).</summary>
        public bool IsRush => TimeRemaining > 0f && TimeRemaining <= _config.RushDuration;

        /// <summary>Current belt speed in px/s: ramps from start to end speed, multiplied during the rush.</summary>
        public float CurrentBeltSpeed
        {
            get
            {
                float speed = Mathf.Lerp(_config.BeltSpeedStart, _config.BeltSpeedEnd, _elapsed / _config.RoundDuration);
                return IsRush ? speed * _config.RushSpeedMultiplier : speed;
            }
        }

        /// <summary>Builds the first batch (with guaranteed items, pantti spread out) and resets the timer.</summary>
        public void Begin(System.Random rng)
        {
            _rng = rng;
            _queue.Clear();
            var first = RoundItemPicker.Pick(_config.ItemPool, _config.GuaranteedItems, _config.ItemsPerRound,
                _config.MinPanttiItems, _config.MinTrapItems, rng);
            Append(first);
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

        /// <summary>Returns the next item when the belt start has room for it, refilling the queue if needed.</summary>
        public bool TryTakeNextItem(bool beltHasRoom, out WasteItemData item)
        {
            item = null;
            if (!beltHasRoom) return false;

            if (_nextIndex >= _queue.Count)
            {
                var refill = RoundItemPicker.Pick(_config.ItemPool, null, _config.RefillBatchSize,
                    _config.RefillMinPantti, 0, _rng);
                Append(refill);
            }

            if (_nextIndex >= _queue.Count) return false; // empty item pool
            item = _queue[_nextIndex++];
            return true;
        }

        private void Append(List<WasteItemData> batch)
        {
            var spread = RoundItemPicker.SpreadPantti(batch, _config.MinGapBetweenPantti, _rng);

            // Keep pantti items apart across the batch boundary too: move a non-pantti item to the front,
            // but only one whose removal does not leave two pantti items side by side.
            if (_queue.Count > 0 && _queue[_queue.Count - 1].HasDeposit && spread.Count > 0 && spread[0].HasDeposit)
            {
                for (int i = 1; i < spread.Count; i++)
                {
                    if (spread[i].HasDeposit) continue;
                    bool panttiBefore = spread[i - 1].HasDeposit;
                    bool panttiAfter = i + 1 < spread.Count && spread[i + 1].HasDeposit;
                    if (panttiBefore && panttiAfter) continue;

                    var other = spread[i];
                    spread.RemoveAt(i);
                    spread.Insert(0, other);
                    break;
                }
            }

            _queue.AddRange(spread);
        }
    }
}
