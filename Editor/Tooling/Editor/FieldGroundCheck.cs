using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Export's checks of a 3D field's ground, baked as the field is now: that it is one, that it holds only what never
    /// moves, and that everyone starts on it and is walked to somewhere on it.
    /// </summary>
    internal static class FieldGroundCheck
    {
        // The moves held to the ground: a slide leaves it, and a jump and a ladder end where they say.
        private static readonly FieldScriptOpCode[] m_WalksToAPoint =
        {
            FieldScriptOpCode.MoveEntityAndWait,
            FieldScriptOpCode.MoveEntity,
            FieldScriptOpCode.GlideEntityAndWait,
            FieldScriptOpCode.GlideEntity
        };

        internal static void Validate(GameObject prefab, FieldEntities fieldEntities, WalkableSurfaceBakers bakers, List<string> problems)
        {
            if (prefab.GetComponentsInChildren<IWalkableSurface>(true).Length == 0)
            {
                return;
            }

            // What is baked, and where everything stands, is known only once the prefab is opened.
            GameObject field = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));

            try
            {
                ValidateOpened(field, prefab.name, fieldEntities, bakers, problems);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(field);
            }
        }

        internal static void ValidateOpened(GameObject field, string fieldName, FieldEntities fieldEntities, WalkableSurfaceBakers bakers, List<string> problems)
        {
            // One switched off is not used in play either.
            IWalkableSurface[] surfaces = field.GetComponentsInChildren<IWalkableSurface>();

            if (surfaces.Length == 0)
            {
                return;
            }

            Component ground = (Component)surfaces[0];

            if (fieldEntities.Dimension != FieldDimension.ThreeD)
            {
                problems.Add($"{fieldName} has a walkable surface on '{ground.name}', but only a 3D field has one. Remove it, or set the field to 3D on its {nameof(FieldEntities)}");
                return;
            }

            if (surfaces.Length > 1)
            {
                problems.Add($"{fieldName} has a walkable surface on '{ground.name}' and on '{((Component)surfaces[1]).name}', but a field is walked on one. Keep one, with all the ground under it");
                return;
            }

            ValidateHeld<FieldEntity>(ground, fieldName, "an entity's body", problems);
            ValidateHeld<FieldBlocker>(ground, fieldName, "a blocker", problems);

            IWalkableSurfaceBaker baker = bakers.Of(surfaces[0]);

            if (baker == null)
            {
                return;
            }

            using IBakedSurface baked = baker.Bake(surfaces[0]);

            if (baked == null)
            {
                problems.Add($"{fieldName} has a walkable surface on '{ground.name}' that bakes to nothing, so nobody could walk. Put the field's floor under it, with colliders");
                return;
            }

            FieldGround fieldGround = new FieldGround(baked, ground.transform);

            ValidatePlaces(fieldGround, field, fieldName, problems);
            ValidateScripts(fieldGround, fieldName, fieldEntities.Entities, problems);
        }

        // Baked into the ground, it would leave its shape there once it moved or opened.
        private static void ValidateHeld<T>(Component ground, string fieldName, string what, List<string> problems) where T : Component
        {
            T[] held = ground.GetComponentsInChildren<T>(true);

            for (int i = 0; i < held.Length; i++)
            {
                problems.Add($"{fieldName} / '{held[i].name}' is {what} under '{ground.name}', whose colliders are baked into the ground and stop nobody. Move it out, under the field's root");
            }
        }

        private static void ValidatePlaces(FieldGround ground, GameObject field, string fieldName, List<string> problems)
        {
            SpawnPoint[] spawnPoints = field.GetComponentsInChildren<SpawnPoint>(true);

            for (int i = 0; i < spawnPoints.Length; i++)
            {
                ValidatePlace(ground, spawnPoints[i].transform.position, $"{fieldName} / spawn point '{spawnPoints[i].name}'", problems);
            }

            FieldEntity[] bodies = field.GetComponentsInChildren<FieldEntity>(true);

            for (int i = 0; i < bodies.Length; i++)
            {
                // A character is a body that moves itself, which is what has a rigidbody.
                if (bodies[i].GetComponent<Rigidbody>() != null)
                {
                    ValidatePlace(ground, bodies[i].transform.position, $"{fieldName} / '{bodies[i].name}'", problems);
                }
            }
        }

        private static void ValidatePlace(FieldGround ground, Vector3 position, string name, List<string> problems)
        {
            if (!ground.TryFindNearest(position, out Vector3 nearest))
            {
                problems.Add($"{name} stands nowhere near the field's ground. Move it onto it");
            }
            else if (!FieldGround.IsOn(position, nearest))
            {
                problems.Add($"{name} stands off the field's ground, at {PointText(position)}. Move it to {PointText(nearest)}, or bake the ground wider there");
            }
        }

        private static void ValidateScripts(FieldGround ground, string fieldName, List<FieldEntityRecord> records, List<string> problems)
        {
            for (int i = 0; i < records.Count; i++)
            {
                for (int j = 0; j < records[i].Scripts.Count; j++)
                {
                    FieldScriptRecord script = records[i].Scripts[j];

                    ValidateWalks(ground, $"{fieldName} / '{records[i].Name}' script [{j}] ({script.Type})", (script.Text ?? string.Empty).Split('\n'), problems);
                }
            }
        }

        /// <summary>
        /// A walk goes to the ground nearest its point, so one written past an edge would end somewhere its author did not
        /// say. Its height alone is let off, as the walk ignores it, and so is a point worked out while playing.
        /// </summary>
        private static void ValidateWalks(FieldGround ground, string scriptDescription, string[] lines, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode)
                 || Array.IndexOf(m_WalksToAPoint, opCode.OpCode) < 0
                 || !FieldDatabase.TryParsePoint(parts, 1, out Vector3 point))
                {
                    continue;
                }

                if (!ground.TryFindNearest(point, out Vector3 nearest))
                {
                    problems.Add($"{scriptDescription} uses {parts[0]} to {PointText(point)}, nowhere near the field's ground. Send the entity to somewhere on it");
                }
                else if (!FieldGround.IsOn(new Vector3(point.x, nearest.y, point.z), nearest))
                {
                    problems.Add($"{scriptDescription} uses {parts[0]} to {PointText(point)}, off the field's ground, so the entity would stop at its edge. Use {PointText(nearest)}");
                }
            }
        }

        // As a script writes a point, to a hundredth, well within what counts as on the ground.
        private static string PointText(Vector3 point)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0.##} {1:0.##} {2:0.##}", point.x, point.y, point.z);
        }
    }
}
