using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The Field Designer's list of fields, edited through its asset's serialized object as an inspector edits it, so
    /// Unity records an undo for every change and knows there is something to save.
    /// </summary>
    internal sealed class FieldEntries
    {
        internal const string PREFAB           = nameof(FieldDefinitionAuthoring.Prefab);
        internal const string SHEETS           = nameof(FieldDefinitionAuthoring.LocalisationSheets);
        internal const string LOCATION_NAME    = nameof(FieldDefinitionAuthoring.LocationName);
        internal const string EXIT_TRANSITION  = nameof(FieldDefinitionAuthoring.ExitTransition);
        internal const string ENTRY_TRANSITION = nameof(FieldDefinitionAuthoring.EntryTransition);

        private const string NO_PREFAB = "Unknown";

        private readonly FieldDesignerData m_Data;
        private readonly SerializedObject  m_SerializedObject;

        internal FieldEntries(FieldDesignerData data)
        {
            m_Data             = data;
            m_SerializedObject = new SerializedObject(data);
        }

        internal SerializedObject SerializedObject => m_SerializedObject;

        internal int Count => m_Data.Fields.Count;

        /// <summary>One thing an entry says of its field, by one of the names here, for a control to be bound to.</summary>
        internal SerializedProperty Find(int index, string name) => Fields().GetArrayElementAtIndex(index).FindPropertyRelative(name);

        /// <summary>A field is listed by its prefab's name, as it has none of its own.</summary>
        internal string NameAt(int index)
        {
            GameObject prefab = m_Data.Fields[index].Prefab;

            return prefab != null ? prefab.name : NO_PREFAB;
        }

        internal GameObject[] Prefabs()
        {
            GameObject[] prefabs = new GameObject[m_Data.Fields.Count];

            for (int i = 0; i < prefabs.Length; i++)
            {
                prefabs[i] = m_Data.Fields[i].Prefab;
            }

            return prefabs;
        }

        /// <summary>Lists a field last, empty but for its prefab, or for nothing where that is null.</summary>
        internal int Add(GameObject prefab)
        {
            SerializedProperty fields = Fields();
            int                index  = fields.arraySize;

            fields.InsertArrayElementAtIndex(index);

            // An inserted element is a copy of the one before it.
            fields.GetArrayElementAtIndex(index).boxedValue = new FieldDefinitionAuthoring { Prefab = prefab };

            m_SerializedObject.ApplyModifiedProperties();

            return index;
        }

        internal void Delete(int index)
        {
            Fields().DeleteArrayElementAtIndex(index);

            m_SerializedObject.ApplyModifiedProperties();
        }

        internal void Move(int from, int to)
        {
            Fields().MoveArrayElement(from, to);

            m_SerializedObject.ApplyModifiedProperties();
        }

        /// <summary>
        /// Whether a place in the list holds the field it held when the prefabs were <paramref name="before" />. A prefab
        /// picked for an entry, or that undone, changes its place alone; a field moved changes two, and one added or
        /// deleted changes how many there are.
        /// </summary>
        internal bool IsStillAt(int index, GameObject[] before)
        {
            GameObject[] now = Prefabs();

            if (index >= now.Length || index >= before.Length)
            {
                return false;
            }

            if (now[index] == before[index])
            {
                return true;
            }

            if (now.Length != before.Length)
            {
                return false;
            }

            for (int i = 0; i < now.Length; i++)
            {
                if (i != index && now[i] != before[i])
                {
                    return false;
                }
            }

            return true;
        }

        // Read again first, as an export, an undo and the page of what fields share write the asset itself.
        private SerializedProperty Fields()
        {
            m_SerializedObject.Update();

            return m_SerializedObject.FindProperty(FieldDesignerData.FIELDS);
        }
    }
}
