using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>A step walked by hand, as the party is put down beside its leader.</summary>
    internal sealed class WhenAStepGoesOffABridgesSide
    {
        private BridgeField m_Field;
        private FieldBridges m_Bridges;

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(false);

            m_Bridges = m_Field.Bridges;
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItStopsOnTheDeck()
        {
            Vector3 reached = m_Bridges.Walk(BridgeField.OnTheDeck, Vector3.up * 2f);

            Assert.Less(reached.y, 1f);
        }

        [Test]
        public void ThenItIsStillOnTheBridge()
        {
            Vector3 reached = m_Bridges.Walk(BridgeField.OnTheDeck, Vector3.up * 2f);

            Assert.AreEqual(BridgeField.DECK, reached.z);
        }

        [Test]
        public void ThenAlongTheDeckItGoesAllTheWay()
        {
            Vector3 reached = m_Bridges.Walk(BridgeField.OnTheDeck, Vector3.left);

            Assert.AreEqual(BridgeField.OnTheDeck.x - 1f, reached.x, 0.001f);
        }
    }
}
