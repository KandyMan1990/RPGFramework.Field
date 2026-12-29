using System.Collections.Generic;
using System.IO;
using RPGFramework.Hashing;
using RPGFramework.Localisation.Editor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>Writes the Field Designer's list of fields as the file a player reads (<see cref="FieldFile" />).</summary>
    internal static class FieldFileWriter
    {
        /// <summary>
        /// The file, the same bytes each time while nothing in the list changes. The window asks for it of a list still being
        /// written, to tell whether what was exported is current, so an entry with no prefab yet is written as 0.
        /// </summary>
        internal static byte[] Write(IReadOnlyList<FieldDefinitionAuthoring> fields)
        {
            using MemoryStream stream = new MemoryStream();
            using BinaryWriter writer = new BinaryWriter(stream);

            writer.Write(FieldFile.VERSION);
            writer.Write((ushort)fields.Count);

            for (int i = 0; i < fields.Count; i++)
            {
                WriteField(writer, fields[i]);
            }

            writer.Flush();

            return stream.ToArray();
        }

        private static void WriteField(BinaryWriter writer, FieldDefinitionAuthoring field)
        {
            GameObject prefab = field.Prefab;

            writer.Write(prefab == null ? 0UL : Fnv1a64.Hash(prefab.name));
            WriteSharedBundles(writer, field.SharedBundles);
            WriteSheets(writer, field.LocalisationSheets);
            writer.Write(HashOrZero(field.LocationName));
            writer.Write(HashOrZero(field.ExitTransition));
            writer.Write(HashOrZero(field.EntryTransition));
        }

        private static void WriteSharedBundles(BinaryWriter writer, ulong[] bundles)
        {
            writer.Write((ushort)bundles.Length);

            for (int i = 0; i < bundles.Length; i++)
            {
                writer.Write(bundles[i]);
            }
        }

        // A row of the list with no sheet picked is left out.
        private static void WriteSheets(BinaryWriter writer, LocalisationSheetAsset[] sheets)
        {
            int count = 0;

            for (int i = 0; i < sheets.Length; i++)
            {
                if (sheets[i] != null)
                {
                    count++;
                }
            }

            writer.Write((ushort)count);

            for (int i = 0; i < sheets.Length; i++)
            {
                if (sheets[i] != null)
                {
                    writer.Write(Fnv1a64.Hash(sheets[i].SheetName));
                }
            }
        }

        private static ulong HashOrZero(string name) => string.IsNullOrEmpty(name) ? 0UL : Fnv1a64.Hash(name);
    }
}
