using System;
using System.IO;
using System.Text;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Each field's bundle as last built: the field's name and the hash of what its bundle was built from
    /// (<see cref="FieldBundleInputs" />), kept in the project's Library, so a build makes again only the bundles whose
    /// fields changed. Unity's own incremental build cannot tell, as a field's building copy is a new prefab every time.
    /// </summary>
    internal sealed class BuiltFieldBundles
    {
        internal const string PATH = "Library/RPGFramework/BuiltFieldBundles.txt";

        private readonly string[] m_Names;
        private readonly string[] m_Hashes;

        internal BuiltFieldBundles(string[] names, string[] hashes)
        {
            m_Names  = names;
            m_Hashes = hashes;
        }

        /// <summary>One line a field, its hash and then its name, as <see cref="Text" /> writes them.</summary>
        internal static BuiltFieldBundles Parse(string text)
        {
            string[] lines  = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            string[] names  = new string[lines.Length];
            string[] hashes = new string[lines.Length];

            for (int i = 0; i < lines.Length; i++)
            {
                string line  = lines[i];
                int    space = line.IndexOf(' ');

                // A line cut short, by a write that never finished, records nothing.
                hashes[i] = space > 0 ? line.Substring(0, space) : string.Empty;
                names[i]  = space > 0 ? line.Substring(space + 1) : string.Empty;
            }

            return new BuiltFieldBundles(names, hashes);
        }

        /// <summary>The record in the Library, or none when it holds none.</summary>
        internal static BuiltFieldBundles Read()
        {
            return File.Exists(PATH) ? Parse(File.ReadAllText(PATH)) : new BuiltFieldBundles(Array.Empty<string>(), Array.Empty<string>());
        }

        internal string Text
        {
            get
            {
                StringBuilder text = new StringBuilder();

                for (int i = 0; i < m_Names.Length; i++)
                {
                    text.Append(m_Hashes[i]).Append(' ').Append(m_Names[i]).Append('\n');
                }

                return text.ToString();
            }
        }

        /// <summary>Writes the record to the Library, leaving the file alone when it already holds the same.</summary>
        internal void Write()
        {
            string text = Text;

            if (File.Exists(PATH) && File.ReadAllText(PATH) == text)
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(PATH));
            File.WriteAllText(PATH, text);
        }

        /// <summary>
        /// Whether each field's bundle is to be built: its bundle missing from the folder, or built from something else
        /// than it would be now, or never recorded; every one when asked to rebuild them all.
        /// </summary>
        /// <param name="names">Each field's name.</param>
        /// <param name="hashes">Each field's <see cref="FieldBundleInputs.Of" /> now.</param>
        /// <param name="held">Whether the folder holds each field's bundle.</param>
        /// <param name="rebuild">Whether to build every one afresh, as Rebuild All and Unity's Clean Build ask.</param>
        internal bool[] ToBuild(string[] names, string[] hashes, bool[] held, bool rebuild)
        {
            bool[] toBuild = new bool[names.Length];

            for (int i = 0; i < names.Length; i++)
            {
                int built = Array.IndexOf(m_Names, names[i]);

                toBuild[i] = rebuild || !held[i] || built < 0 || m_Hashes[built] != hashes[i];
            }

            return toBuild;
        }
    }
}
