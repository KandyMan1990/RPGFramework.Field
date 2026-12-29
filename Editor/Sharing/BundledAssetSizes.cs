using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor.Build.Reporting;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The bytes each asset takes in a bundle, before compression, as Unity reported them when a bundle holding it was last
    /// built. Kept in the project's Library, as a build reports only the bundles it made.
    /// </summary>
    internal sealed class BundledAssetSizes
    {
        private const string PATH = "Library/RPGFramework/BundledAssetSizes.txt";

        private readonly Dictionary<string, long> m_Sizes;

        private BundledAssetSizes(Dictionary<string, long> sizes)
        {
            m_Sizes = sizes;
        }

        internal IReadOnlyDictionary<string, long> ByAsset => m_Sizes;

        internal static BundledAssetSizes Read()
        {
            Dictionary<string, long> sizes = new Dictionary<string, long>(StringComparer.Ordinal);
            string[]                 lines = File.Exists(PATH) ? File.ReadAllLines(PATH) : Array.Empty<string>();

            for (int i = 0; i < lines.Length; i++)
            {
                int space = lines[i].IndexOf(' ');

                if (space > 0 && long.TryParse(lines[i].Substring(0, space), NumberStyles.None, CultureInfo.InvariantCulture, out long size))
                {
                    sizes[lines[i].Substring(space + 1)] = size;
                }
            }

            return new BundledAssetSizes(sizes);
        }

        /// <summary>Takes in what a build of bundles reported, and keeps it for the next.</summary>
        internal void Add(BuildReport report)
        {
            Dictionary<string, long> reported = Reported(report);

            foreach (KeyValuePair<string, long> asset in reported)
            {
                m_Sizes[asset.Key] = asset.Value;
            }

            Write();
        }

        // An asset is the size of its largest copy: a field takes only what it needs of a model, and another may need more.
        private static Dictionary<string, long> Reported(BuildReport report)
        {
            Dictionary<string, long> largest = new Dictionary<string, long>(StringComparer.Ordinal);
            Dictionary<string, long> inFile  = new Dictionary<string, long>(StringComparer.Ordinal);
            PackedAssets[]           files   = report.packedAssets;

            // A bundle's file and the one beside it holding its textures and meshes are named alike but for the extension.
            Array.Sort(files, (a, b) => string.CompareOrdinal(a.shortPath, b.shortPath));

            for (int i = 0; i < files.Length; i++)
            {
                if (i > 0 && !IsSameBundle(files[i - 1], files[i]))
                {
                    KeepLargest(inFile, largest);
                }

                PackedAssetInfo[] contents = files[i].contents;

                for (int j = 0; j < contents.Length; j++)
                {
                    string asset = contents[j].sourceAssetGUID.ToString();

                    inFile.TryGetValue(asset, out long size);
                    inFile[asset] = size + (long)contents[j].packedSize;
                }
            }

            KeepLargest(inFile, largest);

            return largest;
        }

        private static bool IsSameBundle(PackedAssets a, PackedAssets b)
        {
            return Path.GetFileNameWithoutExtension(a.shortPath) == Path.GetFileNameWithoutExtension(b.shortPath);
        }

        private static void KeepLargest(Dictionary<string, long> inFile, Dictionary<string, long> largest)
        {
            foreach (KeyValuePair<string, long> asset in inFile)
            {
                if (!largest.TryGetValue(asset.Key, out long size) || asset.Value > size)
                {
                    largest[asset.Key] = asset.Value;
                }
            }

            inFile.Clear();
        }

        private void Write()
        {
            string[] assets = new string[m_Sizes.Count];

            m_Sizes.Keys.CopyTo(assets, 0);
            Array.Sort(assets, StringComparer.Ordinal);

            StringBuilder text = new StringBuilder();

            for (int i = 0; i < assets.Length; i++)
            {
                text.Append(m_Sizes[assets[i]].ToString(CultureInfo.InvariantCulture)).Append(' ').Append(assets[i]).Append('\n');
            }

            Directory.CreateDirectory(Path.GetDirectoryName(PATH));
            File.WriteAllText(PATH, text.ToString());
        }
    }
}
