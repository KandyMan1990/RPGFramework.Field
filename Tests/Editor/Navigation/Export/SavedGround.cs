using System.IO;
using RPGFramework.Field.Editor;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>A field with ground, saved as a prefab in a folder of its own, and its ground as an export bakes and saves it.</summary>
    internal sealed class SavedGround
    {
        private const string FOLDER = "Assets/GroundTests";

        private readonly WalkableSurfaceBakers m_Bakers;

        internal SavedGround()
        {
            m_Bakers = new WalkableSurfaceBakers();

            AssetDatabase.CreateFolder("Assets", "GroundTests");

            GroundToExport field = new GroundToExport(FieldShape.ThreeD).WithFloor().WithStairs();

            PrefabUtility.SaveAsPrefabAsset(field.Root, PathOf("Field"));
            field.Destroy();
        }

        internal static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PathOf(name));

        /// <summary>The asset a field's ground is kept in, or empty for one never baked.</summary>
        internal static string GroundOf(string name)
        {
            return AssetDatabase.GetAssetPath(Prefab(name).GetComponentInChildren<NavMeshSurface>().navMeshData);
        }

        internal void Export(params string[] names)
        {
            GameObject[] prefabs = new GameObject[names.Length];

            for (int i = 0; i < names.Length; i++)
            {
                prefabs[i] = Prefab(names[i]);
            }

            m_Bakers.Save(prefabs);
        }

        internal void Copy(string from, string to)
        {
            AssetDatabase.CopyAsset(PathOf(from), PathOf(to));
        }

        internal void Widen(string name)
        {
            GameObject field = PrefabUtility.LoadPrefabContents(PathOf(name));

            field.transform.Find("Ground/Floor").GetComponent<BoxCollider>().size = new Vector3(20f, 1f, 10f);
            PrefabUtility.SaveAsPrefabAsset(field, PathOf(name));
            PrefabUtility.UnloadPrefabContents(field);
        }

        /// <summary>Every byte of the field's prefab and of its ground.</summary>
        internal static string Contents(string name)
        {
            return $"{File.ReadAllText(PathOf(name))}{System.Convert.ToBase64String(File.ReadAllBytes(GroundOf(name)))}";
        }

        internal void Delete()
        {
            AssetDatabase.DeleteAsset(FOLDER);
        }

        private static string PathOf(string name) => $"{FOLDER}/{name}.prefab";
    }
}
