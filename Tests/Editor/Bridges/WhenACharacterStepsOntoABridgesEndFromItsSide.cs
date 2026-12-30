using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>Up along the bank into the bridge's end, then over.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    internal sealed class WhenACharacterStepsOntoABridgesEndFromItsSide
    {
        private readonly bool m_OnTiles;

        private BridgeField m_Field;
        private Transform   m_Character;
        private float[]     m_Depths;

        public WhenACharacterStepsOntoABridgesEndFromItsSide(bool onTiles)
        {
            m_OnTiles = onTiles;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(m_OnTiles);

            m_Character = m_Field.Add(BridgeField.LeftEnd + new Vector3(0f, -2f, 1f), out IMovementDriver driver);

            BridgeField.Walk(m_Character, driver, Vector3.up, m_OnTiles ? 0.75f : 1f);
            m_Depths = BridgeField.Walk(m_Character, driver, Vector3.right, 1.5f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItIsOnTheBridge()
        {
            Assert.AreEqual(BridgeField.DECK, m_Character.position.z);
        }

        [Test]
        public void ThenItIsOnItsWayOver()
        {
            Assert.Greater(m_Character.position.x, -0.5f);
        }
    }
}
