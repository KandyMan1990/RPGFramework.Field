using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>GET_HP over a party of two, 100 HP of 200 each.</summary>
    internal sealed class WhenAScriptReadsHp
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();
        }

        [Test]
        public void ThenOnesIsTheirs()
        {
            Assert.AreEqual(FakeRoster.HP, m_Scripts.Members.GetHp(FakeRoster.HERO, false));
        }

        [Test]
        public void ThenSeveralAreCountedTogether()
        {
            Assert.AreEqual(2 * FakeRoster.HP, m_Scripts.Members.GetHp(ScriptMembers.PARTY, false));
        }

        [Test]
        public void ThenAPercentageIsOfTheirMaximum()
        {
            Assert.AreEqual(50, m_Scripts.Members.GetHp(FakeRoster.HERO, true));
        }

        [Test]
        public void ThenAPercentageOfSeveralIsOfTheirMaximumsTogether()
        {
            m_Scripts.Roster.HitPoints[FakeRoster.HERO_RECORD] = 0;

            Assert.AreEqual(25, m_Scripts.Members.GetHp(ScriptMembers.PARTY, true));
        }

        [Test]
        public void ThenAPercentageIsNeverNoneWhileAnyoneStands()
        {
            m_Scripts.Roster.HitPoints[FakeRoster.HERO_RECORD] = 1;

            Assert.AreEqual(1, m_Scripts.Members.GetHp(FakeRoster.HERO, true));
        }

        [Test]
        public void ThenTheKnockedOutHaveNone()
        {
            m_Scripts.Roster.HitPoints[FakeRoster.HERO_RECORD] = 0;

            Assert.AreEqual(0, m_Scripts.Members.GetHp(FakeRoster.HERO, true));
        }

        [Test]
        public void ThenNobodyHasNone()
        {
            Assert.AreEqual(0, m_Scripts.Members.GetHp(FakeRoster.STRANGER, true));
        }
    }
}
