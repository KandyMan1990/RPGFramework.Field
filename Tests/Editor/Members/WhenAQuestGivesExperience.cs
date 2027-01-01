using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>ADD_EXPERIENCE, a level costing 100.</summary>
    internal sealed class WhenAQuestGivesExperience
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();
        }

        [Test]
        public void ThenEachGetsAllOfIt()
        {
            m_Scripts.Members.AddExperience(ScriptMembers.EVERYONE, 50);

            Assert.AreEqual(50, m_Scripts.Levels.Experience[FakeRoster.HERO_RECORD]);
            Assert.AreEqual(50, m_Scripts.Levels.Experience[FakeRoster.RESERVE_RECORD]);
        }

        [Test]
        public void ThenTheKnockedOutGetItToo()
        {
            m_Scripts.Roster.HitPoints[FakeRoster.HERO_RECORD] = 0;

            m_Scripts.Members.AddExperience(FakeRoster.HERO, 50);

            Assert.AreEqual(50, m_Scripts.Levels.Experience[FakeRoster.HERO_RECORD]);
        }

        [Test]
        public void ThenTheLevelItEarnsIsGained()
        {
            m_Scripts.Members.AddExperience(FakeRoster.HERO, 100);

            Assert.AreEqual(2, m_Scripts.Levels.Levels[FakeRoster.HERO_RECORD]);
        }

        [Test]
        public void ThenTheirHpIsNotFilled()
        {
            m_Scripts.Members.AddExperience(FakeRoster.HERO, 100);

            Assert.AreEqual(FakeRoster.HP, m_Scripts.Roster.HitPoints[FakeRoster.HERO_RECORD]);
        }

        [Test]
        public void ThenAnAmountBelowZeroGivesNothing()
        {
            m_Scripts.Members.AddExperience(FakeRoster.HERO, -50);

            Assert.AreEqual(0, m_Scripts.Levels.Experience[FakeRoster.HERO_RECORD]);
        }
    }
}
