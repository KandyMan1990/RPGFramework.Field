using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Content;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Works out what goes into a field's bundle or a shared one, as Unity's bundle build does: an asset no bundle is given
    /// is copied into each that needs it, and one a bundle is given is only referred to by the others.
    /// </summary>
    internal sealed class BundledAssetReader
    {
        private const string SCRIPT   = ".cs";
        private const string ASSEMBLY = ".dll";
        private const string PROJECT  = "Assets/";
        private const string PACKAGES = "Packages/";

        private readonly BuildTarget              m_Platform;
        private readonly HashSet<string>          m_Shared;
        private readonly Dictionary<string, bool> m_IsShareable;

        internal BundledAssetReader(BuildTarget platform, IReadOnlyList<SharedBundle> shared)
        {
            m_Platform    = platform;
            m_Shared      = new HashSet<string>(StringComparer.Ordinal);
            m_IsShareable = new Dictionary<string, bool>(StringComparer.Ordinal);

            for (int i = 0; i < shared.Count; i++)
            {
                m_Shared.UnionWith(shared[i].Assets);
            }
        }

        internal BundledAssets Field(GameObject prefab)
        {
            string field = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab));

            return Read(prefab.name, new[] { field }, field);
        }

        internal BundledAssets Shared(SharedBundle bundle)
        {
            return Read(bundle.Name, bundle.Assets.ToArray(), string.Empty);
        }

        /// <summary>Every material the fields draw with, those inside a prefab or a model among them.</summary>
        internal Material[] Materials(IReadOnlyList<GameObject> fields)
        {
            HashSet<ObjectIdentifier> found = new HashSet<ObjectIdentifier>();

            for (int i = 0; i < fields.Count; i++)
            {
                string             field   = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(fields[i]));
                ObjectIdentifier[] objects = ObjectsIn(field);

                found.UnionWith(objects);
                found.UnionWith(ContentBuildInterface.GetPlayerDependenciesForObjects(objects, m_Platform, null));
            }

            List<Material> materials = new List<Material>();

            foreach (ObjectIdentifier candidate in found)
            {
                if (ContentBuildInterface.GetTypeForObject(candidate) == typeof(Material))
                {
                    materials.Add((Material)ObjectIdentifier.ToObject(candidate));
                }
            }

            return materials.ToArray();
        }

        // The field itself is left out of its own list, as its bundle holds a copy of it made to be built.
        private BundledAssets Read(string name, string[] given, string leftOut)
        {
            List<ObjectIdentifier> roots = new List<ObjectIdentifier>();

            for (int i = 0; i < given.Length; i++)
            {
                roots.AddRange(ObjectsIn(given[i]));
            }

            ObjectIdentifier[] objects = roots.ToArray();
            HashSet<string>    uses    = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string>    holds   = new HashSet<string>(StringComparer.Ordinal);

            AddAssets(objects, uses);
            AddAssets(ContentBuildInterface.GetPlayerDependenciesForObjects(objects, m_Platform, null), uses);
            AddAssets(Held(objects), holds);

            uses.Remove(leftOut);
            holds.Remove(leftOut);

            return new BundledAssets(name, Sorted(uses), Sorted(holds));
        }

        // Followed a step at a time, going no further at an asset another bundle is given: what only that asset needs is in
        // the bundle it is in.
        private HashSet<ObjectIdentifier> Held(ObjectIdentifier[] given)
        {
            HashSet<ObjectIdentifier> held = new HashSet<ObjectIdentifier>(given);
            ObjectIdentifier[]        next = given;

            while (next.Length > 0)
            {
                ObjectIdentifier[]     found     = ContentBuildInterface.GetPlayerDependenciesForObjects(next, m_Platform, null, DependencyType.ValidReferences);
                List<ObjectIdentifier> following = new List<ObjectIdentifier>();

                for (int i = 0; i < found.Length; i++)
                {
                    if (!m_Shared.Contains(found[i].guid.ToString()) && held.Add(found[i]))
                    {
                        following.Add(found[i]);
                    }
                }

                next = following.ToArray();
            }

            return held;
        }

        private ObjectIdentifier[] ObjectsIn(string asset)
        {
            return ContentBuildInterface.GetPlayerObjectIdentifiersInAsset(new GUID(asset), m_Platform);
        }

        private void AddAssets(IEnumerable<ObjectIdentifier> objects, HashSet<string> assets)
        {
            foreach (ObjectIdentifier candidate in objects)
            {
                string asset = candidate.guid.ToString();

                if (IsShareable(asset))
                {
                    assets.Add(asset);
                }
            }
        }

        // Unity's own built-in assets cannot be given to a bundle, and a script is in no bundle.
        private bool IsShareable(string asset)
        {
            if (m_IsShareable.TryGetValue(asset, out bool shareable))
            {
                return shareable;
            }

            string path = AssetDatabase.GUIDToAssetPath(asset);

            shareable = (path.StartsWith(PROJECT, StringComparison.Ordinal) || path.StartsWith(PACKAGES, StringComparison.Ordinal))
                     && !path.EndsWith(SCRIPT, StringComparison.OrdinalIgnoreCase)
                     && !path.EndsWith(ASSEMBLY, StringComparison.OrdinalIgnoreCase);

            m_IsShareable.Add(asset, shareable);

            return shareable;
        }

        private static string[] Sorted(HashSet<string> assets)
        {
            string[] sorted = new string[assets.Count];

            assets.CopyTo(sorted);
            Array.Sort(sorted, StringComparer.Ordinal);

            return sorted;
        }
    }
}
