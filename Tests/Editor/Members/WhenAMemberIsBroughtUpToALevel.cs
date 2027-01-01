using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>RAISE_LEVEL from level 1, a level costing 100 and the last 10.</summary>
    internal sealed class WhenAMemberIsBroughtUpToALevel
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();
        }

        [Test]
        public void ThenTheyReachIt()
        {
            m_Scripts.Members.RaiseLevel(FakeRoster.TRAVELLER, 4);

            Assert.AreEqual(4, m_Scripts.Levels.Levels[FakeRoster.TRAVELLER_RECORD]);
        }

        [Test]
        public void ThenEachLevelIsGainedInOrder()
        {
            m_Scripts.Members.RaiseLevel(FakeRoster.TRAVELLER, 4);

            Assert.That(m_Scripts.Levels.Gained, Is.EqualTo(new[] { 2, 3, 4 }));
        }

        [Test]
        public void ThenTheyHaveTheExperienceItTakes()
        {
            m_Scripts.Members.RaiseLevel(FakeRoster.TRAVELLER, 4);

            Assert.AreEqual(300, m_Scripts.Levels.Experience[FakeRoster.TRAVELLER_RECORD]);
        }

        [Test]
        public void ThenOnePastItIsLeftAsTheyAre()
        {
            m_Scripts.Members.AddExperience(FakeRoster.HERO, 600);
            m_Scripts.Members.RaiseLevel(FakeRoster.HERO, 4);

            Assert.AreEqual(7, m_Scripts.Levels.Levels[FakeRoster.HERO_RECORD]);
            Assert.AreEqual(600, m_Scripts.Levels.Experience[FakeRoster.HERO_RECORD]);
        }

        [Test]
        public void ThenNoOneGoesPastTheirLast()
        {
            m_Scripts.Members.RaiseLevel(FakeRoster.TRAVELLER, 99);

            Assert.AreEqual(FakeLevels.LAST, m_Scripts.Levels.Levels[FakeRoster.TRAVELLER_RECORD]);
        }

        [Test]
        public void ThenOneWithNoClassIsLeftAsTheyAre()
        {
            m_Scripts.Levels.HasClass[FakeRoster.TRAVELLER_RECORD] = false;

            m_Scripts.Members.RaiseLevel(FakeRoster.TRAVELLER, 4);

            Assert.AreEqual(1, m_Scripts.Levels.Levels[FakeRoster.TRAVELLER_RECORD]);
        }
    }
}
