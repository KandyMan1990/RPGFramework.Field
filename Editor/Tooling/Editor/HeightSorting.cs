using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Whether the project's 2D renderers draw what is lower on the screen in front, which is what puts a character before or
    /// behind another. It is a setting of the Renderer 2D asset, never read from the camera, so a package cannot bring it. The
    /// assets are read by their serialized names, so nothing here needs the Universal Render Pipeline.
    /// </summary>
    internal static class HeightSorting
    {
        private const string RENDERERS = "m_RendererDataList";
        private const string MODE      = "m_TransparencySortMode";
        private const string AXIS      = "m_TransparencySortAxis";

        /// <summary>The project's 2D renderers that do not sort by height, from every pipeline its quality levels use.</summary>
        internal static Object[] FindUnsorted()
        {
            return FindUnsorted(GraphicsSettings.allConfiguredRenderPipelines);
        }

        internal static Object[] FindUnsorted(IReadOnlyList<Object> pipelines)
        {
            List<Object> unsorted = new List<Object>();

            for (int i = 0; i < pipelines.Count; i++)
            {
                SerializedProperty renderers = pipelines[i] != null ? new SerializedObject(pipelines[i]).FindProperty(RENDERERS) : null;

                for (int j = 0; renderers != null && j < renderers.arraySize; j++)
                {
                    Object renderer = renderers.GetArrayElementAtIndex(j).objectReferenceValue;

                    if (renderer != null && !unsorted.Contains(renderer) && !SortsByHeight(renderer))
                    {
                        unsorted.Add(renderer);
                    }
                }
            }

            return unsorted.ToArray();
        }

        internal static void Sort(IReadOnlyList<Object> renderers)
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                SerializedObject renderer = new SerializedObject(renderers[i]);

                renderer.FindProperty(MODE).intValue     = (int)TransparencySortMode.CustomAxis;
                renderer.FindProperty(AXIS).vector3Value = Vector3.up;
                renderer.ApplyModifiedProperties();

                AssetDatabase.SaveAssetIfDirty(renderers[i]);
            }
        }

        // One without the setting is a 3D renderer.
        private static bool SortsByHeight(Object renderer)
        {
            SerializedObject   serialized = new SerializedObject(renderer);
            SerializedProperty mode       = serialized.FindProperty(MODE);

            return mode == null || (mode.intValue == (int)TransparencySortMode.CustomAxis && serialized.FindProperty(AXIS).vector3Value.y > 0f);
        }
    }
}
