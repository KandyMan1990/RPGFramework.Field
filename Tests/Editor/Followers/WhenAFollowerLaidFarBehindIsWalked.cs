using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Followers
{
    /// <summary>A path laid from a follower five behind the leader, a gap of one, then the leader walking on along z.</summary>
    internal sealed class WhenAFollowerLaidFarBehindIsWalked
    {
        private FollowerPath m_Path;
        private Vector3      m_Leader;

        [SetUp]
        public void SetUp()
        {
            m_Path   = new FollowerPath(1f, false);
            m_Leader = Vector3.zero;

            m_Path.Lay(new Vector3(0f, 0f, -5f), m_Leader);
        }

        [Test]
        public void ThenItStartsWhereItStood()
        {
            Assert.That(Vector3.Distance(Follower(), new Vector3(0f, 0f, -5f)), Is.LessThan(0.001f));
        }

        [Test]
        public void ThenItGainsOnTheLeaderAtTwiceItsPace()
        {
            Walk(new Vector3(0f, 0f, 2f));

            Assert.That(Vector3.Distance(Follower(), new Vector3(0f, 0f, -1f)), Is.LessThan(0.06f));
        }

        [Test]
        public void ThenOnceCaughtUpItKeepsItsGap()
        {
            Walk(new Vector3(0f, 0f, 6f));

            Assert.That(Vector3.Distance(Follower(), new Vector3(0f, 0f, 5f)), Is.LessThan(0.06f));
        }

        private Vector3 Follower()
        {
            return m_Path.PointBehind(m_Leader, m_Path.Behind);
        }

        // The leader's moves as a frame at a time would record them, a twentieth of a unit each.
        private void Walk(Vector3 to)
        {
            while (Vector3.Distance(m_Leader, to) > 0.0001f)
            {
                m_Leader = Vector3.MoveTowards(m_Leader, to, 0.05f);
                m_Path.Record(m_Leader);
            }
        }
    }
}
