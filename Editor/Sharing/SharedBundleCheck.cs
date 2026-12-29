using System;
using System.Collections.Generic;
using UnityEditor;

namespace RPGFramework.Field.Editor
{
    /// <summary>What stops the shared bundles being built, found before Unity refuses them.</summary>
    internal static class SharedBundleCheck
    {
        private const string SCENE = ".unity";

        /// <param name="bundles">The shared bundles.</param>
        /// <param name="fields">Every field's prefab, by GUID.</param>
        internal static string[] Problems(IReadOnlyList<SharedBundle> bundles, string[] fields)
        {
            List<string>               problems = new List<string>();
            HashSet<string>            names    = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, string> sharedBy = new Dictionary<string, string>(StringComparer.Ordinal);

            for (int i = 0; i < bundles.Count; i++)
            {
                SharedBundle bundle = bundles[i];

                if (string.IsNullOrEmpty(bundle.Name))
                {
                    problems.Add("A shared bundle has no name");
                }
                else if (!names.Add(bundle.Name))
                {
                    problems.Add($"Two shared bundles are named {bundle.Name}");
                }

                for (int j = 0; j < bundle.Assets.Count; j++)
                {
                    string problem = Problem(bundle, bundle.Assets[j], fields, sharedBy);

                    if (problem.Length > 0)
                    {
                        problems.Add(problem);
                    }
                }
            }

            return problems.ToArray();
        }

        /// <summary>Why the asset at the path cannot be shared, or empty where it can be.</summary>
        internal static string Unshareable(string path, string[] fields)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return "is a folder";
            }

            if (path.EndsWith(SCENE, StringComparison.OrdinalIgnoreCase))
            {
                return "is a scene";
            }

            if (AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(MonoScript))
            {
                return "is a script";
            }

            return Array.IndexOf(fields, AssetDatabase.AssetPathToGUID(path)) >= 0 ? "is a field" : string.Empty;
        }

        private static string Problem(SharedBundle bundle, string asset, string[] fields, Dictionary<string, string> sharedBy)
        {
            string path = AssetDatabase.GUIDToAssetPath(asset);

            if (path.Length == 0 || !AssetDatabase.AssetPathExists(path))
            {
                return $"The shared bundle {bundle.Name} holds an asset that has been deleted: remove it";
            }

            if (!sharedBy.TryAdd(asset, bundle.Name))
            {
                return $"{path} is in the shared bundles {sharedBy[asset]} and {bundle.Name}: it can be in one";
            }

            string unshareable = Unshareable(path, fields);

            return unshareable.Length == 0 ? string.Empty : $"The shared bundle {bundle.Name} holds {path}, which {unshareable}";
        }
    }
}
