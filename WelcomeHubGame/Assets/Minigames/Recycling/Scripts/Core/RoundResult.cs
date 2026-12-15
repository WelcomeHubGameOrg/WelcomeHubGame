using System.Collections.Generic;

namespace WelcomeHub.Minigames.Recycling
{
    // What the end screen shows.
    public sealed class RoundResult
    {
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

        public int Score { get; }
        public int Correct { get; }
        public int Wrong { get; }
        public int Missed { get; }
        public int Handled => Correct + Wrong + Missed;
        public int Stars { get; }
        public float Money { get; }
        public int Lunches { get; }
        public IReadOnlyList<string> Learned { get; }
        public bool InspectionFailed { get; }
        public bool Won { get; }
    }
}
