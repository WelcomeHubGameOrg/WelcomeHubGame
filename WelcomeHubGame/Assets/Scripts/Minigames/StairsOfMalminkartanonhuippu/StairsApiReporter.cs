using System;
using System.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StairsOfMalminkartanonhuippu
{
    public sealed class StairsApiReporter
    {
        private const string GuestPrefix = "StairsTester_";
        private readonly int _minigameId;
        private Task<string> _guestRegistration;

        public StairsApiReporter(int minigameId)
        {
            _minigameId = minigameId;
        }

        public async Task<string> EnsurePlayerGuidAsync()
        {
            if (PlayerSessionManager.Instance != null && PlayerSessionManager.Instance.HasPlayerSession())
            {
                Player sessionPlayer = PlayerSessionManager.Instance.GetPlayer();
                if (sessionPlayer != null && !string.IsNullOrEmpty(sessionPlayer.guid))
                    return sessionPlayer.guid;
            }

            if (StairsSession.HasPlayer)
                return StairsSession.PlayerGuid;

            _guestRegistration ??= RegisterFallbackGuestAsync();
            try
            {
                return await _guestRegistration;
            }
            finally
            {
                if (!StairsSession.HasPlayer)
                    _guestRegistration = null;
            }
        }

        private async Task<string> RegisterFallbackGuestAsync()
        {
            Player guest = await MinigameApiClient.RegisterGuestAsync($"{GuestPrefix}{Random.Range(1000, 10000)}");
            if (guest != null && !string.IsNullOrEmpty(guest.guid))
            {
                StairsSession.UsePlayer(guest.guid);
                return guest.guid;
            }

            return null;
        }

        public async Task<bool> SubmitResultAsync(
            bool won,
            int stepsReached,
            DateTime startedAt,
            DateTime endedAt)
        {
            if (_minigameId <= 0)
            {
                Debug.Log($"StairsApiReporter: minigameId is {_minigameId} (unassigned). Skipping API submit for won={won}, steps={stepsReached}.");
                return false;
            }

            string playerGuid = await EnsurePlayerGuidAsync();
            if (string.IsNullOrEmpty(playerGuid))
            {
                Debug.LogWarning("StairsApiReporter: Could not resolve player GUID; skipping score submission.");
                return false;
            }

            // Currently reporting win/fail (1/0)
            int apiScore = won ? 1 : 0;
            return await MinigameApiClient.SubmitScoreAsync(playerGuid, apiScore, _minigameId, startedAt, endedAt);
        }
    }
}
