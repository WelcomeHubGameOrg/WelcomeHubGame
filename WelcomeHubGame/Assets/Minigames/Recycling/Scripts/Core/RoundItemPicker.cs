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
        /// 4. random fill with non-pantti items (repeats only if the pool runs out), so the pantti count equals the minimum.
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

            // Fill with non-pantti items so the pantti count stays exactly at the minimum (money balance, §4.3).
            TakeWhere(remaining, result, i => !i.HasDeposit, count - result.Count, count);
            RepeatWhere(all, result, i => !i.HasDeposit, count - result.Count, count, rng);
            // Only if the pool has no non-pantti items at all.
            TakeWhere(remaining, result, _ => true, count - result.Count, count);
            RepeatWhere(all, result, _ => true, count - result.Count, count, rng);

            Shuffle(result, rng);
            return result;
        }

        /// <summary>
        /// Reorders <paramref name="items"/> so two pantti items are never closer than <paramref name="minGap"/>
        /// non-pantti items. The leftover non-pantti items are spread randomly before, between and after the
        /// pantti items, so the rhythm stays unpredictable. The gap shrinks if there are too few non-pantti items.
        /// </summary>
        public static List<WasteItemData> SpreadPantti(List<WasteItemData> items, int minGap, Random rng)
        {
            var pantti = items.FindAll(i => i.HasDeposit);
            var others = items.FindAll(i => !i.HasDeposit);
            Shuffle(pantti, rng);
            Shuffle(others, rng);

            int p = pantti.Count;
            int n = others.Count;
            if (p <= 1)
            {
                var all = new List<WasteItemData>(items);
                Shuffle(all, rng);
                return all;
            }

            int gap = Math.Max(0, Math.Min(minGap, n / (p - 1)));
            var extra = new int[p + 1];
            for (int i = 0; i < n - gap * (p - 1); i++)
                extra[rng.Next(p + 1)]++;
            return Interleave(pantti, others, extra, gap);
        }

        private static List<WasteItemData> Interleave(List<WasteItemData> pantti, List<WasteItemData> others,
            int[] extra, int gap)
        {
            var result = new List<WasteItemData>(pantti.Count + others.Count);
            int o = 0;
            for (int k = 0; k < extra[0] && o < others.Count; k++) result.Add(others[o++]);
            for (int i = 0; i < pantti.Count; i++)
            {
                result.Add(pantti[i]);
                int fill = extra[i + 1] + (i < pantti.Count - 1 ? gap : 0);
                for (int k = 0; k < fill && o < others.Count; k++) result.Add(others[o++]);
            }
            while (o < others.Count) result.Add(others[o++]);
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
