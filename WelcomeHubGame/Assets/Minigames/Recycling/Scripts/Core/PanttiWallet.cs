using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Pantti deposit money collected in a round. Stored in cents to avoid float drift.</summary>
    public sealed class PanttiWallet
    {
        private int _cents;

        /// <summary>Total money in euros.</summary>
        public float Total => _cents / 100f;

        /// <summary>Empties the wallet.</summary>
        public void Reset() => _cents = 0;

        /// <summary>Adds a deposit given in euros.</summary>
        public void Add(float euros) => _cents += Mathf.RoundToInt(euros * 100f);

        /// <summary>Whole lunches the money buys: floor(total / price).</summary>
        public int LunchesFor(float lunchPriceEuros)
        {
            int price = Mathf.RoundToInt(lunchPriceEuros * 100f);
            return price <= 0 ? 0 : _cents / price;
        }
    }
}
