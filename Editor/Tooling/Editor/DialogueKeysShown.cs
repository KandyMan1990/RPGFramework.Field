using System;
using System.Collections.Generic;
using RPGFramework.Core.Editor.Dialogue;
using RPGFramework.Localisation.Editor;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The keys whose text a line shows through its own commands, <c>{Text Items/Potion}</c> or a character's name, in any
    /// language, read from the text last generated: a field showing the line needs their sheets too.
    /// </summary>
    internal sealed class DialogueKeysShown
    {
        private const char KEY_SEPARATOR = '/';

        private readonly ILocalisationFiles           m_Files;
        private readonly IDialogueMarkupValidator     m_Markup;
        private readonly Dictionary<string, string[]> m_ByLine;

        internal DialogueKeysShown(ILocalisationFiles files, IDialogueMarkupValidator markup)
        {
            m_Files  = files;
            m_Markup = markup;
            m_ByLine = new Dictionary<string, string[]>(StringComparer.Ordinal);
        }

        /// <summary>
        /// Adds a problem for each key <paramref name="line" /> shows through its commands that the field does not load.
        /// </summary>
        /// <param name="line">The key of a line the field shows.</param>
        /// <param name="script">The script showing it, as a problem names it.</param>
        /// <param name="fieldKeys">The keys of the sheets the field lists.</param>
        /// <param name="projectKeys">The keys of every sheet of the project.</param>
        internal void Check(string line, string script, ICollection<string> fieldKeys, ICollection<string> projectKeys, List<string> problems)
        {
            string[] shown = ShownBy(line);

            for (int i = 0; i < shown.Length; i++)
            {
                string key = shown[i];

                if (!projectKeys.Contains(key))
                {
                    problems.Add($"{script} shows [{line}], whose text names [{key}], which no sheet has");
                }
                else if (!fieldKeys.Contains(key))
                {
                    problems.Add($"{script} shows [{line}], whose text names [{key}]: add sheet {key.Substring(0, key.IndexOf(KEY_SEPARATOR))} to the field's sheets, so it is loaded");
                }
            }
        }

        private string[] ShownBy(string line)
        {
            if (!m_ByLine.TryGetValue(line, out string[] shown))
            {
                shown = Read(line);
                m_ByLine.Add(line, shown);
            }

            return shown;
        }

        private string[] Read(string line)
        {
            HashSet<string> shown = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < m_Files.Languages.Length; i++)
            {
                if (m_Files.TryGetText(line, m_Files.Languages[i], out string text))
                {
                    shown.UnionWith(m_Markup.KeysShown(text));
                }
            }

            string[] keys = new string[shown.Count];
            shown.CopyTo(keys);

            return keys;
        }
    }
}
