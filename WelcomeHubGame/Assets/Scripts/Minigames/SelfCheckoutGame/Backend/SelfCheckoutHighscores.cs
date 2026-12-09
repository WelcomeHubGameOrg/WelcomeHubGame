using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;
using Minigames.Backend;

namespace Minigames.SelfCheckoutGame.Backend
{
    public sealed class SelfCheckoutHighscores
    {
        private const string UnknownPlayerName = "Unknown player";
        private const int UserLookupLimit = 1000;

        private readonly int _minigameId;
        private Task<Player> _testerRegistration;

        public SelfCheckoutHighscores(int minigameId)
        {
            _minigameId = minigameId;
        }

        private Task<Player> GetPlayerAsync()
        {
            var manager = PlayerSessionManager.Instance;
            var player = manager != null ? manager.GetPlayer() : null;
            if (player != null) 
                return Task.FromResult(player);
            
            #if UNITY_EDITOR
            if (manager != null)
                return _testerRegistration ??= RegisterEditorPlayerAsync(manager);
            #endif
            
            return Task.FromResult<Player>(null);
        }
        
        #if UNITY_EDITOR
        private async Task<Player> RegisterEditorPlayerAsync(PlayerSessionManager manager)
        {
            var player = await manager.RegisterNewPlayerAsync($"EditorTester_{Random.Range(1000, 10000)}");
            if (player == null) _testerRegistration = null;
            return player;
        }
        #endif

        public async Task<bool> SubmitAsync(int score, DateTime startedAt, DateTime endedAt)
        {
            var player = await GetPlayerAsync();
            if (player == null) return false;
            
            return await MinigameApiClient.SubmitScoreAsync(player.guid, score, _minigameId, startedAt, endedAt);
        }

        public async Task<List<HighscoreEntry>> GetTopAsync(int count)
        {
            var scoresJson = await MinigameApiClient.GetHighscoresAsync(_minigameId, count);
            var usersJson = await MinigameApiClient.GetUsersAsync(UserLookupLimit);
            if (scoresJson == null || usersJson == null) return null;

            try
            {
                var names = new Dictionary<string, string>();
                foreach (var user in JsonUtility.FromJson<UserListJson>(usersJson).data)
                    names.TryAdd(user.guid, user.username);

                var manager = PlayerSessionManager.Instance;
                var myGuid = manager != null ? manager.GetPlayer()?.guid : null;
                var result = new List<HighscoreEntry>();
                foreach (var entry in JsonUtility.FromJson<ScoreListJson>(scoresJson).data)
                {
                    var name = names.TryGetValue(entry.user_id, out var found) ? found : UnknownPlayerName;
                    result.Add(new HighscoreEntry(name, entry.score, entry.user_id == myGuid));
                }

                return result;
            }
            catch (ArgumentException e)
            {
                Debug.LogError($"Failed to parse highscore JSON: {e.Message}");
                return null;
            }
        }
    }
}


