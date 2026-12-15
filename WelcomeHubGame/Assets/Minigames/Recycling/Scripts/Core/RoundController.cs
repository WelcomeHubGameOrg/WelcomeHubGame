using System.Collections.Generic;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // Item queue, timer and belt speed of a round. When the queue is empty it adds a new batch,
    // so items keep coming until the time is up.
    public sealed class RoundController
    {
        private readonly RoundConfig _config;
        private readonly List<WasteItemData> _queue = new List<WasteItemData>();
        private System.Random _rng;
        private int _nextIndex;
        private float _elapsed;

        public RoundController(RoundConfig config) => _config = config;

        public float TimeRemaining { get; private set; }
        public bool IsTimeUp => TimeRemaining <= 0f;
        public bool IsRush => TimeRemaining > 0f && TimeRemaining <= _config.RushDuration;

        public float CurrentBeltSpeed
        {
            get
            {
                float speed = Mathf.Lerp(_config.BeltSpeedStart, _config.BeltSpeedEnd, _elapsed / _config.RoundDuration);
                return IsRush ? speed * _config.RushSpeedMultiplier : speed;
            }
        }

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

        public void Tick(float deltaTime)
        {
            _elapsed += deltaTime;
            TimeRemaining = Mathf.Max(0f, TimeRemaining - deltaTime);
        }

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

            // The old batch may end with pantti and the new one start with it. Then move another item to the front,
            // but not one that stands between two pantti items.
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
