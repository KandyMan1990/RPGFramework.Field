using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The GameObject menu's Bridge, for a 2D field: its deck and railings to paint, at their depth and in their order, and an
    /// end to move onto each bank.
    /// </summary>
    internal static class FieldBridgeBuilder
    {
        internal const float DEPTH = -1f;

        private const string MENU          = "GameObject/RPG Framework/Field/Bridge";
        private const int    MENU_PRIORITY = 10;

        // Either side of a deck four tiles long, to be moved as it is painted.
        private static readonly Vector3 m_FirstEnd = new Vector3(-1.5f, 0.5f, 0f);
        private static readonly Vector3 m_LastEnd  = new Vector3(1.5f,  0.5f, 0f);

        internal static FieldBridge Build(GameObject grid, bool walkedByTile)
        {
            GameObject bridgeObject = new GameObject("Bridge");
            bridgeObject.transform.SetParent(grid.transform, false);
            bridgeObject.transform.localPosition = new Vector3(0f, 0f, DEPTH);

            Tilemap deck  = FieldSceneryBuilder.BuildTilemap("Deck", bridgeObject, FieldDrawOrders.BRIDGE_DECK);
            Tilemap walls = FieldSceneryBuilder.BuildTilemap("Walls", bridgeObject, FieldDrawOrders.CHARACTERS);

            // Each railing is sorted by its own foot, so the near one hides the feet of whoever is behind it.
            walls.GetComponent<TilemapRenderer>().mode = TilemapRenderer.Mode.Individual;

            // On tiles a bridge is left only from its ends, so there its railings are only drawn.
            if (!walkedByTile)
            {
                walls.gameObject.AddComponent<TilemapCollider2D>();
            }

            FieldBridge bridge = bridgeObject.AddComponent<FieldBridge>();
            bridge.SetDeck(deck);

            BuildEnd(bridgeObject, m_FirstEnd);
            BuildEnd(bridgeObject, m_LastEnd);

            return bridge;
        }

        private static void BuildEnd(GameObject bridge, Vector3 position)
        {
            GameObject end = new GameObject("End");
            end.transform.SetParent(bridge.transform, false);
            end.transform.localPosition = position;

            BoxCollider2D box = end.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size      = Vector2.one;
        }

        [MenuItem(MENU, false, MENU_PRIORITY)]
        private static void Create(MenuCommand command)
        {
            FieldEntities field  = FieldEntityBodyBuilder.FindField(command.context as GameObject);
            GameObject    grid   = FieldSceneryBuilder.GridOf(field);
            FieldBridge   bridge = Build(grid, field.GetComponentInChildren<WalkableTilemap>(true) != null);

            FieldEntityBodyBuilder.Place(bridge.gameObject, grid, field, "Create Bridge");

            // Placing it aligns it with the grid, and its depth is what makes it a bridge.
            bridge.transform.localPosition = new Vector3(0f, 0f, DEPTH);
        }

        /// <summary>A 3D field's bridge is over its ground by its real height.</summary>
        [MenuItem(MENU, true)]
        private static bool IsIn2DField()
        {
            return FieldEntityBodyBuilder.IsIn2DField();
        }
    }
}
