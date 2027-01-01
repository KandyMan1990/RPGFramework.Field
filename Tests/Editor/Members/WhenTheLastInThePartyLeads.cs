using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>The Friend, in the party's last slot, leading it from there: <c>Slot0</c> is the Friend and <c>Slot1</c> the Hero.</summary>
    internal sealed class WhenTheLastInThePartyLeads
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();

            m_Scripts.Roster.LeadingSlot = 2;
        }

        [TestCase(0, FakeRoster.FRIEND_RECORD)]
        [TestCase(1, FakeRoster.HERO_RECORD)]
        public void ThenSlotsAreCountedFromThem(int slot, int record)
        {
            m_Scripts.Members.AddHp(ScriptMembers.FIRST_SLOT + (ulong)slot, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP + 10, m_Scripts.Roster.HitPoints[record]);
        }

        [Test]
        public void ThenTheEmptySlotIsAfterTheHeros()
        {
            m_Scripts.Members.AddHp(ScriptMembers.FIRST_SLOT + 2, 10, 0, false);

            Assert.That(m_Scripts.Roster.HitPoints, Is.All.EqualTo(FakeRoster.HP));
        }
    }
}
