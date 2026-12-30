using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>Whether the bridge is over somebody, who is then drawn beneath its deck.</summary>
    internal sealed class WhenSomeoneIsDrawnAtABridge
    {
        private BridgeField m_Field;
        private FieldBridges m_Bridges;

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(false);

            m_Bridges = m_Field.Bridges;
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItIsOverOneUnderIt()
        {
            Assert.IsTrue(m_Bridges.TryGetBridgeOver(BridgeField.UnderIt, out _));
        }

        [Test]
        public void ThenTheyGoJustBehindItsDeck()
        {
            m_Bridges.TryGetBridgeOver(BridgeField.UnderIt, out FieldBridge over);

            Assert.AreEqual(FieldDrawOrders.BRIDGE_DECK - 1, over.OrderBeneath);
        }

        [Test]
        public void ThenItIsNotOverOneOnIt()
        {
            Assert.IsFalse(m_Bridges.TryGetBridgeOver(BridgeField.OnTheDeck, out _));
        }

        [Test]
        public void ThenItIsNotOverOneBesideIt()
        {
            Assert.IsFalse(m_Bridges.TryGetBridgeOver(BridgeField.AboveOnPath, out _));
        }
    }
}
