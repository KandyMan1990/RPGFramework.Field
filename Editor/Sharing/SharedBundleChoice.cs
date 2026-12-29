using System;
using System.Collections.Generic;
using System.IO;

namespace RPGFramework.Field.Editor
{
    /// <summary>What Choose For Me shares: a bundle for each row, the largest saving first, until little is copied.</summary>
    internal static class SharedBundleChoice
    {
        /// <summary>The new bundles, each named for its largest asset; none where little is copied already.</summary>
        /// <param name="copied">What is copied, with the bundles there are.</param>
        /// <param name="existing">The bundles there are, which stay as they are.</param>
        /// <param name="nameOf">An asset's name, from its GUID.</param>
        internal static SharedBundle[] Choose(CopiedAssets copied, IReadOnlyList<SharedBundle> existing, Func<string, string> nameOf)
        {
            List<SharedBundle> chosen = new List<SharedBundle>();
            long               left   = copied.Copied;

            for (int i = 0; i < copied.Rows.Length && !copied.IsLittle(left); i++)
            {
                CopiedAssetsRow row = copied.Rows[i];

                chosen.Add(new SharedBundle(NewName(row, existing, chosen, nameOf), row.Assets));

                left -= row.Saving;
            }

            return chosen.ToArray();
        }

        /// <summary>A name for a bundle of the row's assets that no other bundle has.</summary>
        internal static string NewName(CopiedAssetsRow row, IReadOnlyList<SharedBundle> existing, IReadOnlyList<SharedBundle> chosen, Func<string, string> nameOf)
        {
            string largest = Path.GetFileNameWithoutExtension(nameOf(row.Assets[0]));
            string name    = largest;

            for (int i = 2; IsTaken(name, existing) || IsTaken(name, chosen); i++)
            {
                name = $"{largest} {i}";
            }

            return name;
        }

        private static bool IsTaken(string name, IReadOnlyList<SharedBundle> bundles)
        {
            for (int i = 0; i < bundles.Count; i++)
            {
                if (bundles[i].Name == name)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
