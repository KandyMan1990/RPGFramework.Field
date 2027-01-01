using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>REST for the knocked out, poisoned Hero alone.</summary>
    internal sealed class WhenAMemberRests
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();

            m_Scripts.Roster.HitPoints[FakeRoster.HERO_RECORD] = 0;
            m_Scripts.Members.SetStatus(ScriptMembers.PARTY, MembersScripts.POISON, true);

            m_Scripts.Members.Rest(FakeRoster.HERO);
        }

        [Test]
        public void ThenTheyHaveTheirMaximumHp()
        {
            Assert.AreEqual(FakeRoster.MAXIMUM, m_Scripts.Roster.HitPoints[FakeRoster.HERO_RECORD]);
        }

        [Test]
        public void ThenTheyHaveNoStatus()
        {
            Assert.IsFalse(m_Scripts.Members.HasStatus(FakeRoster.HERO, MembersScripts.POISON));
        }

        [Test]
        public void ThenNoOneElseIsHealed()
        {
            Assert.AreEqual(FakeRoster.HP, m_Scripts.Roster.HitPoints[FakeRoster.FRIEND_RECORD]);
        }

        [Test]
        public void ThenNoOneElseIsCured()
        {
            Assert.IsTrue(m_Scripts.Members.HasStatus(FakeRoster.FRIEND, MembersScripts.POISON));
        }
    }
}
