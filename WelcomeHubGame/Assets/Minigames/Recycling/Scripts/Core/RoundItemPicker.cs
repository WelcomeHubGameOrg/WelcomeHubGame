using System;
using System.Collections.Generic;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Builds the random item list for one round, respecting the minimum pantti and trap counts (§4.1).</summary>
    public static class RoundItemPicker
    {
        /// <summary>
        /// Picks <paramref name="count"/> items: first <paramref name="minPantti"/> deposit items, then enough
        /// trap items to reach <paramref name="minTrap"/>, then random fill. Items repeat only if the pool is too small.
        /// </summary>
        public static List<WasteItemData> Pick(IReadOnlyList<WasteItemData> pool, int count, int minPantti,
            int minTrap, Random rng)
        {
            var result = new List<WasteItemData>(count);
            var remaining = new List<WasteItemData>();
            if (pool != null)
                foreach (var item in pool)
                    if (item != null) remaining.Add(item);

            if (remaining.Count == 0 || count <= 0) return result;

            var all = new List<WasteItemData>(remaining);
            Shuffle(remaining, rng);

            TakeWhere(remaining, result, i => i.HasDeposit, minPantti, count);

            int traps = 0;
            foreach (var item in result)
                if (item.IsTrap) traps++;
            TakeWhere(remaining, result, i => i.IsTrap, minTrap - traps, count);

            TakeWhere(remaining, result, _ => true, count - result.Count, count);

            while (result.Count < count)
                result.Add(all[rng.Next(all.Count)]);

            Shuffle(result, rng);
            return result;
        }

        private static void TakeWhere(List<WasteItemData> from, List<WasteItemData> to,
            Predicate<WasteItemData> match, int amount, int limit)
        {
            for (int i = from.Count - 1; i >= 0 && amount > 0 && to.Count < limit; i--)
            {
                if (!match(from[i])) continue;
                to.Add(from[i]);
                from.RemoveAt(i);
                amount--;
            }
        }

        private static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
