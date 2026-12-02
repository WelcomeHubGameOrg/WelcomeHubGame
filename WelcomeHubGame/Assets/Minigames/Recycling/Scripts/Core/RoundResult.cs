using System.Collections.Generic;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Immutable summary of a finished round, shown on the end screen.</summary>
    public sealed class RoundResult
    {
        /// <summary>Creates a result.</summary>
        public RoundResult(int score, int correct, int wrong, int missed, int stars, float money, int lunches,
            IReadOnlyList<string> learned, bool won, bool inspectionFailed)
        {
            InspectionFailed = inspectionFailed;
            Score = score;
            Correct = correct;
            Wrong = wrong;
            Missed = missed;
            Stars = stars;
            Money = money;
            Lunches = lunches;
            Learned = learned;
            Won = won;
        }

        /// <summary>Final score.</summary>
        public int Score { get; }
        /// <summary>Correctly sorted items.</summary>
        public int Correct { get; }
        /// <summary>Wrongly sorted items.</summary>
        public int Wrong { get; }
        /// <summary>Items that reached the end of the conveyor.</summary>
        public int Missed { get; }
        /// <summary>Items the player had to handle (denominator for stars).</summary>
        public int Handled => Correct + Wrong + Missed;
        /// <summary>0–3 stars.</summary>
        public int Stars { get; }
        /// <summary>Pantti money collected, euros.</summary>
        public float Money { get; }
        /// <summary>Whole student lunches the money buys.</summary>
        public int Lunches { get; }
        /// <summary>Feedback sentences of mistakes (no duplicates, capped).</summary>
        public IReadOnlyList<string> Learned { get; }
        /// <summary>True when the round ended early because the mess meter was full.</summary>
        public bool InspectionFailed { get; }
        /// <summary>Whether the round counts as won for the map.</summary>
        public bool Won { get; }
    }
}
