using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

// Connects the blueberry minigame to the shared highscore backend (Backend/MinigameApiClient.cs).
// It only CALLS the existing team code — MinigameApiClient, Player and (if present) PlayerSessionManager
// are used as they are and never modified.
//
// Flow (same idea as the Hiking minigame's HikeHighscores):
//   1. Take the player who registered on the main map (PlayerSessionManager on main).
//   2. If there is none (scene started on its own in the Editor), register a temporary guest
//      "BlueberryTester_XXXX" once per session — exactly like Hiking does with "HikingTester_".
//   3. Submit the run score with this minigame's id, then fetch the top list for the end screen.
public static class BlueberryHighscores
{
    // Database id of the blueberry minigame on the backend. Hiking uses 1.
    // TODO: confirm with the backend owner that 2 is reserved for Blueberry.
    public const int MinigameId = 2;

    private const string TesterNamePrefix = "BlueberryTester_";
    private const string UnknownPlayerName = "Unknown picker";
    private const int UserLookupLimit = 1000;

    private static string testerGuid;
    private static Task<string> testerRegistration;

    public struct Entry
    {
        public string PlayerName;
        public int Score;
        public bool IsCurrentPlayer;
    }

    // ------------------------------------------------------------------ player

    /// <summary>Returns the GUID of the current player, registering a test guest if needed. Null on failure.</summary>
    public static Task<string> EnsurePlayerAsync()
    {
        string sessionGuid = GetSessionPlayerGuid();
        if (!string.IsNullOrEmpty(sessionGuid)) return Task.FromResult(sessionGuid);
        if (!string.IsNullOrEmpty(testerGuid)) return Task.FromResult(testerGuid);
        return testerRegistration ??= RegisterTesterAsync();
    }

    public static string CurrentPlayerGuid => GetSessionPlayerGuid() ?? testerGuid;

    private static async Task<string> RegisterTesterAsync()
    {
        Player tester = await MinigameApiClient.RegisterGuestAsync(TesterNamePrefix + Random.Range(1000, 10000));
        if (tester == null)
        {
            testerRegistration = null; // allow a retry next time
            return null;
        }
        testerGuid = tester.guid;
        return testerGuid;
    }

    // PlayerSessionManager lives on main (shared code, not ours). It is looked up by name so this file
    // also compiles on branches that don't have it yet.
    private static string GetSessionPlayerGuid()
    {
        try
        {
            Type type = Type.GetType("PlayerSessionManager");
            if (type == null) return null;
            object instance = type.GetProperty("Instance")?.GetValue(null);
            if (instance == null) return null;
            Player player = type.GetMethod("GetPlayer")?.Invoke(instance, null) as Player;
            return player != null && !string.IsNullOrEmpty(player.guid) ? player.guid : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[BlueberryHighscores] Could not read PlayerSessionManager: {e.Message}");
            return null;
        }
    }

    // ------------------------------------------------------------------ submit / fetch

    public static async Task<bool> SubmitAsync(int score, DateTime startedAt, DateTime endedAt)
    {
        string guid = await EnsurePlayerAsync();
        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogWarning("[BlueberryHighscores] No player GUID — score not submitted.");
            return false;
        }
        string source = GetSessionPlayerGuid() != null ? "map session (PlayerSessionManager)" : "temporary tester";
        Debug.Log($"[BlueberryHighscores] Submitting score {score} (minigame {MinigameId}, player {guid} from {source})");
        bool ok = await MinigameApiClient.SubmitScoreAsync(guid, score, MinigameId, startedAt, endedAt);

        if (!ok)
        {
            // Debug help: most likely the backend has no minigame with this id, or the player GUID is unknown
            // to this server. Print the minigames the backend knows so the right id can be picked.
            string minigames = await MinigameApiClient.GetMinigamesAsync();
            Debug.LogWarning($"[BlueberryHighscores] Submit failed. Minigames known by the backend:\n{minigames}");
        }
        return ok;
    }

    /// <summary>Top scores of this minigame with player names. Null if the request failed.</summary>
    public static async Task<List<Entry>> GetTopAsync(int count)
    {
        string scoresJson = await MinigameApiClient.GetHighscoresAsync(MinigameId, count);
        string usersJson = await MinigameApiClient.GetUsersAsync(UserLookupLimit);
        if (scoresJson == null || usersJson == null) return null;

        try
        {
            var users = JsonUtility.FromJson<UserList>(usersJson)?.data ?? Array.Empty<UserJson>();
            var namesByGuid = users
                .Where(u => !string.IsNullOrEmpty(u.guid))
                .GroupBy(u => u.guid)
                .ToDictionary(g => g.Key, g => g.First().username);

            string me = CurrentPlayerGuid;
            var scores = JsonUtility.FromJson<ScoreList>(scoresJson)?.data ?? Array.Empty<ScoreJson>();
            return scores
                .Select(s => new Entry
                {
                    PlayerName = s.user_id != null && namesByGuid.TryGetValue(s.user_id, out var n) ? n : UnknownPlayerName,
                    Score = s.score,
                    IsCurrentPlayer = s.user_id == me
                })
                .OrderByDescending(e => e.Score)
                .Take(count)
                .ToList();
        }
        catch (ArgumentException e)
        {
            Debug.LogError($"[BlueberryHighscores] Failed to parse highscores: {e.Message}");
            return null;
        }
    }

    // Own JSON shapes (same format the Hiking game reads; kept separate so nothing of theirs is touched).
    [Serializable] private class ScoreList { public ScoreJson[] data; }
    [Serializable] private class ScoreJson { public string user_id; public int score; }
    [Serializable] private class UserList { public UserJson[] data; }
    [Serializable] private class UserJson { public string guid; public string username; }
}
