using System;
using System.Collections.Generic;
using RPGFramework.Menu.SharedTypes.Constants;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Where a field's scripts save or let the player save, and whether its inits say what music it has.<br /><br />
    /// A field that says nothing plays on whatever the last one left, and after a load there was no last one, so it would
    /// be silent. Only an init is certain to run on a load; which way its tests go, export cannot know.
    /// </summary>
    internal sealed class FieldSaveUse
    {
        private string m_FirstSave;
        private bool   m_InitSetsMusic;

        internal FieldSaveUse()
        {
            m_FirstSave     = null;
            m_InitSetsMusic = false;
        }

        /// <summary>One entity's scripts, an autosave in one of its inits, or in a script they call, refused at once.</summary>
        internal void Read(string entityName, IReadOnlyList<FieldScriptRecord> scripts, List<string> problems)
        {
            string[][] lines  = new string[scripts.Count][];
            bool[]     inInit = new bool[scripts.Count];

            for (int i = 0; i < scripts.Count; i++)
            {
                lines[i] = (scripts[i].Text ?? string.Empty).Split('\n');
            }

            for (int i = 0; i < scripts.Count; i++)
            {
                if (scripts[i].Type == FieldScriptType.Init)
                {
                    MarkCalled(i, lines, inInit);
                }
            }

            for (int i = 0; i < scripts.Count; i++)
            {
                string scriptDescription = $"{entityName} script [{i}] ({scripts[i].Type})";

                for (int line = 0; line < lines[i].Length; line++)
                {
                    ReadLine(FieldScriptLine.Split(lines[i][line]), scriptDescription, inInit[i], problems);
                }
            }
        }

        internal void Validate(string fieldName, List<string> problems)
        {
            if (m_FirstSave != null && !m_InitSetsMusic)
            {
                problems.Add($"{m_FirstSave}, but no init script in {fieldName} starts or stops the music, so a load there would be silent whatever was playing. Put PLAY_MUSIC or CROSSFADE_MUSIC in one, or STOP_MUSIC if the field has no music");
            }
        }

        private void ReadLine(string[] parts, string scriptDescription, bool inInit, List<string> problems)
        {
            if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode))
            {
                return;
            }

            switch (opCode.OpCode)
            {
                case FieldScriptOpCode.Autosave:
                    m_FirstSave ??= $"{scriptDescription} uses {parts[0]}";

                    if (inInit)
                    {
                        problems.Add($"{scriptDescription} uses {parts[0]} as the field loads, before the party is placed, so the save would hold where it stood in the last field. Move it into a {nameof(FieldScriptType.Default)} script");
                    }

                    break;

                case FieldScriptOpCode.SaveAccessibility:
                    // A variable may allow it.
                    if (parts.Length > 1 && !string.Equals(parts[1], bool.FalseString, StringComparison.OrdinalIgnoreCase))
                    {
                        m_FirstSave ??= $"{scriptDescription} lets the player save with {parts[0]}";
                    }

                    break;

                case FieldScriptOpCode.OpenMenu:
                    if (parts.Length > 1 && parts[1] == MenuIds.SAVE)
                    {
                        m_FirstSave ??= $"{scriptDescription} lets the player save with {parts[0]} {parts[1]}";
                    }

                    break;

                case FieldScriptOpCode.PlayMusic:
                case FieldScriptOpCode.CrossfadeMusic:
                case FieldScriptOpCode.StopMusic:
                    m_InitSetsMusic |= inInit;
                    break;
            }
        }

        private static void MarkCalled(int script, string[][] lines, bool[] called)
        {
            if (called[script])
            {
                return;
            }

            called[script] = true;

            List<int> calls = FieldDatabase.CalledScripts(lines[script], lines.Length);

            for (int i = 0; i < calls.Count; i++)
            {
                MarkCalled(calls[i], lines, called);
            }
        }
    }
}
