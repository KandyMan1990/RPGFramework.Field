using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Unity leaves out of a bundle's shader every version no material in that bundle uses, and does not look at the
    /// materials of others, so a shader shared by itself would draw the fields wrongly. A keeper is a bare material put
    /// beside the shader for each version a field's materials use, holding its keywords and none of its textures.
    /// </summary>
    internal sealed class ShaderKeepers
    {
        private readonly string                       m_Folder;
        private readonly Dictionary<string, Material> m_ByVersion;

        /// <param name="folder">Where the keepers are written, the fields' building copies' folder, deleted after the build.</param>
        /// <param name="materials">Every material of every field, not only of those being built, as each uses the one bundle.</param>
        internal ShaderKeepers(string folder, Material[] materials)
        {
            m_Folder    = folder;
            m_ByVersion = new Dictionary<string, Material>(StringComparer.Ordinal);

            for (int i = 0; i < materials.Length; i++)
            {
                m_ByVersion[VersionOf(materials[i])] = materials[i];
            }
        }

        /// <summary>Writes the keepers the shared bundle's shaders need, returning their paths.</summary>
        internal string[] Write(SharedBundle bundle)
        {
            List<string> versions = new List<string>();

            foreach (KeyValuePair<string, Material> version in m_ByVersion)
            {
                if (bundle.Assets.Contains(ShaderOf(version.Value)))
                {
                    versions.Add(version.Key);
                }
            }

            // In the same order each time, so the bundle is the same while nothing in it changes.
            versions.Sort(StringComparer.Ordinal);

            string[] paths = new string[versions.Count];

            for (int i = 0; i < paths.Length; i++)
            {
                paths[i] = $"{m_Folder}/{bundle.FileName} {i}.mat";

                WriteKeeper(m_ByVersion[versions[i]], paths[i]);
            }

            return paths;
        }

        private static void WriteKeeper(Material material, string path)
        {
            Material keeper = new Material(material.shader);

            AssetDatabase.CreateAsset(keeper, path);

            // Once it is an asset, as the render pipeline clears the keywords of a material without textures as it is created.
            keeper.shaderKeywords   = material.shaderKeywords;
            keeper.enableInstancing = material.enableInstancing;

            EditorUtility.SetDirty(keeper);
            AssetDatabase.SaveAssetIfDirty(keeper);
        }

        private static string VersionOf(Material material)
        {
            string[] keywords = material.shaderKeywords;

            Array.Sort(keywords, StringComparer.Ordinal);

            return $"{ShaderOf(material)} {material.enableInstancing} {string.Join(" ", keywords)}";
        }

        private static string ShaderOf(Material material)
        {
            return AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(material.shader));
        }
    }
}
