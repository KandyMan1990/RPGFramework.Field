using System.Collections.Generic;
using RPGFramework.Field.Editor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Tests.Fields
{
    /// <summary>A new field's root, built as the Field Designer and Assets › Create build one.</summary>
    internal sealed class BuiltField
    {
        private readonly GameObject m_Root;

        internal BuiltField(FieldShape shape)
        {
            m_Root = FieldRootBuilder.Build("Field", shape);
        }

        internal FieldDimension Dimension => m_Root.GetComponent<FieldEntities>().Dimension;

        internal bool IsTileField => m_Root.GetComponentInChildren<WalkableTilemap>(true) != null;

        internal int[] SpawnIds()
        {
            SpawnPoint[] spawnPoints = m_Root.GetComponentsInChildren<SpawnPoint>(true);
            int[]        ids         = new int[spawnPoints.Length];

            for (int i = 0; i < spawnPoints.Length; i++)
            {
                ids[i] = spawnPoints[i].Id;
            }

            return ids;
        }

        internal Vector3 SpawnPosition => m_Root.GetComponentInChildren<SpawnPoint>(true).transform.position;

        internal string[] TilemapNames()
        {
            Tilemap[] tilemaps = m_Root.GetComponentsInChildren<Tilemap>(true);
            string[]  names    = new string[tilemaps.Length];

            for (int i = 0; i < tilemaps.Length; i++)
            {
                names[i] = tilemaps[i].name;
            }

            return names;
        }

        internal GameObject Tilemap(string name)
        {
            Tilemap[] tilemaps = m_Root.GetComponentsInChildren<Tilemap>(true);

            for (int i = 0; i < tilemaps.Length; i++)
            {
                if (tilemaps[i].name == name)
                {
                    return tilemaps[i].gameObject;
                }
            }

            return null;
        }

        internal List<string> ExportCamera()
        {
            List<string> problems = new List<string>();

            FieldDatabase.ValidateCamera(m_Root, new HashSet<int>(), problems);

            return problems;
        }

        internal void Destroy()
        {
            Object.DestroyImmediate(m_Root);
        }
    }
}
