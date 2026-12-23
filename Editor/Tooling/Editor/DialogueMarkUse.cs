using System;
using System.Collections.Generic;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Which marks a field's scripts wait for on each dialogue channel, and which lines they show there.<br /><br />
    /// Which line is showing when a script begins to wait depends on the order scripts run in, which export cannot know —
    /// but a mark none of the lines shown on that channel has can never be passed, and the script would only carry on once
    /// the whole line had typed. So would one waiting for a mark a translation has lost, in that language alone.
    /// </summary>
    internal sealed class DialogueMarkUse
    {
        private readonly DialogueMarks                    m_Marks;
        private readonly Dictionary<string, List<string>> m_LinesByChannel;
        private readonly List<Wait>                       m_Waits;

        internal DialogueMarkUse(DialogueMarks marks)
        {
            m_Marks          = marks;
            m_LinesByChannel = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            m_Waits          = new List<Wait>();
        }

        internal void Read(string[] lines, string scriptDescription)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                string channel = ChannelOf(opCode, parts);

                if (channel == null)
                {
                    continue;
                }

                for (int argument = 0; argument < opCode.Arguments.Count && argument + 1 < parts.Length; argument++)
                {
                    switch (opCode.Arguments[argument].Type)
                    {
                        case ArgumentType.DialogueMark:
                            m_Waits.Add(new Wait(channel, parts[argument + 1], scriptDescription));
                            break;

                        case ArgumentType.LocalisationKey:
                            AddLine(channel, parts[argument + 1]);
                            break;

                        case ArgumentType.LocalisationKeyList:
                            // The list runs to the end of the line.
                            for (int part = argument + 1; part < parts.Length; part++)
                            {
                                AddLine(channel, parts[part]);
                            }

                            break;
                    }
                }
            }
        }

        internal void Validate(string fieldName, List<string> problems)
        {
            for (int i = 0; i < m_Waits.Count; i++)
            {
                Wait wait = m_Waits[i];

                if (!m_LinesByChannel.TryGetValue(wait.Channel, out List<string> lines))
                {
                    problems.Add($"{wait.Script} waits for {{Mark {wait.Mark}}} on channel [{wait.Channel}], where nothing in {fieldName} shows dialogue");
                    continue;
                }

                List<string> marks = new List<string>();

                for (int j = 0; j < lines.Count; j++)
                {
                    m_Marks.AddTo(marks, lines[j]);
                }

                if (!marks.Contains(wait.Mark))
                {
                    string has = marks.Count == 0 ? "They have no marks" : $"Their marks are {string.Join(", ", marks)}";

                    problems.Add($"{wait.Script} waits for {{Mark {wait.Mark}}} on channel [{wait.Channel}], which none of the lines {fieldName} shows there has: {string.Join(", ", lines)}. {has}. The text is as last generated");
                    continue;
                }

                for (int j = 0; j < lines.Count; j++)
                {
                    string without = m_Marks.LanguagesWithout(lines[j], wait.Mark);

                    if (without.Length > 0)
                    {
                        problems.Add($"{wait.Script} waits for {{Mark {wait.Mark}}}, which [{lines[j]}] has in one language and not in {without}. Put it in that text too, and generate the localisation again");
                    }
                }
            }
        }

        private static string ChannelOf(FieldOpCodeInfo opCode, string[] parts)
        {
            for (int i = 0; i < opCode.Arguments.Count && i + 1 < parts.Length; i++)
            {
                if (opCode.Arguments[i].Type == ArgumentType.DialogueChannel)
                {
                    return parts[i + 1];
                }
            }

            return null;
        }

        private void AddLine(string channel, string line)
        {
            if (!m_LinesByChannel.TryGetValue(channel, out List<string> lines))
            {
                lines = new List<string>();
                m_LinesByChannel.Add(channel, lines);
            }

            if (!lines.Contains(line))
            {
                lines.Add(line);
            }
        }

        private readonly struct Wait
        {
            internal readonly string Channel;
            internal readonly string Mark;
            internal readonly string Script;

            internal Wait(string channel, string mark, string script)
            {
                Channel = channel;
                Mark    = mark;
                Script  = script;
            }
        }
    }
}
