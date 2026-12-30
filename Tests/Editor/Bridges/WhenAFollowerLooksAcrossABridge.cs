using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>What can be seen and walked to from the bank, the deck and the path beneath it.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    internal sealed class WhenAFollowerLooksAcrossABridge
    {
        private readonly bool m_OnTiles;

        private BridgeField m_Field;
        private FieldSightLine m_SightLine;

        public WhenAFollowerLooksAcrossABridge(bool onTiles)
        {
            m_OnTiles = onTiles;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(m_OnTiles);

            m_SightLine = m_Field.SightLine();
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenTheDeckIsClearFromTheBank()
        {
            Assert.IsTrue(m_SightLine.IsClear(BridgeField.LeftBank, BridgeField.OnTheDeck));
        }

        [Test]
        public void ThenTheOtherBankIsClearFromTheDeck()
        {
            Assert.IsTrue(m_SightLine.IsClear(BridgeField.OnTheDeck, BridgeField.RightBank));
        }

        [Test]
        public void ThenThePathBeneathIsNotClearFromTheDeck()
        {
            Assert.IsFalse(m_SightLine.IsClear(BridgeField.OnTheDeck, BridgeField.UnderIt + Vector3.right * 0.5f));
        }

        [Test]
        public void ThenBeyondTheDecksSideIsNot()
        {
            Assert.IsFalse(m_SightLine.IsClear(BridgeField.OnTheDeck, BridgeField.AboveOnPath));
        }

        [Test]
        public void ThenTheBankIsNotClearFromThePath()
        {
            Assert.IsFalse(m_SightLine.IsClear(BridgeField.UnderIt, BridgeField.LeftBank));
        }

        [Test]
        public void ThenThePathIsClearUnderIt()
        {
            Assert.IsTrue(m_SightLine.IsClear(BridgeField.BelowOnPath, BridgeField.AboveOnPath));
        }
    }
}
