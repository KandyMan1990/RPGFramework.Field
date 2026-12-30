using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Followers
{
    /// <summary>A path laid from a follower standing five behind the leader.</summary>
    internal sealed class WhenAPathIsLaidFromAFollower
    {
        private FollowerPath m_Path;

        [SetUp]
        public void SetUp()
        {
            m_Path = new FollowerPath(1f, false);

            m_Path.Lay(new Vector3(0f, 0f, -5f), Vector3.zero);
        }

        [Test]
        public void ThenItRunsStraightToTheLeader()
        {
            Assert.That(Vector3.Distance(m_Path.PointBehind(Vector3.zero, 1f), new Vector3(0f, 0f, -1f)), Is.LessThan(0.001f));
        }

        [Test]
        public void ThenPastItsStartTheFollowerStaysWhereItStood()
        {
            Assert.That(Vector3.Distance(m_Path.PointBehind(Vector3.zero, 8f), new Vector3(0f, 0f, -5f)), Is.LessThan(0.001f));
        }
    }
}
