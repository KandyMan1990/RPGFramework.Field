using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// A 2D field's scenery, made ready to be drawn in front of whoever stands behind it and behind whoever stands in front:
    /// the tilemaps a new field starts with, and the GameObject menu's Scenery items, for a field that exists already.
    /// </summary>
    internal static class FieldSceneryBuilder
    {
        private const string MENU          = "GameObject/RPG Framework/Field/Scenery/";
        private const int    MENU_PRIORITY = 10;

        // A trunk's or a table's footprint, as a character's is, its lower edge at the foot the sprite is sorted by.
        private static readonly Vector2 m_PropFootprint     = new Vector2(1f, 0.5f);
        private static readonly Vector2 m_BuildingFootprint = new Vector2(3f, 1f);

        internal static Tilemap BuildTilemap(string name, GameObject grid, int order)
        {
            GameObject tilemapObject = new GameObject(name);
            tilemapObject.transform.SetParent(grid.transform, false);

            Tilemap tilemap = tilemapObject.AddComponent<Tilemap>();
            tilemapObject.AddComponent<TilemapRenderer>().sortingOrder = order;

            return tilemap;
        }

        /// <summary>Each tile is sorted by its own cell, so a tall one hides whoever is behind it.</summary>
        internal static Tilemap BuildProps(GameObject grid)
        {
            Tilemap props = BuildTilemap("Props", grid, FieldDrawOrders.CHARACTERS);
            props.GetComponent<TilemapRenderer>().mode = TilemapRenderer.Mode.Individual;

            return props;
        }

        internal static Tilemap BuildAbove(GameObject grid)
        {
            return BuildTilemap("Above", grid, FieldDrawOrders.ABOVE);
        }

        /// <summary>A sprite sorted by its foot, where its pivot goes, with a collider round it.</summary>
        internal static GameObject BuildProp(GameObject parent)
        {
            GameObject prop = new GameObject("Prop");
            prop.transform.SetParent(parent.transform, false);

            prop.AddComponent<SpriteRenderer>().spriteSortPoint = SpriteSortPoint.Pivot;

            AddFootprint(prop, m_PropFootprint);

            return prop;
        }

        /// <summary>
        /// A tilemap drawn as one thing, sorted by where its own object is: the building's foot, with its tiles painted from
        /// there up. Its collider is a box to shape, as one following its tiles would close off what is behind its roof.
        /// </summary>
        internal static GameObject BuildBuilding(GameObject grid)
        {
            GameObject building = BuildTilemap("Building", grid, FieldDrawOrders.CHARACTERS).gameObject;
            building.AddComponent<SortingGroup>();

            AddFootprint(building, m_BuildingFootprint);

            return building;
        }

        /// <summary>The field's own grid, so what is painted lines up with its ground, or a new one where it has none.</summary>
        internal static GameObject GridOf(FieldEntities field)
        {
            Grid grid = field.GetComponentInChildren<Grid>(true);

            if (grid != null)
            {
                return grid.gameObject;
            }

            GameObject gridObject = new GameObject("Grid", typeof(Grid));
            gridObject.transform.SetParent(field.transform, false);

            Undo.RegisterCreatedObjectUndo(gridObject, "Create Grid");

            return gridObject;
        }

        private static void AddFootprint(GameObject scenery, Vector2 size)
        {
            BoxCollider2D footprint = scenery.AddComponent<BoxCollider2D>();
            footprint.size   = size;
            footprint.offset = new Vector2(0f, size.y / 2f);
        }

        [MenuItem(MENU + "Prop", false, MENU_PRIORITY)]
        private static void CreateProp(MenuCommand command)
        {
            GameObject    context = command.context as GameObject;
            FieldEntities field   = FieldEntityBodyBuilder.FindField(context);

            FieldEntityBodyBuilder.Place(BuildProp(field.gameObject), context, field, "Create Prop");
        }

        [MenuItem(MENU + "Building", false, MENU_PRIORITY)]
        private static void CreateBuilding(MenuCommand command)
        {
            PlaceOnGrid(command, BuildBuilding, "Create Building");
        }

        [MenuItem(MENU + "Props Tilemap", false, MENU_PRIORITY)]
        private static void CreateProps(MenuCommand command)
        {
            PlaceOnGrid(command, grid => BuildProps(grid).gameObject, "Create Props Tilemap");
        }

        [MenuItem(MENU + "Above Tilemap", false, MENU_PRIORITY)]
        private static void CreateAbove(MenuCommand command)
        {
            PlaceOnGrid(command, grid => BuildAbove(grid).gameObject, "Create Above Tilemap");
        }

        /// <summary>A 3D field's scenery is sorted by its real depth.</summary>
        [MenuItem(MENU + "Prop",          true)]
        [MenuItem(MENU + "Building",      true)]
        [MenuItem(MENU + "Props Tilemap", true)]
        [MenuItem(MENU + "Above Tilemap", true)]
        private static bool IsIn2DField()
        {
            return FieldEntityBodyBuilder.IsIn2DField();
        }

        private static void PlaceOnGrid(MenuCommand command, System.Func<GameObject, GameObject> build, string undoName)
        {
            FieldEntities field = FieldEntityBodyBuilder.FindField(command.context as GameObject);
            GameObject    grid  = GridOf(field);

            FieldEntityBodyBuilder.Place(build(grid), grid, field, undoName);
        }
    }
}
