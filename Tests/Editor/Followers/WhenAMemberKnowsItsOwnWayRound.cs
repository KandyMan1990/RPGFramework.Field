using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Followers
{
    /// <summary>
    /// A member around a leader that went round a wall by one end, in a field whose ground knows a way round by the other.
    /// </summary>
    internal sealed class WhenAMemberKnowsItsOwnWayRound
    {
        private static readonly Vector3 m_OtherEnd = new Vector3(-3f, 0f, 1f);

        private FakeFollowerParty m_Party;
        private IFollowerDriver   m_Driver;

        [SetUp]
        public void SetUp()
        {
            m_Party  = new FakeFollowerParty(1);
            m_Driver = new AroundTheLeaderFollowerDriver(1.5f, 12f);

            m_Driver.Reset(m_Party);

            Walk(new Vector3(0f, 0f, 4f));
            Walk(new Vector3(4f, 0f, 4f));

            m_Party.Facing = Vector3.right;
            m_Party.Clear  = (from, to) => to.x < 0.5f;
        }

        [Test]
        public void ThenItRunsThatWay()
        {
            m_Party.Way = m_OtherEnd;

            m_Driver.Tick(m_Party, 0.02f);

            Assert.AreEqual(m_OtherEnd, m_Party.Targets[0]);
            Assert.IsTrue(m_Party.Running[0]);
        }

        [Test]
        public void ThenBarredThatWayItTakesTheLeadersPath()
        {
            m_Party.Way   = m_OtherEnd;
            m_Party.Clear = (from, to) => to.x > -2f && to.x < 0.5f;

            m_Driver.Tick(m_Party, 0.02f);

            Assert.That(Vector3.Distance(m_Party.Targets[0], new Vector3(0f, 0f, 4f)), Is.LessThan(0.55f));
        }

        [Test]
        public void ThenAlreadyOnTheLeadersPathItKeepsToIt()
        {
            m_Driver.Tick(m_Party, 0.02f);

            Vector3 onThePath = m_Party.Targets[0];

            m_Party.Way = m_OtherEnd;
            m_Driver.Tick(m_Party, 0.02f);

            Assert.AreEqual(onThePath, m_Party.Targets[0]);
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
