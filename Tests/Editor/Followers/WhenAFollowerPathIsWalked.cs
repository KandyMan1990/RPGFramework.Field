using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Followers
{
    /// <summary>A path laid on one spot, then the leader walking three along x and two along z.</summary>
    internal sealed class WhenAFollowerPathIsWalked
    {
        private FollowerPath m_Path;
        private Vector3      m_Leader;

        [SetUp]
        public void SetUp()
        {
            m_Path   = new FollowerPath(4f, false);
            m_Leader = Vector3.zero;

            m_Path.Lay(m_Leader, m_Leader);
        }

        [Test]
        public void ThenAFollowerWaitsWhereItStoodUntilTheLeaderHasGoneFarEnough()
        {
            Walk(new Vector3(1f, 0f, 0f));

            Assert.That(Vector3.Distance(m_Path.PointBehind(m_Leader, 2f), Vector3.zero), Is.LessThan(0.001f));
        }

        // Within the path's spacing, as a point is kept only every twentieth of a unit and a corner can fall between two.
        [Test]
        public void ThenItStandsThatFarBackAlongTheWayTheLeaderWent()
        {
            Walk(new Vector3(3f, 0f, 0f));
            Walk(new Vector3(3f, 0f, 2f));

            Assert.That(Vector3.Distance(m_Path.PointBehind(m_Leader, 2.5f), new Vector3(2.5f, 0f, 0f)), Is.LessThan(0.06f));
        }

        [Test]
        public void ThenStandingStillKeepsItWhereItIs()
        {
            Walk(new Vector3(3f, 0f, 0f));

            Vector3 before = m_Path.PointBehind(m_Leader, 1f);

            m_Path.Record(m_Leader);

            Assert.That(Vector3.Distance(m_Path.PointBehind(m_Leader, 1f), before), Is.LessThan(0.001f));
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
