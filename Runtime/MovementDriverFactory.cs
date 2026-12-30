using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field
{
    internal static class MovementDriverFactory
    {
        /// <summary>
        /// A 2D tile field moves every body a tile at a time on its <paramref name="walkableTilemap" />, a rigidbody kept
        /// for its triggers; any other field moves a body by what it has: a 3D rigidbody, a 2D one, or a plain transform. A
        /// 3D rigidbody is held to the field's <paramref name="ground" />, where it has one, and any 2D body goes over and
        /// under its <paramref name="bridges" />, null where it has none.
        /// </summary>
        internal static IMovementDriver Create(GameObject gameObject, float speed, IReadOnlyList<FieldBlocker> blockers, FieldDimension dimension, Tilemap walkableTilemap, FieldGround ground, FieldBridges bridges)
        {
            if (walkableTilemap != null)
            {
                TilemapMovementDriver tilemapMovementDriver = gameObject.AddComponent<TilemapMovementDriver>();
                tilemapMovementDriver.Init(gameObject.transform, walkableTilemap, blockers, bridges, speed);

                return tilemapMovementDriver;
            }

            if (gameObject.TryGetComponent(out Rigidbody rb))
            {
                Rigidbody3DMovementDriver rigidbody3DMovementDriver = gameObject.AddComponent<Rigidbody3DMovementDriver>();
                rigidbody3DMovementDriver.Init(rb, speed, ground);

                return rigidbody3DMovementDriver;
            }

            if (gameObject.TryGetComponent(out Rigidbody2D rb2d))
            {
                Rigidbody2DMovementDriver rigidbody2DMovementDriver = gameObject.AddComponent<Rigidbody2DMovementDriver>();
                rigidbody2DMovementDriver.Init(rb2d, speed, bridges);

                return rigidbody2DMovementDriver;
            }

            TransformMovementDriver transformMovementDriver = gameObject.AddComponent<TransformMovementDriver>();
            transformMovementDriver.Init(gameObject.transform, speed, dimension, bridges);

            return transformMovementDriver;
        }
    }
}
