using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary><c>Party</c>: everyone in the party now, slot 1 of it empty.</summary>
    internal sealed class WhenALineMeansTheParty
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();
        }

        [Test]
        public void ThenTheLeaderIsMeant()
        {
            m_Scripts.Members.AddHp(ScriptMembers.PARTY, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP + 10, m_Scripts.Roster.HitPoints[FakeRoster.HERO_RECORD]);
        }

        [Test]
        public void ThenWhoeverIsPastAnEmptySlotIsMeant()
        {
            m_Scripts.Members.AddHp(ScriptMembers.PARTY, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP + 10, m_Scripts.Roster.HitPoints[FakeRoster.FRIEND_RECORD]);
        }

        [Test]
        public void ThenTheReserveIsNot()
        {
            m_Scripts.Members.AddHp(ScriptMembers.PARTY, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP, m_Scripts.Roster.HitPoints[FakeRoster.RESERVE_RECORD]);
        }
    }
}
