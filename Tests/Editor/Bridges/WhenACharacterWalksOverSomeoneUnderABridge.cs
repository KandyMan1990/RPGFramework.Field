using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>Crossing while somebody stands on the path beneath.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    internal sealed class WhenACharacterWalksOverSomeoneUnderABridge
    {
        private readonly bool m_OnTiles;

        private BridgeField m_Field;
        private Transform   m_Character;
        private float[]     m_Depths;

        public WhenACharacterWalksOverSomeoneUnderABridge(bool onTiles)
        {
            m_OnTiles = onTiles;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(m_OnTiles);

            m_Field.Add(BridgeField.UnderIt);
            m_Character = m_Field.Add(BridgeField.LeftBank, out IMovementDriver driver);
            m_Depths    = BridgeField.Walk(m_Character, driver, Vector3.right, 4.5f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenTheyAreNotInTheWay()
        {
            Assert.Greater(m_Character.position.x, 3.5f);
        }
    }
}
