using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using global::Minigames.Backend;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Connects the minigame to the team's shared highscore backend (<see cref="MinigameApiClient"/>), the same
    /// way the Hiking, Blueberry and Self Check-out minigames do. Does nothing while the minigame id is 0.
    /// </summary>
    public sealed class RecyclingHighscores
    {
        private const string UnknownPlayerName = "Unknown player";
        private const int UserLookupLimit = 1000;

        private readonly int _minigameId;

        /// <summary>Creates the connection for the backend's id of this minigame (0 or less = switched off).</summary>
        public RecyclingHighscores(int minigameId)
        {
            _minigameId = minigameId;
        }

        /// <summary>False until the backend has given this minigame an id.</summary>
        public bool Enabled => _minigameId > 0;

        /// <summary>Sends the score of a finished round for the player saved on this device.</summary>
        /// <returns>True if the backend stored it; false when switched off, no player is saved, or the call failed.</returns>
        public async Task<bool> SubmitAsync(int score, DateTime startedAt, DateTime endedAt)
        {
            if (!Enabled) return false;

            string guid = CurrentPlayerGuid();
#if UNITY_EDITOR
            // In the editor the scene is usually started on its own, without the main menu that creates the
            // player. Register a test player once (same as the Self Check-out minigame) so scores can be tested.
            if (string.IsNullOrEmpty(guid)) guid = await RegisterEditorTesterAsync();
#endif
            if (string.IsNullOrEmpty(guid))
            {
                Debug.Log("[Recycling] No saved player (scene started without the main menu): score not submitted.");
                return false;
            }

            return await MinigameApiClient.SubmitScoreAsync(guid, score, _minigameId, startedAt, endedAt);
        }

        /// <summary>Loads the best scores of this minigame, best first.</summary>
        /// <returns>The entries, or null when switched off or the backend could not be reached.</returns>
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
