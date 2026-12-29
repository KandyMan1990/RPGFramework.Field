using System;
using System.Collections.Generic;

namespace RPGFramework.Field.Editor
{
    /// <summary>What the fields' bundles hold copies of, and what the shared bundles there are already save.</summary>
    internal sealed class CopiedAssets
    {
        // Little enough of all there was to share that another bundle to load is not worth it.
        private const double LITTLE_LEFT = 0.05;

        /// <summary>What could be shared, the largest saving first.</summary>
        internal CopiedAssetsRow[] Rows { get; }

        /// <summary>The bytes that are copies, before compression.</summary>
        internal long Copied { get; }

        /// <summary>The bytes of copies the shared bundles there are save.</summary>
        internal long Saved { get; }

        /// <summary>Whether every asset copied has been measured, as a bundle holding it is built.</summary>
        internal bool IsMeasured { get; }

        /// <param name="fields">What each field's bundle holds.</param>
        /// <param name="shared">What each shared bundle holds.</param>
        /// <param name="sizes">Each asset's bytes in a bundle, by GUID; one never measured is left out.</param>
        internal CopiedAssets(BundledAssets[] fields, BundledAssets[] shared, IReadOnlyDictionary<string, long> sizes)
        {
            Dictionary<string, List<int>> holders = Holders(fields, shared);

            Rows       = RowsOf(holders, fields.Length, shared, sizes);
            Copied     = 0;
            Saved      = SavedBy(fields, holders, sizes);
            IsMeasured = true;

            for (int i = 0; i < Rows.Length; i++)
            {
                Copied += Rows[i].Saving;

                for (int j = 0; j < Rows[i].Assets.Length; j++)
                {
                    IsMeasured &= sizes.ContainsKey(Rows[i].Assets[j]);
                }
            }
        }

        /// <summary>Whether so little is copied, of all the fields could share, that sharing more is not worth it.</summary>
        internal bool IsLittle(long copied) => copied <= LITTLE_LEFT * (Copied + Saved);

        // By asset, the bundles holding it, in order: a field's by its index, then a shared one's after every field's.
        private static Dictionary<string, List<int>> Holders(BundledAssets[] fields, BundledAssets[] shared)
        {
            Dictionary<string, List<int>> holders = new Dictionary<string, List<int>>(StringComparer.Ordinal);

            for (int i = 0; i < fields.Length; i++)
            {
                AddHolder(holders, fields[i].Holds, i);
            }

            for (int i = 0; i < shared.Length; i++)
            {
                AddHolder(holders, shared[i].Holds, fields.Length + i);
            }

            return holders;
        }

        private static void AddHolder(Dictionary<string, List<int>> holders, string[] assets, int holder)
        {
            for (int i = 0; i < assets.Length; i++)
            {
                if (!holders.TryGetValue(assets[i], out List<int> bundles))
                {
                    bundles = new List<int>();
                    holders.Add(assets[i], bundles);
                }

                bundles.Add(holder);
            }
        }

        private static CopiedAssetsRow[] RowsOf(Dictionary<string, List<int>> holders, int fieldCount, BundledAssets[] shared, IReadOnlyDictionary<string, long> sizes)
        {
            Dictionary<string, List<string>> together = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, List<int>> asset in holders)
            {
                if (asset.Value.Count < 2)
                {
                    continue;
                }

                string same = SameBundlesKey(asset.Value);

                if (!together.TryGetValue(same, out List<string> assets))
                {
                    assets = new List<string>();
                    together.Add(same, assets);
                }

                assets.Add(asset.Key);
            }

            CopiedAssetsRow[] rows  = new CopiedAssetsRow[together.Count];
            int               count = 0;

            foreach (List<string> assets in together.Values)
            {
                rows[count++] = RowOf(assets.ToArray(), holders[assets[0]], fieldCount, shared, sizes);
            }

            Array.Sort(rows, LargestSavingFirst);

            return rows;
        }

        private static string SameBundlesKey(List<int> bundles) => string.Join(",", bundles);

        private static CopiedAssetsRow RowOf(string[] assets, List<int> bundles, int fieldCount, BundledAssets[] shared, IReadOnlyDictionary<string, long> sizes)
        {
            Array.Sort(assets, (a, b) => LargestFirst(a, b, sizes));

            int fields = 0;

            while (fields < bundles.Count && bundles[fields] < fieldCount)
            {
                fields++;
            }

            string[] sharedBundles = new string[bundles.Count - fields];

            for (int i = 0; i < sharedBundles.Length; i++)
            {
                sharedBundles[i] = shared[bundles[fields + i] - fieldCount].Name;
            }

            long size = 0;

            for (int i = 0; i < assets.Length; i++)
            {
                size += SizeOf(assets[i], sizes);
            }

            return new CopiedAssetsRow(assets, fields, sharedBundles, size * (bundles.Count - 1));
        }

        // Each field needing an asset would hold its own copy, but for the bundles that share it.
        private static long SavedBy(BundledAssets[] fields, Dictionary<string, List<int>> holders, IReadOnlyDictionary<string, long> sizes)
        {
            Dictionary<string, int> users = new Dictionary<string, int>(StringComparer.Ordinal);

            for (int i = 0; i < fields.Length; i++)
            {
                string[] uses = fields[i].Uses;

                for (int j = 0; j < uses.Length; j++)
                {
                    users.TryGetValue(uses[j], out int others);
                    users[uses[j]] = others + 1;
                }
            }

            long saved = 0;

            foreach (KeyValuePair<string, int> asset in users)
            {
                int copies = holders.TryGetValue(asset.Key, out List<int> bundles) ? bundles.Count : 0;

                if (copies > 0 && asset.Value > copies)
                {
                    saved += SizeOf(asset.Key, sizes) * (asset.Value - copies);
                }
            }

            return saved;
        }

        // By GUID where they are the same size, so the same project always gives the same order.
        private static int LargestFirst(string a, string b, IReadOnlyDictionary<string, long> sizes)
        {
            int bySize = SizeOf(b, sizes).CompareTo(SizeOf(a, sizes));

            return bySize != 0 ? bySize : string.CompareOrdinal(a, b);
        }

        private static int LargestSavingFirst(CopiedAssetsRow a, CopiedAssetsRow b)
        {
            int bySaving = b.Saving.CompareTo(a.Saving);

            return bySaving != 0 ? bySaving : string.CompareOrdinal(a.Assets[0], b.Assets[0]);
        }

        private static long SizeOf(string asset, IReadOnlyDictionary<string, long> sizes)
        {
            return sizes.TryGetValue(asset, out long size) ? size : 0;
        }
    }
}
