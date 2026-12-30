using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Export's checks of a field's layers: that it is a 2D field's, that a script can name each, and that one that repeats
    /// has something Unity can repeat.
    /// </summary>
    internal static class FieldLayerCheck
    {
        internal static void Validate(GameObject field, FieldDimension dimension, HashSet<int> layerIds, List<string> problems)
        {
            FieldLayer[] layers = field.GetComponentsInChildren<FieldLayer>(true);

            for (int i = 0; i < layers.Length; i++)
            {
                ValidateLayer(layers[i], dimension, $"{field.name} / layer '{layers[i].name}' ({layers[i].Id})", layerIds, problems);
            }
        }

        private static void ValidateLayer(FieldLayer layer, FieldDimension dimension, string layerName, HashSet<int> layerIds, List<string> problems)
        {
            if (dimension == FieldDimension.ThreeD)
            {
                problems.Add($"{layerName} is in a 3D field, where only a 2D field's camera is followed. Put what is far away far from the camera instead, or set the field to 2D on its {nameof(FieldEntities)}");
                return;
            }

            if (!layerIds.Add(layer.Id))
            {
                problems.Add($"{layerName} reuses id [{layer.Id}], which another layer in this field already has");
            }

            if (!layer.Repeats)
            {
                return;
            }

            if (!layer.TryGetComponent(out SpriteRenderer renderer) || renderer.sprite == null)
            {
                problems.Add($"{layerName} repeats, but only a sprite does. Give '{layer.name}' itself a Sprite Renderer with a sprite, or untick both of its Repeats");
                return;
            }

            if (!IsFullRect(renderer.sprite))
            {
                problems.Add($"{layerName} repeats a sprite whose mesh follows its outline, which Unity does not repeat cleanly. Set Mesh Type to Full Rect on '{renderer.sprite.texture.name}'");
            }
        }

        // One made by something else than the texture importer is taken as it is.
        private static bool IsFullRect(Sprite sprite)
        {
            TextureImporter importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite)) as TextureImporter;

            if (importer == null)
            {
                return true;
            }

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            return settings.spriteMeshType == SpriteMeshType.FullRect;
        }
    }
}
