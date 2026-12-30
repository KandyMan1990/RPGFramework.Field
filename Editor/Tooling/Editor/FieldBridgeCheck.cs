using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Export's checks of a 2D field's levels: that each bridge has a deck above the ground with its ends on it, and that
    /// nobody is put at a depth where there is nothing to stand on.
    /// </summary>
    internal static class FieldBridgeCheck
    {
        // Those that put an entity at a point, whose depth says which level. A walk finds its own.
        private static readonly FieldScriptOpCode[] m_PutsAtAPoint =
        {
            FieldScriptOpCode.SetEntityPosition,
            FieldScriptOpCode.JumpEntityAndWait
        };

        internal static void Validate(GameObject prefab, FieldEntities fieldEntities, List<string> problems)
        {
            FieldBridge[] bridges = prefab.GetComponentsInChildren<FieldBridge>(true);

            if (fieldEntities.Dimension == FieldDimension.ThreeD)
            {
                if (bridges.Length > 0)
                {
                    problems.Add($"{prefab.name} has a {nameof(FieldBridge)} on '{bridges[0].name}', but only a 2D field needs one: a 3D field's bridge is over its ground by its real height. Remove it, or set the field to 2D on its {nameof(FieldEntities)}");
                }

                return;
            }

            if (bridges.Length == 0)
            {
                ValidateOpened(prefab, prefab.name, fieldEntities, problems);
                return;
            }

            // A tilemap knows where its tiles are only once the prefab is opened.
            GameObject field = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));

            try
            {
                ValidateOpened(field, prefab.name, fieldEntities, problems);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(field);
            }
        }

        internal static void ValidateOpened(GameObject field, string fieldName, FieldEntities fieldEntities, List<string> problems)
        {
            FieldBridge[]   bridges  = field.GetComponentsInChildren<FieldBridge>(true);
            WalkableTilemap walkable = field.GetComponentInChildren<WalkableTilemap>(true);
            Tilemap         ground   = walkable != null ? walkable.GetComponent<Tilemap>() : null;
            bool            isWhole  = true;

            for (int i = 0; i < bridges.Length; i++)
            {
                isWhole &= ValidateBridge(bridges[i], ground, $"{fieldName} / bridge '{bridges[i].name}'", problems);
            }

            if (!isWhole)
            {
                return;
            }

            ValidateEveryone(field, fieldName, bridges, problems);
            ValidateScripts(fieldName, fieldEntities, bridges, problems);
        }

        /// <summary>Whether any of the bridges has a deck over or under a point.</summary>
        internal static bool HasDeckAt(FieldBridge[] bridges, Vector3 point)
        {
            for (int i = 0; i < bridges.Length; i++)
            {
                if (bridges[i].Deck != null && bridges[i].HasDeckAt(point))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ValidateBridge(FieldBridge bridge, Tilemap ground, string bridgeName, List<string> problems)
        {
            if (bridge.Deck == null)
            {
                problems.Add($"{bridgeName} has no deck. Give its {nameof(FieldBridge)} the tilemap that is walked on");
                return false;
            }

            if (bridge.Depth >= FieldBridges.GROUND || FieldBridges.IsSameLevel(bridge.Depth, FieldBridges.GROUND))
            {
                problems.Add($"{bridgeName} is at depth {Depth(bridge.Depth)}, no nearer the camera than the ground, so whoever is under it would be on it too. Set its Z to {Depth(FieldBridgeBuilder.DEPTH)}");
                return false;
            }

            BoxCollider2D[] ends = bridge.Ends;

            for (int i = 0; i < ends.Length; i++)
            {
                if (!bridge.HasDeckAt(ends[i].transform.TransformPoint(ends[i].offset)))
                {
                    problems.Add($"{bridgeName} has an end, '{ends[i].name}', with no tile of its deck under it, so whoever steps into it would have nothing to stand on. Move it onto the deck's first or last tile, or paint one there");
                }
            }

            ValidateAlignment(bridge, ground, bridgeName, problems);

            return true;
        }

        /// <summary>On a tile field a step ends on a tile's centre, so the deck's have to be the ground's.</summary>
        private static void ValidateAlignment(FieldBridge bridge, Tilemap ground, string bridgeName, List<string> problems)
        {
            if (ground == null)
            {
                return;
            }

            Vector3 centre = bridge.Deck.GetCellCenterWorld(Vector3Int.zero);
            centre.z = ground.transform.position.z;

            if (((Vector2)(ground.GetCellCenterWorld(ground.WorldToCell(centre)) - centre)).sqrMagnitude > 0.0001f)
            {
                problems.Add($"{bridgeName} has a deck whose tiles are not in line with those of '{ground.name}', which everyone steps along. Move the bridge by whole tiles, under the same Grid");
            }
        }

        private static void ValidateEveryone(GameObject field, string fieldName, FieldBridge[] bridges, List<string> problems)
        {
            SpawnPoint[] spawnPoints = field.GetComponentsInChildren<SpawnPoint>(true);

            for (int i = 0; i < spawnPoints.Length; i++)
            {
                ValidateStanding(bridges, spawnPoints[i].transform.position, $"{fieldName} / spawn point '{spawnPoints[i].name}'", problems);
            }

            FieldEntity[] bodies = field.GetComponentsInChildren<FieldEntity>(true);

            for (int i = 0; i < bodies.Length; i++)
            {
                FieldEntity body     = bodies[i];
                Vector3     position = body.transform.position;

                // A character is a body that moves itself, which is what has a rigidbody. An area's own place may be beside the deck.
                if (body.GetComponent<Rigidbody2D>() != null)
                {
                    ValidateStanding(bridges, position, $"{fieldName} / '{body.name}'", problems);
                }
                else if (!IsOnALevel(bridges, position.z))
                {
                    problems.Add($"{fieldName} / '{body.name}' is at depth {Depth(position.z)}, where nobody ever is. Set its Z to 0, the ground's, or put it under the bridge it belongs to");
                }
            }
        }

        private static void ValidateScripts(string fieldName, FieldEntities fieldEntities, FieldBridge[] bridges, List<string> problems)
        {
            List<FieldEntityRecord> records = fieldEntities.Entities;

            for (int i = 0; i < records.Count; i++)
            {
                FieldEntityRecord record = records[i];

                for (int j = 0; j < record.Scripts.Count; j++)
                {
                    FieldScriptRecord script = record.Scripts[j];

                    ValidatePoints(bridges, $"{fieldName} / '{record.Name}' script [{j}] ({script.Type})", (script.Text ?? string.Empty).Split('\n'), problems);
                }
            }
        }

        /// <summary>A point a script puts somebody at; one worked out while playing is only known then.</summary>
        internal static void ValidatePoints(FieldBridge[] bridges, string scriptDescription, string[] lines, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                bool isLadder = opCode.OpCode == FieldScriptOpCode.ClimbLadderAndWait;
                int  first    = isLadder ? FieldDatabase.LADDER_FINISH_PART : 1;

                if ((isLadder || Array.IndexOf(m_PutsAtAPoint, opCode.OpCode) >= 0) && FieldDatabase.TryParsePoint(parts, first, out Vector3 point))
                {
                    ValidateStanding(bridges, point, $"{scriptDescription} uses {parts[0]}, whose point", problems);
                }
            }
        }

        private static void ValidateStanding(FieldBridge[] bridges, Vector3 position, string name, List<string> problems)
        {
            if (FieldBridges.IsSameLevel(position.z, FieldBridges.GROUND))
            {
                return;
            }

            for (int i = 0; i < bridges.Length; i++)
            {
                if (FieldBridges.IsSameLevel(position.z, bridges[i].Depth) && bridges[i].HasDeckAt(position))
                {
                    return;
                }
            }

            problems.Add($"{name} is at depth {Depth(position.z)}, where there is nothing to stand on: in a 2D field the ground is at 0, and only a bridge with its deck there is nearer the camera. Set its Z to 0, or move it onto the bridge");
        }

        private static bool IsOnALevel(FieldBridge[] bridges, float depth)
        {
            for (int i = 0; i < bridges.Length; i++)
            {
                if (FieldBridges.IsSameLevel(depth, bridges[i].Depth))
                {
                    return true;
                }
            }

            return FieldBridges.IsSameLevel(depth, FieldBridges.GROUND);
        }

        private static string Depth(float depth) => depth.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
