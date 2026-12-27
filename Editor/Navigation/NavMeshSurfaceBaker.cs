using System.Collections.Generic;
using System.IO;
using RPGFramework.Field.Editor;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace RPGFramework.Field.Navigation.Editor
{
    /// <summary>
    /// Bakes a field's NavMesh Surface as its own Bake button does, but at once and from the prefab as it is on disk, so
    /// what is exported is never older than the field.
    /// </summary>
    internal sealed class NavMeshSurfaceBaker : IWalkableSurfaceBaker
    {
        // Unity's default is a third of the agent's radius, which leaves a character floating and a doorway half shut.
        private const float VOXEL_SIZE = 0.05f;

        GameObject IWalkableSurfaceBaker.Create()
        {
            GameObject     ground  = new GameObject("Ground");
            NavMeshSurface surface = ground.AddComponent<NavMeshSurface>();

            surface.collectObjects    = CollectObjects.Children;
            surface.useGeometry       = NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize = true;
            surface.voxelSize         = VOXEL_SIZE;
            surface.buildHeightMesh   = true;

            ground.AddComponent<NavMeshWalkableSurface>();

            return ground;
        }

        bool IWalkableSurfaceBaker.Bakes(IWalkableSurface surface)
        {
            return surface as NavMeshWalkableSurface != null;
        }

        IBakedSurface IWalkableSurfaceBaker.Bake(IWalkableSurface surface)
        {
            NavMeshSurface navMeshSurface = ((NavMeshWalkableSurface)surface).GetComponent<NavMeshSurface>();
            BakedNavMesh   baked          = new BakedNavMesh(Bake(navMeshSurface), navMeshSurface);

            if (!baked.IsEmpty)
            {
                return baked;
            }

            baked.Dispose();

            return null;
        }

        void IWalkableSurfaceBaker.Save(GameObject[] prefabs)
        {
            // A field copied from another points at that one's ground until it has its own.
            HashSet<string> taken = new HashSet<string>();

            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i].GetComponentInChildren<NavMeshWalkableSurface>(true) != null)
                {
                    Save(AssetDatabase.GetAssetPath(prefabs[i]), taken);
                }
            }
        }

        private static void Save(string prefabPath, HashSet<string> taken)
        {
            GameObject field = PrefabUtility.LoadPrefabContents(prefabPath);

            try
            {
                NavMeshWalkableSurface walkable = field.GetComponentInChildren<NavMeshWalkableSurface>();

                if (walkable == null)
                {
                    return;
                }

                NavMeshSurface surface = walkable.GetComponent<NavMeshSurface>();
                NavMeshData    saved   = surface.navMeshData;
                string         path    = saved != null ? AssetDatabase.GetAssetPath(saved) : string.Empty;
                NavMeshData    baked   = Bake(surface);

                ClearUnused(baked);

                if (path.Length > 0 && taken.Add(path))
                {
                    Overwrite(saved, baked);

                    return;
                }

                path = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(Path.GetDirectoryName(prefabPath), $"NavMesh-{field.name}.asset"));

                AssetDatabase.CreateAsset(baked, path);
                taken.Add(path);

                surface.navMeshData = baked;
                PrefabUtility.SaveAsPrefabAsset(field, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(field);
            }
        }

        // In place, so the prefab goes on naming it, and only where it changed, so no file does for nothing.
        private static void Overwrite(NavMeshData saved, NavMeshData baked)
        {
            baked.name = saved.name;

            if (!IsSame(saved, baked))
            {
                EditorUtility.CopySerialized(baked, saved);
                EditorUtility.SetDirty(saved);
                AssetDatabase.SaveAssetIfDirty(saved);
            }

            Object.DestroyImmediate(baked);
        }

        // The surface is left as it was, naming what it was saved with.
        private static NavMeshData Bake(NavMeshSurface surface)
        {
            NavMeshData saved = surface.navMeshData;

            surface.BuildNavMesh();
            surface.RemoveData();

            NavMeshData baked = surface.navMeshData;

            surface.navMeshData = saved;

            return baked;
        }

        // The same ground bakes to the same data but for a branch of its heights' tree: how many triangles a leaf has, which
        // Unity leaves as whatever was in memory where the node is a branch, its index negative.
        private static void ClearUnused(NavMeshData baked)
        {
            SerializedObject   serialized = new SerializedObject(baked);
            SerializedProperty meshes     = serialized.FindProperty("m_HeightMeshes");

            for (int i = 0; i < meshes.arraySize; i++)
            {
                SerializedProperty nodes = meshes.GetArrayElementAtIndex(i).FindPropertyRelative("m_Nodes");

                for (int j = 0; j < nodes.arraySize; j++)
                {
                    SerializedProperty node = nodes.GetArrayElementAtIndex(j);

                    if (node.FindPropertyRelative("i").intValue < 0)
                    {
                        node.FindPropertyRelative("n").intValue = 0;
                    }
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool IsSame(Object a, Object b)
        {
            SerializedObject   serializedA = new SerializedObject(a);
            SerializedObject   serializedB = new SerializedObject(b);
            SerializedProperty property    = serializedA.GetIterator();

            for (bool more = property.Next(true); more; more = property.Next(false))
            {
                if (!SerializedProperty.DataEquals(property, serializedB.FindProperty(property.propertyPath)))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
