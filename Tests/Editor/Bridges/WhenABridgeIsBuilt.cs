using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>The GameObject menu's Bridge, in a field walked freely.</summary>
    internal sealed class WhenABridgeIsBuilt
    {
        private GameObject  m_Grid;
        private FieldBridge m_Bridge;

        [SetUp]
        public void SetUp()
        {
            m_Grid   = new GameObject("Grid", typeof(Grid));
            m_Bridge = FieldBridgeBuilder.Build(m_Grid, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Grid);
        }

        [Test]
        public void ThenItIsNearerTheCameraThanTheGround()
        {
            Assert.AreEqual(FieldBridgeBuilder.DEPTH, m_Bridge.Depth);
        }

        [Test]
        public void ThenItHasAnEndForEachBank()
        {
            Assert.AreEqual(2, m_Bridge.Ends.Length);
        }

        [Test]
        public void ThenItsDeckIsBehindWhoeverWalksOnIt()
        {
            Assert.Less(m_Bridge.Deck.GetComponent<TilemapRenderer>().sortingOrder, FieldDrawOrders.CHARACTERS);
        }

        [Test]
        public void ThenItsRailingsStopWhoeverWalksIntoThem()
        {
            Assert.IsNotNull(m_Bridge.GetComponentInChildren<TilemapCollider2D>());
        }

        [Test]
        public void ThenOnTilesItsRailingsAreOnlyDrawn()
        {
            Assert.IsNull(FieldBridgeBuilder.Build(m_Grid, true).GetComponentInChildren<TilemapCollider2D>());
        }
    }
}
