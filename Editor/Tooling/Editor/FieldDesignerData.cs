using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    internal sealed class FieldDesignerData : ScriptableObject
    {
        /// <summary>Where the list of fields is in the serialized asset, which <see cref="FieldEntries" /> edits.</summary>
        internal const string FIELDS = nameof(m_FieldDatabase) + "." + FieldDatabase.FIELDS;

        [SerializeField]
        [HideInInspector]
        private FieldDatabase m_FieldDatabase = new FieldDatabase();

        public FieldDatabase                           FieldDatabase => m_FieldDatabase;
        public IReadOnlyList<FieldDefinitionAuthoring> Fields        => m_FieldDatabase.Fields;

        public void Save()
        {
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Runs a build of the fields' bundles, then saves what the database recorded of it. A bundle build unloads every
        /// asset nothing in the editor holds, this one too when no window shows it, so it is kept loaded until saved.
        /// </summary>
        internal T BuildAndSave<T>(Func<FieldDatabase, T> build)
        {
            HideFlags flags = hideFlags;
            T         built;

            hideFlags = flags | HideFlags.DontUnloadUnusedAsset;

            try
            {
                built = build(m_FieldDatabase);
            }
            finally
            {
                hideFlags = flags;
            }

            Save();

            return built;
        }
    }

    internal static class FieldDesignerDataUtility
    {
        private const string SEARCH_PARAMETERS = "t:FieldDesignerData";

        internal static FieldDesignerData FindData()
        {
            string[] guids = AssetDatabase.FindAssets(SEARCH_PARAMETERS);

            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);

                FieldDesignerData existing = AssetDatabase.LoadAssetAtPath<FieldDesignerData>(path);

                if (existing != null)
                {
                    return existing;
                }
            }

            return null;
        }
    }
}
