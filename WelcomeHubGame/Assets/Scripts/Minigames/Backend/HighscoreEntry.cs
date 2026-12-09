using System;
using UnityEngine;

namespace Minigames.Backend
{
    public readonly struct HighscoreEntry
    {
        public HighscoreEntry(string playerName, int score, bool isCurrentPlayer)
        {
            PlayerName = playerName;
            Score = score;
            IsCurrentPlayer = isCurrentPlayer;
        }
        
        public string PlayerName { get; }
        public int Score { get; }
        public bool IsCurrentPlayer { get; }
    }

    [Serializable]
    public sealed class ScoreListJson
    {
        public ScoreJson[] data = Array.Empty<ScoreJson>();
    }

    [Serializable]
    public sealed class ScoreJson
    {
        public string user_id;
        public int score;
    }

    [Serializable]
    public sealed class UserListJson
    {
        public UserJson[] data = Array.Empty<UserJson>();
    }

    [Serializable]
    public sealed class UserJson
    {
        public string guid;
        public string username;
    }
}

