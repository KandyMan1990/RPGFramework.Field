using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>Walking from the path beneath the bridge at the cliff its end stands on.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    internal sealed class WhenACharacterWalksFromUnderABridgeToTheBank
    {
        private readonly bool m_OnTiles;

        private BridgeField m_Field;
        private Transform   m_Character;
        private float[]     m_Depths;

        public WhenACharacterWalksFromUnderABridgeToTheBank(bool onTiles)
        {
            m_OnTiles = onTiles;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(m_OnTiles);

            m_Character = m_Field.Add(BridgeField.UnderIt, out IMovementDriver driver);
            m_Depths    = BridgeField.Walk(m_Character, driver, Vector3.left, 3f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenTheCliffStopsIt()
        {
            Assert.Greater(m_Character.position.x, -1f);
        }

        [Test]
        public void ThenItIsStillOnTheGround()
        {
            Assert.AreEqual(BridgeField.GROUND, m_Character.position.z);
        }
    }
}
