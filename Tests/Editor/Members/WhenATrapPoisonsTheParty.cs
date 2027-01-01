using NUnit.Framework;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>SET_CHARACTER_STATUS for <c>Party</c>.</summary>
    internal sealed class WhenATrapPoisonsTheParty
    {
        private MembersScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new MembersScripts();

            m_Scripts.Members.SetStatus(ScriptMembers.PARTY, MembersScripts.POISON, true);
        }

        [Test]
        public void ThenEachOfThemHasIt()
        {
            Assert.IsTrue(m_Scripts.Members.HasStatus(FakeRoster.HERO, MembersScripts.POISON));
            Assert.IsTrue(m_Scripts.Members.HasStatus(FakeRoster.FRIEND, MembersScripts.POISON));
        }

        [Test]
        public void ThenTheReserveDoesNot()
        {
            Assert.IsFalse(m_Scripts.Members.HasStatus(FakeRoster.RESERVE, MembersScripts.POISON));
        }

        [Test]
        public void ThenItCanBeCuredAgain()
        {
            m_Scripts.Members.SetStatus(ScriptMembers.PARTY, MembersScripts.POISON, false);

            Assert.IsFalse(m_Scripts.Members.HasStatus(FakeRoster.HERO, MembersScripts.POISON));
        }

        [Test]
        public void ThenACharacterNoRecordNamesHasNone()
        {
            Assert.IsFalse(m_Scripts.Members.HasStatus(FakeRoster.STRANGER, MembersScripts.POISON));
        }
    }
}
