using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>Who can meet whom, over, under and at the end of a bridge.</summary>
    internal sealed class WhenTwoStandAtABridge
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
        public void ThenOneOverItDoesNotMeetOneUnderIt()
        {
            Assert.IsFalse(m_Bridges.Meet(BridgeField.OnTheDeck, BridgeField.UnderIt));
        }

        [Test]
        public void ThenTwoOnItMeet()
        {
            Assert.IsTrue(m_Bridges.Meet(BridgeField.OnTheDeck, BridgeField.OnTheDeck + Vector3.right));
        }

        [Test]
        public void ThenOneInItsEndMeetsOneOnTheBank()
        {
            Assert.IsTrue(m_Bridges.Meet(BridgeField.LeftEnd, BridgeField.LeftBank));
        }

        [Test]
        public void ThenOneInItsEndMeetsOneOnTheDeck()
        {
            Assert.IsTrue(m_Bridges.Meet(BridgeField.LeftEnd, BridgeField.OnTheDeck));
        }
    }
}
