namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>The seven HOAS recycling bins plus the pantti (deposit) return machine.</summary>
    public enum WasteCategory
    {
        /// <summary>Biojäte — Biowaste.</summary>
        Bio = 0,
        /// <summary>Kartonki — Cardboard.</summary>
        Kartonki = 1,
        /// <summary>Paperi — Paper.</summary>
        Paperi = 2,
        /// <summary>Lasi — Glass packaging.</summary>
        Lasi = 3,
        /// <summary>Metalli — Metal.</summary>
        Metalli = 4,
        /// <summary>Muovipakkaukset — Plastic packaging.</summary>
        Muovi = 5,
        /// <summary>Sekajäte — Mixed waste.</summary>
        Seka = 6,
        /// <summary>Pantti machine — Deposit return.</summary>
        Pantti = 7
    }
}
