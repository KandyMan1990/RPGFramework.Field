using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>A party slot: <c>Slot0</c> the Hero, <c>Slot1</c> empty, <c>Slot2</c> the Friend.</summary>
    internal sealed class WhenALineMeansASlot
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();
        }

        [Test]
        public void ThenSlotNoughtIsTheLeader()
        {
            m_Scripts.Members.AddHp(ScriptMembers.FIRST_SLOT, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP + 10, m_Scripts.Roster.HitPoints[FakeRoster.HERO_RECORD]);
        }

        [Test]
        public void ThenAnotherSlotIsWhoeverIsInIt()
        {
            m_Scripts.Members.AddHp(ScriptMembers.FIRST_SLOT + 2, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP + 10, m_Scripts.Roster.HitPoints[FakeRoster.FRIEND_RECORD]);
        }

        [Test]
        public void ThenNoOneElseIsMeant()
        {
            m_Scripts.Members.AddHp(ScriptMembers.FIRST_SLOT + 2, 10, 0, false);

            Assert.AreEqual(FakeRoster.HP, m_Scripts.Roster.HitPoints[FakeRoster.HERO_RECORD]);
        }

        [Test]
        public void ThenAnEmptySlotIsNoOne()
        {
            m_Scripts.Members.AddHp(ScriptMembers.FIRST_SLOT + 1, 10, 0, false);

            Assert.That(m_Scripts.Roster.HitPoints, Is.All.EqualTo(FakeRoster.HP));
        }
    }
}
