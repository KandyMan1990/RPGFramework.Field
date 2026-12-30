using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>A follower's path in a 2D field, its leader two units along and up on a bridge half way.</summary>
    internal sealed class WhenTheLeaderGoesUpOntoABridge
    {
        private FollowerPath m_Path;
        private Vector3      m_Leader;

        [SetUp]
        public void SetUp()
        {
            m_Path   = new FollowerPath(4f, true);
            m_Leader = Vector3.zero;

            m_Path.Lay(m_Leader, m_Leader);

            for (int i = 1; i <= 40; i++)
            {
                m_Leader = new Vector3(i * 0.05f, 0f, i > 20 ? -1f : 0f);
                m_Path.Record(m_Leader);
            }
        }

        [Test]
        public void ThenGoingUpIsNoPartOfHowFarBehindItIs()
        {
            Assert.AreEqual(0.5f, m_Path.PointBehind(m_Leader, 1.5f).x, 0.06f);
        }

        [Test]
        public void ThenItIsOnTheGroundUntilItGetsThere()
        {
            Assert.AreEqual(0f, m_Path.PointBehind(m_Leader, 1.5f).z, 0.001f);
        }

        [Test]
        public void ThenItIsOnTheBridgeOnceItHas()
        {
            Assert.AreEqual(-1f, m_Path.PointBehind(m_Leader, 0.5f).z, 0.001f);
        }
    }
}
