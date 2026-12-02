namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>States of <see cref="RecyclingGameManager"/>.</summary>
    public enum GameState
    {
        /// <summary>Intro screen or tutorial overlay is shown.</summary>
        Intro,
        /// <summary>A round is running.</summary>
        Playing,
        /// <summary>Round frozen, pause menu shown.</summary>
        Paused,
        /// <summary>End screen shown.</summary>
        Ended
    }
}
