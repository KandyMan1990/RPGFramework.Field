using System.Collections.Generic;
using RPGFramework.Field.Editor;
using RPGFramework.Localisation.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>A Field Designer's list, its prefabs and sheets made in memory, written to the file a player reads.</summary>
    internal sealed class FieldsToWrite
    {
        private readonly List<FieldDefinitionAuthoring> m_Fields;
        private readonly List<Object>                   m_Made;

        internal FieldsToWrite()
        {
            m_Fields = new List<FieldDefinitionAuthoring>();
            m_Made   = new List<Object>();
        }

        internal FieldDefinitionAuthoring Add(string name, params string[] sheetNames)
        {
            FieldDefinitionAuthoring field = new FieldDefinitionAuthoring
                                             {
                                                 Prefab             = Keep(new GameObject(name)),
                                                 LocalisationSheets = new LocalisationSheetAsset[sheetNames.Length]
                                             };

            for (int i = 0; i < sheetNames.Length; i++)
            {
                field.LocalisationSheets[i]      = Keep(ScriptableObject.CreateInstance<LocalisationSheetAsset>());
                field.LocalisationSheets[i].name = sheetNames[i];
            }

            m_Fields.Add(field);

            return field;
        }

        internal void AddWithNoPrefab() => m_Fields.Add(new FieldDefinitionAuthoring());

        internal byte[] Write() => FieldFileWriter.Write(m_Fields);

        internal void Destroy()
        {
            for (int i = 0; i < m_Made.Count; i++)
            {
                Object.DestroyImmediate(m_Made[i]);
            }
        }

        private T Keep<T>(T made) where T : Object
        {
            m_Made.Add(made);

            return made;
        }
    }
}
