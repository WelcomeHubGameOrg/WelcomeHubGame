using System.Collections.Generic;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Immutable summary of a finished round, shown on the end screen.</summary>
    public sealed class RoundResult
    {
        /// <summary>Creates a result.</summary>
        public RoundResult(int score, int timeBonus, int correct, int wrong, int missed, int totalItems,
            int stars, float money, int lunches, IReadOnlyList<string> learned, bool won)
        {
            Score = score;
            TimeBonus = timeBonus;
            Correct = correct;
            Wrong = wrong;
            Missed = missed;
            TotalItems = totalItems;
            Stars = stars;
            Money = money;
            Lunches = lunches;
            Learned = learned;
            Won = won;
        }

        /// <summary>Final score including time bonus.</summary>
        public int Score { get; }
        /// <summary>Time bonus included in <see cref="Score"/>.</summary>
        public int TimeBonus { get; }
        /// <summary>Correctly sorted items.</summary>
        public int Correct { get; }
        /// <summary>Wrongly sorted items.</summary>
        public int Wrong { get; }
        /// <summary>Items that reached the end of the conveyor.</summary>
        public int Missed { get; }
        /// <summary>Items planned for the round (denominator for stars).</summary>
        public int TotalItems { get; }
        /// <summary>0–3 stars.</summary>
        public int Stars { get; }
        /// <summary>Pantti money collected, euros.</summary>
        public float Money { get; }
        /// <summary>Whole student lunches the money buys.</summary>
        public int Lunches { get; }
        /// <summary>Feedback sentences of mistakes (no duplicates, capped).</summary>
        public IReadOnlyList<string> Learned { get; }
        /// <summary>Whether the round counts as won for the map.</summary>
        public bool Won { get; }
    }
}
