using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>A scripted walk from one bank to a point on the other.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    internal sealed class WhenAScriptWalksACharacterOverABridge
    {
        private readonly bool m_OnTiles;

        private BridgeField m_Field;
        private Transform   m_Character;
        private float[]     m_Depths;

        public WhenAScriptWalksACharacterOverABridge(bool onTiles)
        {
            m_OnTiles = onTiles;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(m_OnTiles);

            m_Character = m_Field.Add(BridgeField.LeftBank, out IMovementDriver driver);

            driver.MoveTo(BridgeField.RightBank, 0f, true);
            BridgeField.WalkToTarget(driver);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItArrives()
        {
            Assert.AreEqual(BridgeField.RightBank.x, m_Character.position.x, 0.02f);
        }

        [Test]
        public void ThenItIsOnTheGroundAgain()
        {
            Assert.AreEqual(BridgeField.GROUND, m_Character.position.z);
        }
    }
}
