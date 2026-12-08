using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    internal sealed class FieldDesignerData : ScriptableObject
    {
        [SerializeField]
        [HideInInspector]
        private FieldDatabase m_FieldDatabase = new FieldDatabase();

        public FieldDatabase                  FieldDatabase => m_FieldDatabase;
        public List<FieldDefinitionAuthoring> Fields        => m_FieldDatabase.Fields;

        public void Save()
        {
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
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
