using System.Collections.Generic;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The text a field's scripts show, by its keys, against the sheets the field lists, as a key is hashed into the
    /// bytecode and one the field does not load only shows as a missing string in play.
    /// </summary>
    internal sealed class FieldTextUse
    {
        private readonly DialogueKeysShown   m_Shown;
        private readonly ICollection<string> m_FieldKeys;
        private readonly List<string>        m_SheetsWithoutKeys;
        private readonly ICollection<string> m_ProjectKeys;

        /// <param name="shown">What the project's lines hold.</param>
        /// <param name="fieldKeys">The keys of the sheets the field lists.</param>
        /// <param name="sheetsWithoutKeys">Those of its sheets with no keys recorded.</param>
        /// <param name="projectKeys">The keys of every sheet of the project.</param>
        internal FieldTextUse(DialogueKeysShown shown, ICollection<string> fieldKeys, List<string> sheetsWithoutKeys, ICollection<string> projectKeys)
        {
            m_Shown             = shown;
            m_FieldKeys         = fieldKeys;
            m_SheetsWithoutKeys = sheetsWithoutKeys;
            m_ProjectKeys       = projectKeys;
        }

        internal void Validate(string[] lines, string script, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                string subject = SubjectOf(opCode, parts, out bool isNotice);

                for (int argument = 0; argument < opCode.Arguments.Count && argument + 1 < parts.Length; argument++)
                {
                    switch (opCode.Arguments[argument].Type)
                    {
                        case ArgumentType.LocalisationKey when isNotice:
                            if (IsLoaded(parts[argument + 1], script, problems))
                            {
                                m_Shown.CheckNotice(parts[argument + 1], subject, script, m_FieldKeys, m_ProjectKeys, problems);
                            }

                            break;

                        case ArgumentType.LocalisationKey:
                            ValidateMessage(parts[argument + 1], script, problems);
                            break;

                        case ArgumentType.LocalisationKeyList:
                            // The list runs to the end of the line.
                            for (int part = argument + 1; part < parts.Length; part++)
                            {
                                ValidateMessage(parts[part], script, problems);
                            }

                            break;
                    }
                }

                if (subject.Length > 0)
                {
                    IsLoaded(subject, script, problems);
                }
            }
        }

        /// <summary>What a notice names, empty for nothing; <paramref name="isNotice" /> false for any other line.</summary>
        private static string SubjectOf(FieldOpCodeInfo opCode, string[] parts, out bool isNotice)
        {
            isNotice = false;

            for (int i = 0; i < opCode.Arguments.Count; i++)
            {
                if (opCode.Arguments[i].Type == ArgumentType.OptionalLocalisationKey)
                {
                    isNotice = true;

                    return i + 1 < parts.Length ? parts[i + 1] : string.Empty;
                }
            }

            return string.Empty;
        }

        private void ValidateMessage(string key, string script, List<string> problems)
        {
            if (IsLoaded(key, script, problems))
            {
                m_Shown.Check(key, script, m_FieldKeys, m_ProjectKeys, problems);
            }
        }

        // The sheets record their keys when generated, so one generated before that is said to have none, rather than every
        // key being reported as unknown.
        private bool IsLoaded(string key, string script, List<string> problems)
        {
            if (m_FieldKeys.Contains(key))
            {
                return true;
            }

            string recorded = m_SheetsWithoutKeys.Count == 0 ? string.Empty : $". Sheet(s) {string.Join(", ", m_SheetsWithoutKeys)} have no keys recorded — generate the localisation again so they are";

            problems.Add($"{script} shows [{key}], which none of this field's sheets has{recorded}");

            return false;
        }
    }
}
