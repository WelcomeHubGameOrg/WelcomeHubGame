using System.Collections.Generic;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Owns the round's item queue, timer and spawn pacing (§4.1).</summary>
    public sealed class RoundController
    {
        private readonly RoundConfig _config;
        private List<WasteItemData> _queue = new List<WasteItemData>();
        private int _nextIndex;
        private float _elapsed;
        private float _spawnCooldown;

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

        /// <summary>Current spawn interval, lerped from start to end value over the round.</summary>
        public float CurrentSpawnInterval =>
            Mathf.Lerp(_config.SpawnIntervalStart, _config.SpawnIntervalEnd, _elapsed / _config.RoundDuration);

        /// <summary>Builds a new item list and resets the timer. The first item spawns immediately.</summary>
        public void Begin(System.Random rng)
        {
            _queue = RoundItemPicker.Pick(_config.ItemPool, _config.GuaranteedItems, _config.ItemsPerRound,
                _config.MinPanttiItems, _config.MinTrapItems, rng);
            _nextIndex = 0;
            _elapsed = 0f;
            _spawnCooldown = 0f;
            TimeRemaining = _config.RoundDuration;
        }

        /// <summary>Advances the timer by <paramref name="deltaTime"/> seconds.</summary>
        public void Tick(float deltaTime)
        {
            _elapsed += deltaTime;
            _spawnCooldown -= deltaTime;
            TimeRemaining = Mathf.Max(0f, TimeRemaining - deltaTime);
        }

        /// <summary>Returns the next item if one is due and there is room on screen.</summary>
        public bool TryTakeNextItem(int itemsOnScreen, out WasteItemData item)
        {
            item = null;
            if (AllSpawned || _spawnCooldown > 0f || itemsOnScreen >= _config.MaxItemsOnScreen)
                return false;

            item = _queue[_nextIndex++];
            _spawnCooldown = CurrentSpawnInterval;
            return true;
        }
    }
}
