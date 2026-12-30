using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>A second bridge over the first, its end on the first one's deck, as a stair up to an upper floor is.</summary>
    internal sealed class WhenABridgeStandsOverAnother
    {
        private const float UPPER = -2f;

        private static readonly Vector3 m_UpperEnd = new Vector3(0.5f, 0.5f, 0f);

        private GameObject   m_Grid;
        private Tile         m_Tile;
        private FieldBridges m_Bridges;

        [SetUp]
        public void SetUp()
        {
            m_Grid = new GameObject("Grid", typeof(Grid));
            m_Tile = ScriptableObject.CreateInstance<Tile>();

            FieldBridge lower = Bridge(BridgeField.DECK, new Vector3Int(-2, 0, 0), new Vector3Int(3, 0, 0), new Vector3(-1.5f, 0.5f, 0f));
            FieldBridge upper = Bridge(UPPER, new Vector3Int(0, 0, 0), new Vector3Int(0, 4, 0), m_UpperEnd);

            m_Bridges = new FieldBridges(new[] { lower, upper });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Grid);
            Object.DestroyImmediate(m_Tile);
        }

        [Test]
        public void ThenItsEndLeadsUpFromTheFirst()
        {
            Assert.AreEqual(UPPER, m_Bridges.DepthAfter(new Vector3(-0.1f, 0.5f, BridgeField.DECK), m_UpperEnd));
        }

        [Test]
        public void ThenSteppingOffItLeadsBackToTheFirst()
        {
            Assert.AreEqual(BridgeField.DECK, m_Bridges.DepthAfter(m_UpperEnd + Vector3.forward * UPPER, new Vector3(1.5f, 0.5f, UPPER)));
        }

        [Test]
        public void ThenWhoeverIsUnderBothIsNotLifted()
        {
            Assert.AreEqual(BridgeField.GROUND, m_Bridges.DepthAfter(new Vector3(0.5f, -0.5f, 0f), m_UpperEnd));
        }

        private FieldBridge Bridge(float depth, Vector3Int first, Vector3Int last, Vector3 end)
        {
            FieldBridge bridge = FieldBridgeBuilder.Build(m_Grid, true);
            bridge.transform.localPosition = new Vector3(0f, 0f, depth);

            for (int x = first.x; x <= last.x; x++)
            {
                for (int y = first.y; y <= last.y; y++)
                {
                    bridge.Deck.SetTile(new Vector3Int(x, y, 0), m_Tile);
                }
            }

            BoxCollider2D[] ends = bridge.Ends;

            ends[0].transform.localPosition = end;
            Object.DestroyImmediate(ends[1].gameObject);

            return bridge;
        }
    }
}
