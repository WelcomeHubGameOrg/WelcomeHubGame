using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using global::Minigames.Backend;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // Sends scores to the team backend and loads the top list. Switched off when the id is 0.
    public sealed class RecyclingHighscores
    {
        private const string UnknownPlayerName = "Unknown player";
        private const int UserLookupLimit = 1000;

        private readonly int _minigameId;

        public RecyclingHighscores(int minigameId)
        {
            _minigameId = minigameId;
        }

        public bool Enabled => _minigameId > 0;

        public async Task<bool> SubmitAsync(int score, DateTime startedAt, DateTime endedAt)
        {
            if (!Enabled) return false;

            string guid = CurrentPlayerGuid();
#if UNITY_EDITOR
            // No main menu when testing the scene alone, so make a test player like Self Check-out does.
            if (string.IsNullOrEmpty(guid)) guid = await RegisterEditorTesterAsync();
#endif
            if (string.IsNullOrEmpty(guid))
            {
                Debug.Log("[Recycling] No saved player (scene started without the main menu): score not submitted.");
                return false;
            }

            return await MinigameApiClient.SubmitScoreAsync(guid, score, _minigameId, startedAt, endedAt);
        }

        // Returns null if the backend can't be reached.
        public async Task<IReadOnlyList<HighscoreEntry>> GetTopAsync(int count)
        {
            if (!Enabled) return null;

            string scoresJson = await MinigameApiClient.GetHighscoresAsync(_minigameId, count);
            string usersJson = await MinigameApiClient.GetUsersAsync(UserLookupLimit);
            if (scoresJson == null || usersJson == null) return null;

            try
            {
                var names = new Dictionary<string, string>();
                foreach (var user in JsonUtility.FromJson<UserListJson>(usersJson).data)
                    if (!string.IsNullOrEmpty(user.guid)) names.TryAdd(user.guid, user.username);

                string myGuid = CurrentPlayerGuid();
                var result = new List<HighscoreEntry>();
                foreach (var entry in JsonUtility.FromJson<ScoreListJson>(scoresJson).data)
                {
                    string name = entry.user_id != null && names.TryGetValue(entry.user_id, out var found)
                        ? found
                        : UnknownPlayerName;
                    result.Add(new HighscoreEntry(name, entry.score, entry.user_id == myGuid));
                }

                return result;
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning($"[Recycling] Could not read the highscores: {e.Message}");
                return null;
            }
        }

#if UNITY_EDITOR
        private static async Task<string> RegisterEditorTesterAsync()
        {
            var session = PlayerSessionManager.Instance;
            if (session == null) return null;
            var player = await session.RegisterNewPlayerAsync($"EditorTester_{UnityEngine.Random.Range(1000, 10000)}");
            if (player != null) Debug.Log($"[Recycling] Registered editor test player '{player.username}'.");
            return player?.guid;
        }
#endif

        private static string CurrentPlayerGuid()
        {
            var session = PlayerSessionManager.Instance;
            var player = session != null ? session.GetPlayer() : null;
            return player?.guid;
        }
    }
}
