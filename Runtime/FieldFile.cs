using System.IO;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// How export writes the list of every field to StreamingAssets, and how a player reads it back. Little endian
    /// throughout: a version, how many fields, then for each the hashes of its name, of the shared bundles it uses, of
    /// its sheets' names, and of its location's name and its two transitions, 0 for none.
    /// </summary>
    internal static class FieldFile
    {
#if UNITY_EDITOR
        internal const ushort VERSION = 1;
#endif

        internal const string FILE_NAME = "Fields.bin";

        private const string BUNDLES_FOLDER = "Field";
        private const string BUNDLE_PREFIX  = "field-";
        private const string SHARED_PREFIX  = "shared-";

        /// <summary>Where a player reads the file: a path, or on Android and WebGL a URL.</summary>
        internal static string Location => Path.Combine(Application.streamingAssetsPath, FILE_NAME);

        /// <summary>The folder every field's bundle is in.</summary>
        internal static string BundlesPath => Path.Combine(Application.streamingAssetsPath, BUNDLES_FOLDER);

        // Unity opens no two bundles of one name at once, whatever their folders, and a song may share a field's name.
        internal static string BundleName(ulong field)
        {
            return $"{BUNDLE_PREFIX}{field}";
        }

        /// <summary>The file name of a bundle fields share, by the hash of the name its author gave it.</summary>
        internal static string SharedBundleName(ulong bundle)
        {
            return $"{SHARED_PREFIX}{bundle}";
        }

        internal static string SharedBundlePath(ulong bundle)
        {
            return Path.Combine(BundlesPath, SharedBundleName(bundle));
        }

        internal static IFieldDatabase Read(byte[] file)
        {
            using MemoryStream stream = new MemoryStream(file, false);
            using BinaryReader reader = new BinaryReader(stream);

            // The format's version, which only the editor checks: a player build writes the file afresh.
            ushort version = reader.ReadUInt16();

#if UNITY_EDITOR
            if (version != VERSION)
            {
                throw new InvalidDataException($"The field file was written in format {version}, where this framework reads {VERSION}. Export the fields again from the Game Data window's Fields tab");
            }
#endif

            string            bundlesPath = BundlesPath;
            FieldDefinition[] fields      = new FieldDefinition[reader.ReadUInt16()];

            for (int i = 0; i < fields.Length; i++)
            {
                fields[i] = ReadField(reader, bundlesPath);
            }

            return new ExportedFieldDatabase(fields);
        }

        private static FieldDefinition ReadField(BinaryReader reader, string bundlesPath)
        {
            ulong   field           = reader.ReadUInt64();
            string  bundlePath      = Path.Combine(bundlesPath, BundleName(field));
            ulong[] sharedBundles   = ReadHashes(reader);
            ulong[] sheets          = ReadHashes(reader);
            ulong   locationName    = reader.ReadUInt64();
            ulong   exitTransition  = reader.ReadUInt64();
            ulong   entryTransition = reader.ReadUInt64();

            return new FieldDefinition(field, bundlePath, sharedBundles, sheets, locationName, exitTransition, entryTransition);
        }

        private static ulong[] ReadHashes(BinaryReader reader)
        {
            ulong[] hashes = new ulong[reader.ReadUInt16()];

            for (int i = 0; i < hashes.Length; i++)
            {
                hashes[i] = reader.ReadUInt64();
            }

            return hashes;
        }
    }
}
