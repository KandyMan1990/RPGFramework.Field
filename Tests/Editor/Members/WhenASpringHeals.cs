using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>ADD_HP giving the Hero HP, not allowed to stand up the knocked out.</summary>
    internal sealed class WhenASpringHeals
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();
        }

        [Test]
        public void ThenTheAmountIsGiven()
        {
            Assert.AreEqual(130, m_Scripts.HeroAfter(100, 30, 0, false));
        }

        [Test]
        public void ThenThePercentageOfTheirMaximumIsGiven()
        {
            Assert.AreEqual(150, m_Scripts.HeroAfter(100, 0, 25, false));
        }

        [Test]
        public void ThenItStopsAtTheirMaximum()
        {
            Assert.AreEqual(FakeRoster.MAXIMUM, m_Scripts.HeroAfter(100, 500, 0, false));
        }

        [Test]
        public void ThenTheLargestAmountStillStopsThere()
        {
            Assert.AreEqual(FakeRoster.MAXIMUM, m_Scripts.HeroAfter(100, int.MaxValue, int.MaxValue, false));
        }

        [Test]
        public void ThenTheKnockedOutArePassedOver()
        {
            Assert.AreEqual(0, m_Scripts.HeroAfter(0, 30, 0, false));
        }

        [Test]
        public void ThenAStatusIsLeft()
        {
            m_Scripts.Roster.Statuses[FakeRoster.HERO_RECORD].Add(MembersScripts.POISON);

            m_Scripts.Members.AddHp(FakeRoster.HERO, 30, 0, false);

            Assert.IsTrue(m_Scripts.Members.HasStatus(FakeRoster.HERO, MembersScripts.POISON));
        }
    }
}
