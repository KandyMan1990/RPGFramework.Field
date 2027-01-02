using System.IO;
using RPGFramework.Field.Editor;
using RPGFramework.Localisation.Editor;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Fields
{
    /// <summary>
    /// A list of fields saved in a folder of its own, with prefabs for it to list, as only a saved asset is written and
    /// undone as the project's is.
    /// </summary>
    internal sealed class SavedFieldList
    {
        private const string PARENT = "Assets";
        private const string FOLDER = "FieldListTests";
        private const string PATH   = PARENT + "/" + FOLDER;
        private const string LIST   = PATH + "/Fields.asset";

        internal FieldDesignerData      Data    { get; }
        internal FieldEntries           Entries { get; }
        internal GameObject             Town    { get; }
        internal GameObject             Cave    { get; }
        internal GameObject             Tower   { get; }
        internal LocalisationSheetAsset Sheet   { get; }

        /// <summary>A list of Town, Cave and Tower, with nothing unsaved and nothing of its own to undo.</summary>
        internal SavedFieldList()
        {
            AssetDatabase.DeleteAsset(PATH);
            AssetDatabase.CreateFolder(PARENT, FOLDER);

            Town  = SaveField("Town");
            Cave  = SaveField("Cave");
            Tower = SaveField("Tower");
            Sheet = ScriptableObject.CreateInstance<LocalisationSheetAsset>();
            Data  = ScriptableObject.CreateInstance<FieldDesignerData>();

            AssetDatabase.CreateAsset(Sheet, PATH + "/Sheet.asset");

            Data.FieldDatabase.Fields.Add(new FieldDefinitionAuthoring { Prefab = Town });
            Data.FieldDatabase.Fields.Add(new FieldDefinitionAuthoring
                                          {
                                              Prefab             = Cave,
                                              LocalisationSheets = new[] { Sheet },
                                              LocationName       = "Places/Cave",
                                              ExitTransition     = "Wipe",
                                              EntryTransition    = "Iris"
                                          });
            Data.FieldDatabase.Fields.Add(new FieldDefinitionAuthoring { Prefab = Tower });

            AssetDatabase.CreateAsset(Data, LIST);
            AssetDatabase.SaveAssetIfDirty(Data);

            Entries = new FieldEntries(Data);

            // What a test does next is undone by itself, not with whatever the editor did last.
            Undo.IncrementCurrentGroup();
        }

        /// <summary>The prefabs' names in order, as the list's rows read.</summary>
        internal string[] Names()
        {
            string[] names = new string[Data.Fields.Count];

            for (int i = 0; i < names.Length; i++)
            {
                names[i] = Entries.NameAt(i);
            }

            return names;
        }

        /// <summary>Picks a field's prefab as the Prefab page does.</summary>
        internal void Pick(int index, GameObject prefab)
        {
            Entries.Find(index, FieldEntries.PREFAB).objectReferenceValue = prefab;
            Entries.SerializedObject.ApplyModifiedProperties();
        }

        /// <summary>Saves it as Unity saves everything, only if it knows of a change, and counts the fields in the file.</summary>
        internal int SaveAndCount()
        {
            AssetDatabase.SaveAssetIfDirty(Data);

            return File.ReadAllText(LIST).Split(FieldEntries.PREFAB + ":").Length - 1;
        }

        internal void Delete()
        {
            Undo.ClearUndo(Data);
            AssetDatabase.DeleteAsset(PATH);
        }

        private static GameObject SaveField(string name)
        {
            GameObject field = new GameObject(name, typeof(FieldEntities));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(field, $"{PATH}/{name}.prefab");

            Object.DestroyImmediate(field);

            return prefab;
        }
    }
}
