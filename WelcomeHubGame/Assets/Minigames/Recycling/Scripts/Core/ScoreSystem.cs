using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // Points, combo and stats of a round.
    public sealed class ScoreSystem
    {
        private readonly RoundConfig _config;

        public ScoreSystem(RoundConfig config) => _config = config;

        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int Correct { get; private set; }
        public int Wrong { get; private set; }
        public int Missed { get; private set; }

        public void Reset()
        {
            Score = Combo = Correct = Wrong = Missed = 0;
        }

        // Returns the points with the combo bonus.
        public int RegisterCorrect()
        {
            Correct++;
            Combo++;
            int bonus = Mathf.Clamp(_config.ComboBonusStep * (Combo - 1), 0, _config.ComboBonusCap);
            int gained = _config.PointsCorrect + bonus;
            Add(gained);
            return gained;
        }

        public void RegisterWrong()
        {
            Wrong++;
            Combo = 0;
            Add(-_config.WrongPenalty);
        }

        public void RegisterMiss()
        {
            Missed++;
            Combo = 0;
            Add(-_config.MissPenalty);
        }

        public int Handled => Correct + Wrong + Missed;

        public int CalculateStars()
        {
            if (Handled <= 0) return 0;
            float ratio = (float)Correct / Handled;
            if (ratio >= _config.ThreeStarRatio) return 3;
            if (ratio >= _config.TwoStarRatio) return 2;
            if (ratio >= _config.OneStarRatio) return 1;
            return 0;
        }

        private void Add(int delta) => Score = Mathf.Max(0, Score + delta);
    }
}
