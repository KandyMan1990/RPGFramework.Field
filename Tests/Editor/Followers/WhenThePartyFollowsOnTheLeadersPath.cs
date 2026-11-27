using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Followers
{
    /// <summary>Two followers a gap of one apart, entered on a field and the leader walking four along x.</summary>
    internal sealed class WhenThePartyFollowsOnTheLeadersPath
    {
        private IFollowerDriver   m_Driver;
        private FakeFollowerParty m_Party;

        [SetUp]
        public void SetUp()
        {
            m_Driver = new PathFollowerDriver(1f);
            m_Party  = new FakeFollowerParty(2);

            m_Party.Positions[0] = new Vector3(5f, 0f, 5f);
            m_Party.Positions[1] = new Vector3(-5f, 0f, 5f);

            m_Driver.Reset(m_Party);
        }

        [Test]
        public void ThenTheyAreShown()
        {
            Assert.IsTrue(m_Driver.ShowsFollowers);
        }

        [Test]
        public void ThenTheyStartOnTheLeadersSpot()
        {
            Assert.AreEqual(Vector3.zero, m_Party.Positions[0]);
            Assert.AreEqual(Vector3.zero, m_Party.Positions[1]);
        }

        [Test]
        public void ThenEachWalksAGapBehindTheOneBefore()
        {
            Walk(new Vector3(4f, 0f, 0f));

            Assert.That(Vector3.Distance(m_Party.Positions[0], new Vector3(3f, 0f, 0f)), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(m_Party.Positions[1], new Vector3(2f, 0f, 0f)), Is.LessThan(0.001f));
        }

        [Test]
        public void ThenGatheredFarBehindTheyStayWhereTheyStand()
        {
            m_Party.Positions[0] = new Vector3(0f, 0f, -4f);

            m_Driver.Gather(m_Party);
            m_Driver.Tick(m_Party, 0.02f);

            Assert.That(Vector3.Distance(m_Party.Positions[0], new Vector3(0f, 0f, -4f)), Is.LessThan(0.001f));
        }

        [Test]
        public void ThenGatheredFarBehindTheyCatchUpAsTheLeaderWalks()
        {
            m_Party.Positions[0] = new Vector3(0f, 0f, -4f);

            m_Driver.Gather(m_Party);
            Walk(new Vector3(3f, 0f, 0f));

            Assert.That(Vector3.Distance(m_Party.Positions[0], new Vector3(2f, 0f, 0f)), Is.LessThan(0.06f));
        }

        private void Walk(Vector3 to)
        {
            while (Vector3.Distance(m_Party.Leader, to) > 0.0001f)
            {
                m_Party.Leader = Vector3.MoveTowards(m_Party.Leader, to, 0.05f);
                m_Driver.Tick(m_Party, 0.02f);
            }
        }
    }
}
