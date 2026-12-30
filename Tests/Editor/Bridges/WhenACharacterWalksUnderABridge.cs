using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>Walking up the path from below the bridge to above it.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    internal sealed class WhenACharacterWalksUnderABridge
    {
        private readonly bool m_OnTiles;

        private BridgeField m_Field;
        private Transform   m_Character;
        private float[]     m_Depths;

        public WhenACharacterWalksUnderABridge(bool onTiles)
        {
            m_OnTiles = onTiles;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(m_OnTiles);

            m_Character = m_Field.Add(BridgeField.BelowOnPath, out IMovementDriver driver);
            m_Depths    = BridgeField.Walk(m_Character, driver, Vector3.up, 3.5f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItComesOutTheOtherSide()
        {
            Assert.Greater(m_Character.position.y, 2.5f);
        }

        [Test]
        public void ThenItWasOnTheGroundAllTheWay()
        {
            CollectionAssert.DoesNotContain(m_Depths, BridgeField.DECK);
        }
    }
}
