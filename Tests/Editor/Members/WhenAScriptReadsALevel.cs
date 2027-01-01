using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>GET_LEVEL with the Hero at 7, the Friend at 4 and the Reserve at 2.</summary>
    internal sealed class WhenAScriptReadsALevel
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();

            m_Scripts.Levels.Levels[FakeRoster.HERO_RECORD]    = 7;
            m_Scripts.Levels.Levels[FakeRoster.FRIEND_RECORD]  = 4;
            m_Scripts.Levels.Levels[FakeRoster.RESERVE_RECORD] = 2;
        }

        [Test]
        public void ThenOnesIsTheirs()
        {
            Assert.AreEqual(7, m_Scripts.Members.GetLevel(FakeRoster.HERO));
        }

        [Test]
        public void ThenSeveralIsTheirAverageRoundedDown()
        {
            Assert.AreEqual(5, m_Scripts.Members.GetLevel(ScriptMembers.PARTY));
        }

        [Test]
        public void ThenEveryoneCountsTheReserve()
        {
            Assert.AreEqual(4, m_Scripts.Members.GetLevel(ScriptMembers.EVERYONE));
        }

        [Test]
        public void ThenNobodysIsNone()
        {
            Assert.AreEqual(0, m_Scripts.Members.GetLevel(ScriptMembers.FIRST_SLOT + 1));
        }
    }
}
