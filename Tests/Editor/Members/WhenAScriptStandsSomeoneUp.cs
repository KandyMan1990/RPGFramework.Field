using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>ADD_HP giving the knocked out Hero HP, allowed to cross zero.</summary>
    internal sealed class WhenAScriptStandsSomeoneUp
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();
        }

        [Test]
        public void ThenTheyHaveTheAmount()
        {
            Assert.AreEqual(1, m_Scripts.HeroAfter(0, 1, 0, true));
        }

        [Test]
        public void ThenAPercentageIsOfTheirMaximum()
        {
            Assert.AreEqual(50, m_Scripts.HeroAfter(0, 0, 25, true));
        }
    }
}
