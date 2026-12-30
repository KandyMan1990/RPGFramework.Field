using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The GameObject menu's Background Layer and Foreground Layer, for a 2D field: a sprite to be given its picture, behind
    /// the ground or in front of everyone, and how it moves.
    /// </summary>
    internal static class FieldLayerBuilder
    {
        private const string BACKGROUND    = "GameObject/RPG Framework/Field/Background Layer";
        private const string FOREGROUND    = "GameObject/RPG Framework/Field/Foreground Layer";
        private const int    MENU_PRIORITY = 10;

        internal static FieldLayer Build(string name, FieldEntities field, int order)
        {
            byte id = FieldLayer.NextId(field.transform);

            GameObject layerObject = new GameObject(name);
            layerObject.transform.SetParent(field.transform, false);
            layerObject.AddComponent<SpriteRenderer>().sortingOrder = order;

            FieldLayer layer = layerObject.AddComponent<FieldLayer>();
            layer.SetId(id);

            return layer;
        }

        [MenuItem(BACKGROUND, false, MENU_PRIORITY)]
        private static void CreateBackground(MenuCommand command)
        {
            Create(command, "Background Layer", FieldDrawOrders.BACKGROUND_LAYER);
        }

        [MenuItem(FOREGROUND, false, MENU_PRIORITY)]
        private static void CreateForeground(MenuCommand command)
        {
            Create(command, "Foreground Layer", FieldDrawOrders.FOREGROUND_LAYER);
        }

        private static void Create(MenuCommand command, string name, int order)
        {
            GameObject    context = command.context as GameObject;
            FieldEntities field   = FieldEntityBodyBuilder.FindField(context);
            FieldLayer    layer   = Build(name, field, order);

            FieldEntityBodyBuilder.Place(layer.gameObject, context, field, $"Create {name}");
        }

        /// <summary>A 3D field's camera gives its distances for nothing.</summary>
        [MenuItem(BACKGROUND, true)]
        [MenuItem(FOREGROUND, true)]
        private static bool IsIn2DField()
        {
            return FieldEntityBodyBuilder.IsIn2DField();
        }
    }
}
