using System;
using System.Collections.Generic;
using RPGFramework.Core.Editor;
using RPGFramework.Core.Memory;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The scripts naming a variable, in the fields the Field Designer lists, for the Variable Map's Delete to list. A
    /// script names one as <c>$Name</c> followed by anything that cannot continue a name, so <c>$Money</c> is not
    /// found in <c>$MoneyMaximum</c>, and a record's field or an element names the whole variable.
    /// </summary>
    internal sealed class FieldVariableReaders : IVariableReaders
    {
        private const char   PREFIX = '$';
        private const string READER = "the field {0}'s script {1}.{2}";

        private readonly IReadOnlyList<FieldDefinitionAuthoring> m_Fields;

        /// <summary>The fields of the project's Field Designer, read as Delete asks.</summary>
        public FieldVariableReaders()
        {
            m_Fields = null;
        }

        internal FieldVariableReaders(IReadOnlyList<FieldDefinitionAuthoring> fields)
        {
            m_Fields = fields;
        }

        string[] IVariableReaders.ReadersOf(VariableMapAsset map, string variableName, uint variableId)
        {
            IReadOnlyList<FieldDefinitionAuthoring> fields  = m_Fields ?? ProjectFields();
            List<string>                            readers = new List<string>();

            for (int i = 0; i < fields.Count; i++)
            {
                GameObject    prefab   = fields[i].Prefab;
                FieldEntities entities = prefab != null ? prefab.GetComponent<FieldEntities>() : null;

                if (entities == null)
                {
                    continue;
                }

                List<FieldEntityRecord> records = entities.Entities;

                for (int j = 0; j < records.Count; j++)
                {
                    List<FieldScriptRecord> scripts = records[j].Scripts;

                    for (int k = 0; k < scripts.Count; k++)
                    {
                        if (!Names(scripts[k].Text, variableName))
                        {
                            continue;
                        }

                        string script = ScriptName(scripts[k]);
                        string reader = string.Format(READER, prefab.name, records[j].Name, script);

                        if (!readers.Contains(reader))
                        {
                            readers.Add(reader);
                        }
                    }
                }
            }

            return readers.ToArray();
        }

        private static IReadOnlyList<FieldDefinitionAuthoring> ProjectFields()
        {
            FieldDesignerData data = FieldDesignerDataUtility.FindData();

            return data != null ? data.Fields : Array.Empty<FieldDefinitionAuthoring>();
        }

        private static bool Names(string text, string variableName)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(variableName))
            {
                return false;
            }

            string token = PREFIX + variableName;
            int    found = text.IndexOf(token, StringComparison.Ordinal);

            while (found >= 0)
            {
                int after = found + token.Length;

                if (after == text.Length || !ContinuesName(text[after]))
                {
                    return true;
                }

                found = text.IndexOf(token, after, StringComparison.Ordinal);
            }

            return false;
        }

        private static bool ContinuesName(char character) => char.IsLetterOrDigit(character) || character == '_';

        // A script's name is the author's, and may be left empty: its type says which it is.
        private static string ScriptName(FieldScriptRecord script) => string.IsNullOrEmpty(script.Name) ? script.Type.ToString() : script.Name;
    }
}
