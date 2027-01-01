using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>ADD_HP taking HP from the Hero, allowed to cross zero.</summary>
    internal sealed class WhenATrapMayKnockOut
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();
        }

        [Test]
        public void ThenItStopsAtNone()
        {
            Assert.AreEqual(0, m_Scripts.HeroAfter(100, -500, 0, true));
        }

        [Test]
        public void ThenOneItLeavesStandingHasTheRest()
        {
            Assert.AreEqual(70, m_Scripts.HeroAfter(100, -30, 0, true));
        }

        [Test]
        public void ThenTheKnockedOutStayDown()
        {
            Assert.AreEqual(0, m_Scripts.HeroAfter(0, -30, 0, true));
        }
    }
}
