using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary><c>Everyone</c>: all who have joined, in the party or not.</summary>
    internal sealed class WhenALineMeansEveryone
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();
        }

        [Test]
        public void ThenThePartyIsMeant()
        {
            m_Scripts.Members.AddHp(ScriptMembers.EVERYONE, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP + 10, m_Scripts.Roster.HitPoints[FakeRoster.FRIEND_RECORD]);
        }

        [Test]
        public void ThenTheReserveIsMeant()
        {
            m_Scripts.Members.AddHp(ScriptMembers.EVERYONE, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP + 10, m_Scripts.Roster.HitPoints[FakeRoster.RESERVE_RECORD]);
        }

        [Test]
        public void ThenOneWhoHasNotJoinedIsNot()
        {
            m_Scripts.Members.AddHp(ScriptMembers.EVERYONE, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP, m_Scripts.Roster.HitPoints[FakeRoster.TRAVELLER_RECORD]);
        }
    }
}
