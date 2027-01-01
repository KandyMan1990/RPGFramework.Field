using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>A character by name, wherever they are.</summary>
    internal sealed class WhenALineMeansACharacter
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();
        }

        [Test]
        public void ThenTheyAreMeantOutOfTheParty()
        {
            m_Scripts.Members.AddHp(FakeRoster.RESERVE, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP + 10, m_Scripts.Roster.HitPoints[FakeRoster.RESERVE_RECORD]);
        }

        [Test]
        public void ThenTheyAreMeantWithoutHavingJoined()
        {
            m_Scripts.Members.AddHp(FakeRoster.TRAVELLER, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP + 10, m_Scripts.Roster.HitPoints[FakeRoster.TRAVELLER_RECORD]);
        }

        [Test]
        public void ThenNoOneElseIs()
        {
            m_Scripts.Members.AddHp(FakeRoster.RESERVE, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP, m_Scripts.Roster.HitPoints[FakeRoster.HERO_RECORD]);
        }

        [Test]
        public void ThenOneNoRecordNamesIsNoOne()
        {
            m_Scripts.Members.AddHp(FakeRoster.STRANGER, 10, 0, false);

            Assert.That(m_Scripts.Roster.HitPoints, Is.All.EqualTo(FakeRoster.HP));
        }
    }
}
