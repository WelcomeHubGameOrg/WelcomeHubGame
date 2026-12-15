using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // Deposit money of one round. Counted in cents, because adding floats like 0.15 gives rounding errors.
    public sealed class PanttiWallet
    {
        private int _cents;

        public float Total => _cents / 100f;

        public void Reset() => _cents = 0;

        public void Add(float euros) => _cents += Mathf.RoundToInt(euros * 100f);

        public int LunchesFor(float lunchPriceEuros)
        {
            int price = Mathf.RoundToInt(lunchPriceEuros * 100f);
            return price <= 0 ? 0 : _cents / price;
        }
    }
}
