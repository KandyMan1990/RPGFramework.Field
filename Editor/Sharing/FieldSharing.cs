using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>What each field's bundle and each shared one holds, worked out from the prefabs as they are now.</summary>
    internal sealed class FieldSharing
    {
        private readonly BundledAssets[]             m_Fields;
        private readonly BundledAssets[]             m_Shared;
        private readonly IReadOnlyList<SharedBundle> m_SharedBundles;
        private readonly BundledAssetReader          m_Reader;
        private readonly GameObject[]                m_Prefabs;

        /// <param name="prefabs">The fields' prefabs, none missing.</param>
        /// <param name="sharedBundles">The bundles the author has them share.</param>
        /// <param name="platform">The platform they are built for, as a prefab may hold what only one platform has.</param>
        internal FieldSharing(GameObject[] prefabs, IReadOnlyList<SharedBundle> sharedBundles, BuildTarget platform)
        {
            m_Prefabs       = prefabs;
            m_SharedBundles = sharedBundles;
            m_Reader        = new BundledAssetReader(platform, sharedBundles);
            m_Fields        = new BundledAssets[prefabs.Length];
            m_Shared        = new BundledAssets[sharedBundles.Count];

            for (int i = 0; i < m_Fields.Length; i++)
            {
                m_Fields[i] = m_Reader.Field(prefabs[i]);
            }

            for (int i = 0; i < m_Shared.Length; i++)
            {
                m_Shared[i] = m_Reader.Shared(sharedBundles[i]);
            }
        }

        internal CopiedAssets Copied(BundledAssetSizes sizes) => new CopiedAssets(m_Fields, UsedBundles(), sizes.ByAsset);

        internal ShaderKeepers Keepers(string folder) => new ShaderKeepers(folder, m_Reader.Materials(m_Prefabs));

        /// <summary>The shared bundles the field uses, by their names' hashes, in the author's order.</summary>
        internal ulong[] BundlesOf(int field)
        {
            List<ulong> bundles = new List<ulong>();

            for (int i = 0; i < m_SharedBundles.Count; i++)
            {
                if (Uses(field, m_SharedBundles[i]))
                {
                    bundles.Add(m_SharedBundles[i].Hash);
                }
            }

            return bundles.ToArray();
        }

        /// <summary>How many fields use anything in the shared bundle.</summary>
        internal int FieldsUsing(SharedBundle bundle)
        {
            int count = 0;

            for (int i = 0; i < m_Fields.Length; i++)
            {
                if (Uses(i, bundle))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Each asset the field takes from a shared bundle, and which bundle, a line each: a field's bundle names the bundle
        /// each is in, so it is built again when one moves.
        /// </summary>
        internal string TakenFrom(int field)
        {
            List<string> lines = new List<string>();

            for (int i = 0; i < m_SharedBundles.Count; i++)
            {
                SharedBundle bundle = m_SharedBundles[i];

                for (int j = 0; j < bundle.Assets.Count; j++)
                {
                    if (Contains(m_Fields[field].Uses, bundle.Assets[j]))
                    {
                        lines.Add($"{bundle.Assets[j]} {bundle.FileName}");
                    }
                }
            }

            lines.Sort(StringComparer.Ordinal);

            return string.Join("\n", lines);
        }

        private bool Uses(int field, SharedBundle bundle)
        {
            for (int i = 0; i < bundle.Assets.Count; i++)
            {
                if (Contains(m_Fields[field].Uses, bundle.Assets[i]))
                {
                    return true;
                }
            }

            return false;
        }

        // One no field uses is not built, so it holds no copies.
        private BundledAssets[] UsedBundles()
        {
            List<BundledAssets> used = new List<BundledAssets>();

            for (int i = 0; i < m_Shared.Length; i++)
            {
                if (FieldsUsing(m_SharedBundles[i]) > 0)
                {
                    used.Add(m_Shared[i]);
                }
            }

            return used.ToArray();
        }

        private static bool Contains(string[] sorted, string asset) => Array.BinarySearch(sorted, asset, StringComparer.Ordinal) >= 0;
    }
}
