using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Editor
{
    /// <summary>What a new field starts as: 2D walked freely, 2D walked tile by tile, or 3D.</summary>
    internal enum FieldShape
    {
        TwoD,
        TwoDTiles,
        ThreeD
    }

    /// <summary>
    /// Builds a new field's root: <see cref="FieldEntities" /> of its shape's dimension, a fixed camera, spawn point 0
    /// and, in 2D, an empty ground and walls to paint — what export accepts and a jump can reach. The Field Designer's
    /// New Field button and Assets › Create both make a field through it.
    /// </summary>
    internal static class FieldRootBuilder
    {
        internal const string DEFAULT_NAME = "NewField";

        private const string MENU                  = "Assets/Create/RPG Framework/Field/";
        private const int    MENU_PRIORITY         = 0;
        private const int    TILEMAP_SORTING_ORDER = -1;

        internal static GameObject Build(string name, FieldShape shape)
        {
            GameObject    root  = new GameObject(name);
            FieldEntities field = root.AddComponent<FieldEntities>();

            FieldDimension dimension = shape == FieldShape.ThreeD ? FieldDimension.ThreeD : FieldDimension.TwoD;

            SerializedObject serializedField = new SerializedObject(field);
            serializedField.FindProperty("m_Dimension").intValue = (int)dimension;
            serializedField.ApplyModifiedPropertiesWithoutUndo();

            Tilemap ground = shape != FieldShape.ThreeD ? BuildTilemaps(root, shape == FieldShape.TwoDTiles) : null;

            FieldCameraBuilder.BuildFixed(field, root);

            SpawnPoint spawnPoint = FieldEntityBodyBuilder.BuildSpawnPoint(field);

            // A tile walker stands on a tile's centre; export refuses the field until the tile under it is painted.
            if (shape == FieldShape.TwoDTiles)
            {
                spawnPoint.transform.position = ground.GetCellCenterWorld(Vector3Int.zero);
            }

            return root;
        }

        /// <summary>A new field saved as a prefab at <paramref name="path" />, named for its file.</summary>
        internal static GameObject CreatePrefab(string path, FieldShape shape)
        {
            GameObject root = Build(Path.GetFileNameWithoutExtension(path), shape);

            try
            {
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// A ground and walls under one grid. A field walked freely is stopped by its walls' collider; a tile field walks
        /// only where its ground has a tile, so its walls are only drawn.
        /// </summary>
        private static Tilemap BuildTilemaps(GameObject root, bool walkedByTile)
        {
            GameObject grid = new GameObject("Grid", typeof(Grid));
            grid.transform.SetParent(root.transform, false);

            Tilemap ground = NewTilemap("Ground", grid);
            Tilemap walls  = NewTilemap("Walls",  grid);

            if (walkedByTile)
            {
                ground.gameObject.AddComponent<WalkableTilemap>();
            }
            else
            {
                walls.gameObject.AddComponent<TilemapCollider2D>();
            }

            return ground;
        }

        private static Tilemap NewTilemap(string name, GameObject grid)
        {
            GameObject tilemapObject = new GameObject(name);
            tilemapObject.transform.SetParent(grid.transform, false);

            Tilemap tilemap = tilemapObject.AddComponent<Tilemap>();
            tilemapObject.AddComponent<TilemapRenderer>().sortingOrder = TILEMAP_SORTING_ORDER;

            return tilemap;
        }

        [MenuItem(MENU + "2D Field", false, MENU_PRIORITY)]
        private static void Create2DField()
        {
            StartNaming(FieldShape.TwoD);
        }

        [MenuItem(MENU + "2D Tile Field", false, MENU_PRIORITY)]
        private static void Create2DTileField()
        {
            StartNaming(FieldShape.TwoDTiles);
        }

        [MenuItem(MENU + "3D Field", false, MENU_PRIORITY)]
        private static void Create3DField()
        {
            StartNaming(FieldShape.ThreeD);
        }

        /// <summary>Named in the selected folder before it is made, as Unity's own Create › Prefab is.</summary>
        private static void StartNaming(FieldShape shape)
        {
            ProjectWindowUtil.StartNameEditingIfProjectWindowExists(EntityId.None, CreateFieldAction.For(shape), $"{DEFAULT_NAME}.prefab", EditorGUIUtility.FindTexture("Prefab Icon"), null);
        }
    }
}
