using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Followers
{
    /// <summary>
    /// Two members around a leader facing along z at the origin, their spots 1.5 behind it and to either side, caught up
    /// past 12.
    /// </summary>
    internal sealed class WhenThePartyFollowsAroundTheLeader
    {
        private FakeFollowerParty m_Party;
        private IFollowerDriver   m_Driver;

        [SetUp]
        public void SetUp()
        {
            m_Party  = new FakeFollowerParty(2);
            m_Driver = new AroundTheLeaderFollowerDriver(1.5f, 12f);

            m_Driver.Reset(m_Party);
        }

        [Test]
        public void ThenTheyStartBehindItToEitherSide()
        {
            Assert.That(m_Party.Positions[0].z, Is.EqualTo(-1.5f).Within(0.001f));
            Assert.That(m_Party.Positions[1].z, Is.EqualTo(-1.5f).Within(0.001f));
            Assert.That(m_Party.Positions[0].x, Is.EqualTo(-m_Party.Positions[1].x).Within(0.001f));
            Assert.That(Mathf.Abs(m_Party.Positions[0].x), Is.EqualTo(1.125f).Within(0.001f));
        }

        [Test]
        public void ThenWithItsSpotWalledOffAMemberStartsOnTheLeader()
        {
            m_Party.Clear = (from, to) => false;

            m_Driver.Reset(m_Party);

            Assert.AreEqual(Vector3.zero, m_Party.Positions[0]);
        }

        [Test]
        public void ThenWithinReachOfItsSpotAMemberStands()
        {
            m_Party.Leader = new Vector3(0f, 0f, 0.5f);

            m_Driver.Tick(m_Party, 0.02f);

            Assert.IsFalse(m_Party.Walking[0]);
        }

        [Test]
        public void ThenOnceItsSpotHasMovedOnAMemberWalksThere()
        {
            m_Party.Leader = new Vector3(0f, 0f, 2f);

            m_Driver.Tick(m_Party, 0.02f);

            Assert.IsTrue(m_Party.Walking[0]);
            Assert.IsFalse(m_Party.Running[0]);
            Assert.That(Vector3.Distance(m_Party.Targets[0], new Vector3(m_Party.Positions[0].x, 0f, 0.5f)), Is.LessThan(0.001f));
        }

        [Test]
        public void ThenFarBehindAMemberRuns()
        {
            m_Party.Leader = new Vector3(0f, 0f, 5f);

            m_Driver.Tick(m_Party, 0.02f);

            Assert.IsTrue(m_Party.Running[0]);
        }

        [Test]
        public void ThenArrivedAMemberStands()
        {
            m_Party.Leader = new Vector3(0f, 0f, 2f);

            m_Driver.Tick(m_Party, 0.02f);
            m_Party.Arrive(0);
            m_Driver.Tick(m_Party, 0.02f);

            Assert.IsFalse(m_Party.Walking[0]);
        }

        [Test]
        public void ThenTooFarBehindAMemberIsPutAtItsSpot()
        {
            m_Party.Leader = new Vector3(0f, 0f, 20f);

            m_Driver.Tick(m_Party, 0.02f);

            Assert.That(m_Party.Positions[0].z, Is.EqualTo(18.5f).Within(0.001f));
            Assert.IsFalse(m_Party.Walking[0]);
        }

        [Test]
        public void ThenWithAWallBetweenAMemberRunsToTheCornerTheLeaderRounded()
        {
            Walk(new Vector3(0f, 0f, 4f));
            Walk(new Vector3(4f, 0f, 4f));

            m_Party.Facing = Vector3.right;
            m_Party.Clear  = (from, to) => to.x < 0.5f;

            m_Driver.Tick(m_Party, 0.02f);

            Assert.That(Vector3.Distance(m_Party.Targets[0], new Vector3(0f, 0f, 4f)), Is.LessThan(0.55f));
            Assert.IsTrue(m_Party.Running[0]);
        }

        [Test]
        public void ThenOnTheLeadersPathAMemberKeepsItsPointUntilItArrives()
        {
            Walk(new Vector3(0f, 0f, 4f));
            Walk(new Vector3(4f, 0f, 4f));

            m_Party.Facing = Vector3.right;
            m_Party.Clear  = (from, to) => to.x < 0.5f;

            m_Driver.Tick(m_Party, 0.02f);

            Vector3 first = m_Party.Targets[0];

            m_Party.Positions[0] = new Vector3(0f, 0f, 3f);
            m_Driver.Tick(m_Party, 0.02f);

            Assert.AreEqual(first, m_Party.Targets[0]);
        }

        [Test]
        public void ThenPastTheCornerAMemberWalksOnToItsSpot()
        {
            Walk(new Vector3(0f, 0f, 4f));
            Walk(new Vector3(4f, 0f, 4f));

            m_Party.Facing = Vector3.right;
            m_Party.Clear  = (from, to) => to.x < 0.5f;

            m_Driver.Tick(m_Party, 0.02f);
            m_Party.Arrive(0);

            m_Party.Clear = (from, to) => from.z < 3.5f ? to.x < 0.5f : true;
            m_Driver.Tick(m_Party, 0.02f);

            Assert.That(m_Party.Targets[0].x, Is.GreaterThan(1f));
        }

        [Test]
        public void ThenGatheredTheyGoOnFromWhereTheyStand()
        {
            m_Party.Positions[0] = new Vector3(3f, 0f, 3f);

            m_Driver.Gather(m_Party);

            Assert.AreEqual(new Vector3(3f, 0f, 3f), m_Party.Positions[0]);
        }

        // The leader's moves as a frame at a time would record them, a twentieth of a unit each.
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
