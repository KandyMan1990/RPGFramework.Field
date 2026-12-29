using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace RPGFramework.Field.Editor
{
    /// <summary>How what is copied reads, in export's message and on the Fields tab.</summary>
    internal static class CopiedAssetsText
    {
        private const int ROWS_SAID = 3;

        /// <summary>What export says of the copies it built, empty where there is too little to share.</summary>
        /// <param name="copied">What was copied.</param>
        /// <param name="nameOf">An asset's name, from its GUID.</param>
        internal static string Message(CopiedAssets copied, Func<string, string> nameOf)
        {
            if (copied.IsLittle(copied.Copied))
            {
                return string.Empty;
            }

            CopiedAssetsRow[] rows = copied.Rows;
            List<string>      said = new List<string>();

            for (int i = 0; i < rows.Length && i < ROWS_SAID; i++)
            {
                said.Add($"{Assets(rows[i], nameOf)}, in {Bundles(rows[i])}: {Size(rows[i].Saving)}");
            }

            if (rows.Length > ROWS_SAID)
            {
                said.Add($"and {rows.Length - ROWS_SAID} smaller");
            }

            return $"{Size(copied.Copied)} of the fields' bundles is copies of assets several of them use, before compression. " +
                   $"{string.Join("; ", said)}. To share them, press {SharedBundlesTab.TITLE} on the Game Data window's Fields tab.";
        }

        /// <summary>The largest asset's name, and how many more there are.</summary>
        internal static string Assets(CopiedAssetsRow row, Func<string, string> nameOf)
        {
            string largest = nameOf(row.Assets[0]);

            return row.Assets.Length == 1 ? largest : $"{largest} and {row.Assets.Length - 1} more";
        }

        /// <summary>The bundles a row's assets are copied into: how many fields, and each shared bundle by name.</summary>
        internal static string Bundles(CopiedAssetsRow row)
        {
            string fields = Fields(row.Fields);

            return row.SharedBundles.Length == 0 ? fields : $"{fields} and {string.Join(", ", row.SharedBundles)}";
        }

        internal static string Fields(int count) => count == 1 ? "1 field" : $"{count} fields";

        internal static string Size(long bytes) => EditorUtility.FormatBytes(bytes);

        /// <summary>The asset's file name, from its GUID, or that there is none.</summary>
        internal static string NameOf(string asset)
        {
            string path = AssetDatabase.GUIDToAssetPath(asset);

            return path.Length == 0 ? "(deleted)" : Path.GetFileName(path);
        }
    }
}
