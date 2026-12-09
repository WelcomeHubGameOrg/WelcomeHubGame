namespace StairsOfMalminkartanonhuippu
{
    public static class StairsSession
    {
        public static string PlayerGuid { get; private set; }
        public static bool HasPlayer => !string.IsNullOrEmpty(PlayerGuid);
        public static bool HasWonAnyRun { get; private set; }

        public static void UsePlayer(string playerGuid) => PlayerGuid = playerGuid;

        public static void RecordWin() => HasWonAnyRun = true;

        public static void End()
        {
            PlayerGuid = null;
            HasWonAnyRun = false;
        }
    }
}
