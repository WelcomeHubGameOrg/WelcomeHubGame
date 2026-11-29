using System;
using System.Collections.Generic;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Builds the random item list for one round, respecting guaranteed items and the minimum pantti and trap counts (§4.1).</summary>
    public static class RoundItemPicker
    {
        /// <summary>
        /// Picks <paramref name="count"/> items in this order:
        /// 1. every item in <paramref name="guaranteed"/>, once each;
        /// 2. deposit items until <paramref name="minPantti"/> is reached (unique first, then repeats);
        /// 3. trap items until <paramref name="minTrap"/> is reached;
        /// 4. random fill (repeats only if the pool runs out).
        /// The result is shuffled.
        /// </summary>
        public static List<WasteItemData> Pick(IReadOnlyList<WasteItemData> pool,
            IReadOnlyList<WasteItemData> guaranteed, int count, int minPantti, int minTrap, Random rng)
        {
            var result = new List<WasteItemData>(Math.Max(0, count));
            if (count <= 0) return result;

            if (guaranteed != null)
                foreach (var item in guaranteed)
                    if (item != null && result.Count < count)
                        result.Add(item);

            var all = new List<WasteItemData>();
            if (pool != null)
                foreach (var item in pool)
                    if (item != null && !result.Contains(item))
                        all.Add(item);

            var remaining = new List<WasteItemData>(all);
            Shuffle(remaining, rng);

            int missingPantti = minPantti - CountWhere(result, i => i.HasDeposit);
            missingPantti -= TakeWhere(remaining, result, i => i.HasDeposit, missingPantti, count);
            RepeatWhere(all, result, i => i.HasDeposit, missingPantti, count, rng);

            int missingTraps = minTrap - CountWhere(result, i => i.IsTrap);
            TakeWhere(remaining, result, i => i.IsTrap, missingTraps, count);

            TakeWhere(remaining, result, _ => true, count - result.Count, count);
            RepeatWhere(all, result, _ => true, count - result.Count, count, rng);

            Shuffle(result, rng);
            return result;
        }

        private static int CountWhere(List<WasteItemData> list, Predicate<WasteItemData> match)
        {
            int n = 0;
            foreach (var item in list)
                if (match(item)) n++;
            return n;
        }

        /// <summary>Moves up to <paramref name="amount"/> matching items from <paramref name="from"/>; returns how many.</summary>
        private static int TakeWhere(List<WasteItemData> from, List<WasteItemData> to,
            Predicate<WasteItemData> match, int amount, int limit)
        {
            int taken = 0;
            for (int i = from.Count - 1; i >= 0 && taken < amount && to.Count < limit; i--)
            {
                if (!match(from[i])) continue;
                to.Add(from[i]);
                from.RemoveAt(i);
                taken++;
            }
            return taken;
        }

        /// <summary>Adds up to <paramref name="amount"/> random matching items from <paramref name="source"/> (repeats allowed).</summary>
        private static void RepeatWhere(List<WasteItemData> source, List<WasteItemData> to,
            Predicate<WasteItemData> match, int amount, int limit, Random rng)
        {
            var candidates = source.FindAll(match);
            if (candidates.Count == 0) return;
            for (int i = 0; i < amount && to.Count < limit; i++)
                to.Add(candidates[rng.Next(candidates.Count)]);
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
