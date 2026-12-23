using System;
using System.Collections.Generic;
using RPGFramework.Core.Editor.Dialogue;
using RPGFramework.Localisation.Editor;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The marks a line's text has, <c>Slam</c> for <c>{Mark Slam}</c>, in each language it has text in, read from the text
    /// last generated.
    /// </summary>
    internal sealed class DialogueMarks
    {
        private readonly ILocalisationFiles             m_Files;
        private readonly IDialogueMarkupValidator       m_Markup;
        private readonly Dictionary<string, string[][]> m_ByLine;

        internal DialogueMarks(ILocalisationFiles files, IDialogueMarkupValidator markup)
        {
            m_Files  = files;
            m_Markup = markup;
            m_ByLine = new Dictionary<string, string[][]>(StringComparer.Ordinal);
        }

        /// <summary>Adds to <paramref name="marks" /> each mark a line, named by its key, has in any language.</summary>
        internal void AddTo(ICollection<string> marks, string line)
        {
            string[][] byLanguage = Of(line);

            for (int i = 0; i < byLanguage.Length; i++)
            {
                string[] inLanguage = byLanguage[i] ?? Array.Empty<string>();

                for (int j = 0; j < inLanguage.Length; j++)
                {
                    if (!marks.Contains(inLanguage[j]))
                    {
                        marks.Add(inLanguage[j]);
                    }
                }
            }
        }

        /// <summary>
        /// The languages whose text for a line, named by its key, has not got the mark, separated by commas, leaving out one
        /// with no text for it yet. Empty where all of them have it, or none.
        /// </summary>
        internal string LanguagesWithout(string line, string mark)
        {
            string[][]   byLanguage = Of(line);
            List<string> without    = new List<string>();
            bool         isInOne    = false;

            for (int i = 0; i < byLanguage.Length; i++)
            {
                if (byLanguage[i] == null)
                {
                    continue;
                }

                if (Array.IndexOf(byLanguage[i], mark) >= 0)
                {
                    isInOne = true;
                }
                else
                {
                    without.Add(m_Files.Languages[i]);
                }
            }

            return isInOne ? string.Join(", ", without) : string.Empty;
        }

        // One per language, null where the line has no text in it.
        private string[][] Of(string line)
        {
            if (!m_ByLine.TryGetValue(line, out string[][] byLanguage))
            {
                string[] languages = m_Files.Languages;

                byLanguage = new string[languages.Length][];

                for (int i = 0; i < languages.Length; i++)
                {
                    if (m_Files.TryGetText(line, languages[i], out string text) && text.Length > 0)
                    {
                        byLanguage[i] = m_Markup.MarksIn(text);
                    }
                }

                m_ByLine.Add(line, byLanguage);
            }

            return byLanguage;
        }
    }
}
