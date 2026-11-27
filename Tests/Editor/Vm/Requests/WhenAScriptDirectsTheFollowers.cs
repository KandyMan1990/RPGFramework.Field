using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>An entity's script stopping or restarting its own following, resetting the followers, or joining the party up.</summary>
    internal sealed class WhenAScriptDirectsTheFollowers
    {
        private const ushort AFTER = 200;

        private TestField m_Field;
        private int       m_FollowingEntityId;
        private bool      m_Following;
        private bool      m_Reset;
        private int       m_JoiningEntityId;
        private bool      m_Joining;

        [SetUp]
        public void SetUp()
        {
            m_Field             = new TestField();
            m_FollowingEntityId = -1;
            m_Following         = true;
            m_Reset             = false;
            m_JoiningEntityId   = -1;
            m_Joining           = true;

            m_Field.Vm.RequestSetFollowing   += OnSetFollowing;
            m_Field.Vm.RequestResetFollowers += OnResetFollowers;
            m_Field.Vm.RequestJoinParty      += OnJoinParty;
            m_Field.Vm.IsPartyJoining        =  IsJoining;
        }

        [Test]
        public void ThenStoppingAsksForItsOwnEntity()
        {
            FieldEntityRuntime entity = m_Field.Run(new Script().Op(FieldScriptOpCode.SetFollowing).Sources(Source.Immediate, Source.Immediate).Bool(false).Return());

            Assert.AreEqual(entity.EntityId, m_FollowingEntityId);
            Assert.IsFalse(m_Following);
        }

        [Test]
        public void ThenFollowingAgainAsksForItsOwnEntity()
        {
            m_Following = false;

            FieldEntityRuntime entity = m_Field.Run(new Script().Op(FieldScriptOpCode.SetFollowing).Sources(Source.Immediate, Source.Immediate).Bool(true).Return());

            Assert.AreEqual(entity.EntityId, m_FollowingEntityId);
            Assert.IsTrue(m_Following);
        }

        [Test]
        public void ThenResettingAsksForTheReset()
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.ResetFollowers).Return());

            Assert.IsTrue(m_Reset);
        }

        [Test]
        public void ThenJoiningAsksForItsOwnEntity()
        {
            FieldEntityRuntime entity = m_Field.Run(new Script().Op(FieldScriptOpCode.JoinParty).Return());

            Assert.AreEqual(entity.EntityId, m_JoiningEntityId);
        }

        [Test]
        public void ThenJoiningWaitsWhileThePartyJoinsUp()
        {
            FieldEntityRuntime entity = m_Field.Start(new Script().Op(FieldScriptOpCode.JoinParty).Count(AFTER, 40).Return());

            m_Field.Tick(entity, 3);

            Assert.AreEqual(0, m_Field.CountAt(AFTER));
        }

        [Test]
        public void ThenJoiningCarriesOnOnceThePartyHasJoinedUp()
        {
            FieldEntityRuntime entity = m_Field.Start(new Script().Op(FieldScriptOpCode.JoinParty).Count(AFTER, 40).Return());

            m_Field.Tick(entity, 3);
            m_Joining = false;
            m_Field.Tick(entity, 2);

            Assert.Greater(m_Field.CountAt(AFTER), 0);
        }

        private void OnSetFollowing(int entityId, bool following)
        {
            m_FollowingEntityId = entityId;
            m_Following         = following;
        }

        private void OnResetFollowers()
        {
            m_Reset = true;
        }

        private void OnJoinParty(int entityId)
        {
            m_JoiningEntityId = entityId;
        }

        private bool IsJoining()
        {
            return m_Joining;
        }
    }
}
