using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>Walking from one bank over the bridge to the other.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    internal sealed class WhenACharacterCrossesABridge
    {
        private readonly bool m_OnTiles;

        private BridgeField m_Field;
        private Transform   m_Character;
        private float[]     m_Depths;

        public WhenACharacterCrossesABridge(bool onTiles)
        {
            m_OnTiles = onTiles;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(m_OnTiles);

            m_Character = m_Field.Add(BridgeField.LeftBank, out IMovementDriver driver);
            m_Depths    = BridgeField.Walk(m_Character, driver, Vector3.right, 4.5f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItReachesTheOtherBank()
        {
            Assert.Greater(m_Character.position.x, 3.5f);
        }

        [Test]
        public void ThenItWasOnTheBridgeHalfWay()
        {
            Assert.AreEqual(BridgeField.DECK, m_Depths[m_Depths.Length / 2]);
        }

        [Test]
        public void ThenItIsOnTheGroundAgain()
        {
            Assert.AreEqual(BridgeField.GROUND, m_Character.position.z);
        }
    }
}
