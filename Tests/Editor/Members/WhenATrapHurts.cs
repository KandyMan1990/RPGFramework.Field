using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>ADD_HP taking HP from the Hero, not allowed to knock them out.</summary>
    internal sealed class WhenATrapHurts
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();
        }

        [Test]
        public void ThenTheAmountIsTaken()
        {
            Assert.AreEqual(70, m_Scripts.HeroAfter(100, -30, 0, false));
        }

        [Test]
        public void ThenThePercentageOfTheirMaximumIsTaken()
        {
            Assert.AreEqual(50, m_Scripts.HeroAfter(100, 0, -25, false));
        }

        [Test]
        public void ThenTheTwoAreTakenTogether()
        {
            Assert.AreEqual(20, m_Scripts.HeroAfter(100, -30, -25, false));
        }

        [Test]
        public void ThenItStopsAtOne()
        {
            Assert.AreEqual(1, m_Scripts.HeroAfter(100, -500, 0, false));
        }

        [Test]
        public void ThenAllOfTheirMaximumLeavesThemAtOne()
        {
            Assert.AreEqual(1, m_Scripts.HeroAfter(200, 0, -100, false));
        }

        [Test]
        public void ThenTheKnockedOutArePassedOver()
        {
            Assert.AreEqual(0, m_Scripts.HeroAfter(0, -30, 0, false));
        }
    }
}
