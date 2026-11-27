using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Followers
{
    /// <summary>Two followers inside the leader, entered on a field and the leader walking.</summary>
    internal sealed class WhenThePartyIsInsideTheLeader
    {
        private IFollowerDriver   m_Driver;
        private FakeFollowerParty m_Party;

        [SetUp]
        public void SetUp()
        {
            m_Driver = new InsideTheLeaderFollowerDriver();
            m_Party  = new FakeFollowerParty(2);

            m_Driver.Reset(m_Party);
            m_Party.Leader = new Vector3(3f, 0f, 0f);
            m_Driver.Tick(m_Party, 0.02f);
        }

        [Test]
        public void ThenTheyAreHidden()
        {
            Assert.IsFalse(m_Driver.ShowsFollowers);
        }

        [Test]
        public void ThenNoneIsPlaced()
        {
            Assert.AreEqual(0, m_Party.Placings);
        }
    }
}
