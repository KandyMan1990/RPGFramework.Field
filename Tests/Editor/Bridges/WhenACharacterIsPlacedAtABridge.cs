using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>Placed where the deck is over the path, and at an end of it.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    internal sealed class WhenACharacterIsPlacedAtABridge
    {
        private readonly bool m_OnTiles;

        private BridgeField m_Field;
        private Transform       m_Character;
        private IMovementDriver m_Driver;

        public WhenACharacterIsPlacedAtABridge(bool onTiles)
        {
            m_OnTiles = onTiles;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(m_OnTiles);

            m_Character = m_Field.Add(BridgeField.LeftBank, out m_Driver);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenAPointAtItsDepthIsOnIt()
        {
            m_Driver.SetPosition(BridgeField.OnTheDeck);

            Assert.AreEqual(BridgeField.DECK, m_Character.position.z);
        }

        [Test]
        public void ThenAPointAtTheGroundsIsUnderIt()
        {
            m_Driver.SetPosition(BridgeField.UnderIt);

            Assert.AreEqual(BridgeField.GROUND, m_Character.position.z);
        }

        [Test]
        public void ThenAnyPointInAnEndIsOnIt()
        {
            m_Driver.SetPosition(BridgeField.LeftEnd + Vector3.forward);

            Assert.AreEqual(BridgeField.DECK, m_Character.position.z);
        }
    }
}
