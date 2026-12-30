using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>Walking off the middle of the deck, at its railing where it is walked freely.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    internal sealed class WhenACharacterWalksAtABridgesSide
    {
        private readonly bool m_OnTiles;

        private BridgeField m_Field;
        private Transform   m_Character;
        private float[]     m_Depths;

        public WhenACharacterWalksAtABridgesSide(bool onTiles)
        {
            m_OnTiles = onTiles;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(m_OnTiles);

            m_Character = m_Field.Add(BridgeField.OnTheDeck, out IMovementDriver driver);
            m_Depths    = BridgeField.Walk(m_Character, driver, Vector3.down, 2f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItIsStillOnTheBridge()
        {
            Assert.AreEqual(BridgeField.DECK, m_Character.position.z);
        }

        [Test]
        public void ThenItIsStillOverTheDeck()
        {
            Assert.Greater(m_Character.position.y, 0f);
        }
    }
}
