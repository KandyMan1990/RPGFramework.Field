using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Export's checks of who is drawn in front in a 2D field. All but a script's order are warnings, as each may be what is
    /// meant: a field seen from the side is not sorted by height, and a fence of posts is better without a group.
    /// </summary>
    internal static class FieldDrawingCheck
    {
        /// <summary>What the project's fields would be drawn wrongly for, where they are seen from above.</summary>
        internal static string[] Warnings(IReadOnlyList<FieldDefinitionAuthoring> fields)
        {
            List<string> warnings = new List<string>();

            for (int i = 0; i < fields.Count; i++)
            {
                if (Is2D(fields[i].Prefab))
                {
                    WarnOfBodies(fields[i].Prefab, warnings);
                    WarnOfDecks(fields[i].Prefab, warnings);
                }
            }

            if (Has2DField(fields) && TryDescribeUnsorted(HeightSorting.FindUnsorted(), out string unsorted))
            {
                warnings.Add(unsorted);
            }

            return warnings.ToArray();
        }

        internal static bool Has2DField(IReadOnlyList<FieldDefinitionAuthoring> fields)
        {
            for (int i = 0; i < fields.Count; i++)
            {
                if (Is2D(fields[i].Prefab))
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool TryDescribeUnsorted(Object[] renderers, out string description)
        {
            description = string.Empty;

            if (renderers.Length == 0)
            {
                return false;
            }

            string[] names = new string[renderers.Length];

            for (int i = 0; i < names.Length; i++)
            {
                names[i] = $"'{renderers[i].name}'";
            }

            description = $"{string.Join(" and ", names)} does not sort by height on the screen, so where two characters overlap in a 2D field, whichever was switched on last is in front. Press Sort By Height in the Fields tab of the Game Data window, which sets its Transparency Sort Mode to Custom Axis, up the screen. A game seen from the side can leave it";

            return true;
        }

        internal static void WarnOfBodies(GameObject prefab, List<string> warnings)
        {
            FieldEntity[] bodies    = prefab.GetComponentsInChildren<FieldEntity>(true);
            bool          hasBridge = prefab.GetComponentInChildren<FieldBridge>(true) != null;

            for (int i = 0; i < bodies.Length; i++)
            {
                if (HasGroup(bodies[i]))
                {
                    continue;
                }

                int sprites = bodies[i].GetComponentsInChildren<SpriteRenderer>(true).Length;

                if (hasBridge && sprites > 0 && bodies[i].GetComponent<Rigidbody2D>() != null)
                {
                    warnings.Add($"{prefab.name} / '{bodies[i].name}' has no {nameof(SortingGroup)}, so it could not be drawn behind a bridge it goes under. Add one to '{bodies[i].name}' itself");
                }
                else if (sprites > 1)
                {
                    warnings.Add($"{prefab.name} / '{bodies[i].name}' has several sprites and no {nameof(SortingGroup)}, so each is sorted by itself and another character's can come between them. Add one to '{bodies[i].name}' itself, not to the sprites' own object, which a hop moves");
                }
            }
        }

        /// <summary>
        /// Whoever is under a bridge is drawn just behind its deck, so what they walk on has to be behind them still, and
        /// whoever is on it in front of it.
        /// </summary>
        internal static void WarnOfDecks(GameObject prefab, List<string> warnings)
        {
            FieldBridge[]     bridges  = prefab.GetComponentsInChildren<FieldBridge>(true);
            TilemapRenderer[] tilemaps = prefab.GetComponentsInChildren<TilemapRenderer>(true);

            for (int i = 0; i < bridges.Length; i++)
            {
                FieldBridge bridge = bridges[i];

                if (bridge.Deck == null || !bridge.Deck.TryGetComponent(out TilemapRenderer deck))
                {
                    continue;
                }

                if (deck.sortingOrder >= FieldDrawOrders.CHARACTERS)
                {
                    warnings.Add($"{prefab.name} / '{bridge.name}' has a deck drawn at order {deck.sortingOrder}, in front of whoever walks on it. Set its Order in Layer to {FieldDrawOrders.BRIDGE_DECK}");
                }

                for (int j = 0; j < tilemaps.Length; j++)
                {
                    TilemapRenderer ground = tilemaps[j];

                    if (HidesWhoIsUnder(deck, ground))
                    {
                        warnings.Add($"{prefab.name} / '{ground.name}' is drawn at order {ground.sortingOrder}, in front of whoever is under '{bridge.name}', who is drawn at {deck.sortingOrder - 1}. Set its Order in Layer to {FieldDrawOrders.GROUND}");
                    }
                }
            }
        }

        // What is at the characters' own order or in front of it is meant to cover them.
        private static bool HidesWhoIsUnder(TilemapRenderer deck, TilemapRenderer ground)
        {
            return ground.GetComponentInParent<FieldBridge>(true) == null
                && ground.sortingOrder >= deck.sortingOrder - 1
                && ground.sortingOrder < FieldDrawOrders.CHARACTERS;
        }

        /// <summary>A script's draw order, on a 2D body with nothing to give it to.</summary>
        internal static void ValidateDrawOrders(FieldDimension dimension, FieldEntity body, string scriptDescription, string[] lines, List<string> problems)
        {
            if (dimension != FieldDimension.TwoD || body == null || HasGroup(body))
            {
                return;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string name = FieldScriptLine.Split(lines[i])[0];

                if (FieldOpCodeCatalogue.Project.TryGet(name, out FieldOpCodeInfo opCode) && opCode.OpCode == FieldScriptOpCode.SetEntityDrawOrder)
                {
                    problems.Add($"{scriptDescription} uses {name}, but the entity's body has no {nameof(SortingGroup)} to be drawn as one thing by. Add one to '{body.name}'");
                }
            }
        }

        private static bool Is2D(GameObject prefab)
        {
            FieldEntities field = prefab != null ? prefab.GetComponent<FieldEntities>() : null;

            return field != null && field.Dimension == FieldDimension.TwoD;
        }

        private static bool HasGroup(FieldEntity body) => body.TryGetComponent(out SortingGroup _);
    }
}
