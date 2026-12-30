using System;
using System.Collections.Generic;
using RPGFramework.Field.Editor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>
    /// A 2D field with a path running up it between two cliffs, two tiles wide, and a bridge over the path from one bank to
    /// the other, a tile deep. The deck is the six tiles from -3 to 2 along the row at 0, its first and last on the banks
    /// with an end on each. Walked freely the cliffs and the railings are walls; on tiles the cliffs have no tile.
    /// </summary>
    internal sealed class BridgeField
    {
        internal const float GROUND = 0f;
        internal const float DECK   = -1f;

        internal static readonly Vector3 LeftBank    = new Vector3(-4.5f, 0.5f, GROUND);
        internal static readonly Vector3 RightBank   = new Vector3(4.5f,  0.5f, GROUND);
        internal static readonly Vector3 LeftEnd     = new Vector3(-2.5f, 0.5f, DECK);
        internal static readonly Vector3 OnTheDeck   = new Vector3(0.5f,  0.5f, DECK);
        internal static readonly Vector3 UnderIt     = new Vector3(0.5f,  0.5f, GROUND);
        internal static readonly Vector3 BelowOnPath = new Vector3(0.5f,  -3.5f, GROUND);
        internal static readonly Vector3 AboveOnPath = new Vector3(0.5f,  3.5f, GROUND);

        private const float FRAME = 1f / 60f;

        private static readonly Vector2 m_Feet = new Vector2(0.6f, 0.4f);

        private readonly List<Object> m_Made;
        private readonly Tilemap      m_Ground;
        private readonly Tile         m_Tile;

        internal BridgeField(bool onTiles)
        {
            m_Made = new List<Object>();
            m_Tile = ScriptableObject.CreateInstance<Tile>();
            m_Made.Add(m_Tile);

            GameObject grid = Make("Grid");
            grid.AddComponent<Grid>();

            Bridge = FieldBridgeBuilder.Build(grid, onTiles);

            for (int x = -3; x <= 2; x++)
            {
                Bridge.Deck.SetTile(new Vector3Int(x, 0, 0), m_Tile);
            }

            BoxCollider2D[] ends = Bridge.Ends;
            ends[0].transform.localPosition = new Vector3(-2.5f, 0.5f, 0f);
            ends[1].transform.localPosition = new Vector3(2.5f,  0.5f, 0f);

            if (onTiles)
            {
                m_Ground = MakeGround(grid);
            }
            else
            {
                AddWall("Cliff",   new Vector3(-1.5f, 0f,    GROUND), new Vector2(1f, 20f));
                AddWall("Cliff",   new Vector3(1.5f,  0f,    GROUND), new Vector2(1f, 20f));
                AddWall("Railing", new Vector3(0f,    -0.1f, DECK),   new Vector2(4f, 0.2f));
                AddWall("Railing", new Vector3(0f,    1.1f,  DECK),   new Vector2(4f, 0.2f));
            }

            Bridges = new FieldBridges(new[] { Bridge });
        }

        internal FieldBridge  Bridge  { get; }
        internal FieldBridges Bridges { get; }
        internal Tilemap      Ground  => m_Ground;

        /// <summary>A character of the field at a place, and the driver the field would give it.</summary>
        internal Transform Add(Vector3 position, out IMovementDriver driver)
        {
            GameObject character = Make("Character");
            character.transform.position = position;
            character.AddComponent<FieldEntity>();
            character.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            character.AddComponent<BoxCollider2D>().size   = m_Feet;

            driver = MovementDriverFactory.Create(character, 2f, Array.Empty<FieldBlocker>(), FieldDimension.TwoD, m_Ground, null, Bridges);

            Physics2D.SyncTransforms();

            return character.transform;
        }

        internal Transform Add(Vector3 position)
        {
            return Add(position, out _);
        }

        internal FieldSightLine SightLine()
        {
            Physics2D.SyncTransforms();

            return new FieldSightLine(FieldDimension.TwoD, m_Ground, null, Bridges, Array.Empty<FieldBlocker>(), Vector3.back);
        }

        /// <summary>Holds a direction for some seconds, a frame at a time, and gives every depth the character was at.</summary>
        internal static float[] Walk(Transform character, IMovementDriver driver, Vector3 direction, float seconds)
        {
            float[] depths = new float[Mathf.RoundToInt(seconds / FRAME)];

            for (int i = 0; i < depths.Length; i++)
            {
                driver.SetMoveInput(direction);
                driver.Tick(FRAME);
                Physics2D.SyncTransforms();

                depths[i] = character.position.z;
            }

            driver.SetMoveInput(Vector3.zero);

            // A tile's step begun is finished.
            for (int i = 0; i < 60; i++)
            {
                driver.Tick(FRAME);
            }

            return depths;
        }

        /// <summary>Ticks a frame at a time while a scripted move lasts, for no longer than ten seconds.</summary>
        internal static void WalkToTarget(IMovementDriver driver)
        {
            for (int i = 0; i < 600 && driver.IsMovingToTarget; i++)
            {
                driver.Tick(FRAME);
                Physics2D.SyncTransforms();
            }
        }

        internal void Destroy()
        {
            for (int i = m_Made.Count - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(m_Made[i]);
            }
        }

        private Tilemap MakeGround(GameObject grid)
        {
            GameObject ground = Make("Ground");
            ground.transform.SetParent(grid.transform, false);

            Tilemap tilemap = ground.AddComponent<Tilemap>();

            for (int x = -6; x <= 5; x++)
            {
                for (int y = -5; y <= 5; y++)
                {
                    if (x != -2 && x != 1)
                    {
                        tilemap.SetTile(new Vector3Int(x, y, 0), m_Tile);
                    }
                }
            }

            return tilemap;
        }

        private void AddWall(string name, Vector3 position, Vector2 size)
        {
            GameObject wall = Make(name);
            wall.transform.position = position;
            wall.AddComponent<BoxCollider2D>().size = size;
        }

        private GameObject Make(string name)
        {
            GameObject made = new GameObject(name);
            m_Made.Add(made);

            return made;
        }
    }
}
