using System;
using System.Collections.Generic;
using RPGFramework.Core.Editor.Dialogue;
using RPGFramework.Localisation.Editor;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The lines the project's fields show, in every language, read from the text last generated: what only a message finds
    /// wrong with one, and the keys whose text it shows through its own commands, <c>{Text Items/Potion}</c> or a character's
    /// name, as a field showing it needs their sheets too.
    /// </summary>
    internal sealed class DialogueKeysShown
    {
        private const char KEY_SEPARATOR = '/';

        private readonly ILocalisationFiles               m_Files;
        private readonly IDialogueMarkupValidator         m_Markup;
        private readonly Dictionary<string, LineContents> m_ByLine;

        internal DialogueKeysShown(ILocalisationFiles files, IDialogueMarkupValidator markup)
        {
            m_Files  = files;
            m_Markup = markup;
            m_ByLine = new Dictionary<string, LineContents>(StringComparer.Ordinal);
        }

        /// <summary>
        /// Adds a problem for each thing wrong with <paramref name="line" />, and for each key it shows through its commands that
        /// the field does not load.
        /// </summary>
        /// <param name="line">The key of a line the field shows.</param>
        /// <param name="script">The script showing it, as a problem names it.</param>
        /// <param name="fieldKeys">The keys of the sheets the field lists.</param>
        /// <param name="projectKeys">The keys of every sheet of the project.</param>
        internal void Check(string line, string script, ICollection<string> fieldKeys, ICollection<string> projectKeys, List<string> problems)
        {
            LineContents contents = ContentsOf(line);

            for (int i = 0; i < contents.Problems.Length; i++)
            {
                problems.Add($"{script} shows [{line}], whose text in {contents.Problems[i]}");
            }

            for (int i = 0; i < contents.KeysShown.Length; i++)
            {
                string key = contents.KeysShown[i];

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

        private LineContents ContentsOf(string line)
        {
            if (!m_ByLine.TryGetValue(line, out LineContents contents))
            {
                contents = Read(line);
                m_ByLine.Add(line, contents);
            }

            return contents;
        }

        private LineContents Read(string line)
        {
            HashSet<string> shown    = new HashSet<string>(StringComparer.Ordinal);
            List<string>    problems = new List<string>();

            for (int i = 0; i < m_Files.Languages.Length; i++)
            {
                string language = m_Files.Languages[i];

                if (!m_Files.TryGetText(line, language, out string text))
                {
                    continue;
                }

                string[] found = m_Markup.ValidateMessage(text, language);
                string[] keys  = m_Markup.KeysShown(text);

                for (int j = 0; j < found.Length; j++)
                {
                    problems.Add($"{language}: {found[j]}");
                }

                AddWordsHoldingACommand(keys, language, problems);
                shown.UnionWith(keys);
            }

            string[] keysShown = new string[shown.Count];
            shown.CopyTo(keysShown);

            return new LineContents(problems.ToArray(), keysShown);
        }

        // What a line puts in is shown as written, so a command of its own would be too, braces and all.
        private void AddWordsHoldingACommand(string[] keys, string language, List<string> problems)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                if (m_Files.TryGetText(keys[i], language, out string words) && m_Markup.HoldsCommand(words))
                {
                    problems.Add($"{language}: it names [{keys[i]}], whose own words hold a command, which is shown as written there");
                }
            }
        }

        private readonly struct LineContents
        {
            /// <summary>What is wrong with it, each beginning with its language.</summary>
            internal readonly string[] Problems;

            internal readonly string[] KeysShown;

            internal LineContents(string[] problems, string[] keysShown)
            {
                Problems  = problems;
                KeysShown = keysShown;
            }
        }
    }
}
