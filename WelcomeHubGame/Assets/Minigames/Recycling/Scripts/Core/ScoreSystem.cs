using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Points, combo and sort statistics (RECYCLING_GAME_RULES.md §4.2).</summary>
    public sealed class ScoreSystem
    {
        private readonly RoundConfig _config;

        /// <summary>Creates a score system using the numbers from <paramref name="config"/>.</summary>
        public ScoreSystem(RoundConfig config) => _config = config;

        /// <summary>Current score, never below 0.</summary>
        public int Score { get; private set; }
        /// <summary>Current combo (consecutive correct sorts).</summary>
        public int Combo { get; private set; }
        /// <summary>Correct sorts this round.</summary>
        public int Correct { get; private set; }
        /// <summary>Wrong sorts this round.</summary>
        public int Wrong { get; private set; }
        /// <summary>Missed items this round.</summary>
        public int Missed { get; private set; }

        /// <summary>Clears everything for a new round.</summary>
        public void Reset()
        {
            Score = Combo = Correct = Wrong = Missed = 0;
        }

        /// <summary>Registers a correct sort and returns the points gained.</summary>
        public int RegisterCorrect()
        {
            Correct++;
            Combo++;
            int bonus = Mathf.Clamp(_config.ComboBonusStep * (Combo - 1), 0, _config.ComboBonusCap);
            int gained = _config.PointsCorrect + bonus;
            Add(gained);
            return gained;
        }

        /// <summary>Registers a wrong sort: penalty and combo reset.</summary>
        public void RegisterWrong()
        {
            Wrong++;
            Combo = 0;
            Add(-_config.WrongPenalty);
        }

        /// <summary>Registers a missed item: penalty and combo reset.</summary>
        public void RegisterMiss()
        {
            Missed++;
            Combo = 0;
            Add(-_config.MissPenalty);
        }

        /// <summary>Adds the early-finish time bonus and returns it.</summary>
        public int AddTimeBonus(float remainingSeconds)
        {
            int bonus = Mathf.FloorToInt(Mathf.Max(0f, remainingSeconds)) * _config.TimeBonusPerSecond;
            Add(bonus);
            return bonus;
        }

        /// <summary>Stars for the share of <paramref name="totalItems"/> sorted correctly.</summary>
        public int CalculateStars(int totalItems)
        {
            if (totalItems <= 0) return 0;
            float ratio = (float)Correct / totalItems;
            if (ratio >= _config.ThreeStarRatio) return 3;
            if (ratio >= _config.TwoStarRatio) return 2;
            if (ratio >= _config.OneStarRatio) return 1;
            return 0;
        }

        private void Add(int delta) => Score = Mathf.Max(0, Score + delta);
    }
}
