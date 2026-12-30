using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>Up along the bank, through the bridge's end and out of its other side.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    internal sealed class WhenACharacterWalksAlongTheBankAcrossAnEnd
    {
        private readonly bool m_OnTiles;

        private BridgeField m_Field;
        private Transform   m_Character;
        private float[]     m_Depths;

        public WhenACharacterWalksAlongTheBankAcrossAnEnd(bool onTiles)
        {
            m_OnTiles = onTiles;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(m_OnTiles);

            m_Character = m_Field.Add(BridgeField.LeftEnd + new Vector3(0f, -3f, 1f), out IMovementDriver driver);
            m_Depths    = BridgeField.Walk(m_Character, driver, Vector3.up, 3.5f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenNothingStopsIt()
        {
            Assert.Greater(m_Character.position.y, 3f);
        }

        [Test]
        public void ThenItIsOnTheGroundAgain()
        {
            Assert.AreEqual(BridgeField.GROUND, m_Character.position.z);
        }
    }
}
