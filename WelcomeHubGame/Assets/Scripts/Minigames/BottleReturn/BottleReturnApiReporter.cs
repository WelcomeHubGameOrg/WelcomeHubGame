using System;
using System.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class BottleReturnApiReporter
{
    private const string GuestPrefix = "BottleReturn_";
    private readonly int minigameId;
    private static string cachedGuestGuid;
    private static Task<string> guestRegistration;

    public BottleReturnApiReporter(int minigameId)
    {
        this.minigameId = minigameId;
    }

    public async Task<bool> SubmitResultAsync(int score, DateTime startedAt, DateTime endedAt)
    {
        if (minigameId <= 0)
        {
            Debug.Log("BottleReturnApiReporter: minigame ID is unassigned; skipping API submission for score=" + score + ".");
            return false;
        }

        string playerGuid = GetSessionPlayerGuid();
        if (string.IsNullOrEmpty(playerGuid))
        {
            playerGuid = await EnsureGuestPlayerGuidAsync();
        }

        if (string.IsNullOrEmpty(playerGuid))
        {
            Debug.LogWarning("BottleReturnApiReporter: Could not resolve a player GUID; score submission skipped.");
            return false;
        }

        Debug.Log("BottleReturnApiReporter: submitting score " + score + " for minigame ID " + minigameId + ".");
        bool submitted = await MinigameApiClient.SubmitScoreAsync(playerGuid, score, minigameId, startedAt, endedAt);
        if (!submitted)
        {
            Debug.LogWarning("BottleReturnApiReporter: score submission failed.");
        }
        else
        {
            Debug.Log("BottleReturnApiReporter: score submitted.");
        }

        return submitted;
    }

    private static Task<string> EnsureGuestPlayerGuidAsync()
    {
        if (!string.IsNullOrEmpty(cachedGuestGuid))
        {
            return Task.FromResult(cachedGuestGuid);
        }

        return guestRegistration ?? (guestRegistration = RegisterGuestAsync());
    }

    private static async Task<string> RegisterGuestAsync()
    {
        try
        {
            string guestName = GuestPrefix + Random.Range(1000, 10000);
            Player guest = await MinigameApiClient.RegisterGuestAsync(guestName);
            if (guest != null && !string.IsNullOrEmpty(guest.guid))
            {
                cachedGuestGuid = guest.guid;
            }

            return cachedGuestGuid;
        }
        finally
        {
            guestRegistration = null;
        }
    }

    private static string GetSessionPlayerGuid()
    {
        Type type = Type.GetType("PlayerSessionManager");
        if (type == null)
        {
            return null;
        }

        object instance = type.GetProperty("Instance")?.GetValue(null, null);
        if (instance == null)
        {
            return null;
        }

        Player player = type.GetMethod("GetPlayer")?.Invoke(instance, null) as Player;
        return player != null && !string.IsNullOrEmpty(player.guid) ? player.guid : null;
    }
}
