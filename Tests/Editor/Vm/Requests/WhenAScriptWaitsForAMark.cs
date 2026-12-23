using System;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using RPGFramework.Hashing;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script waits for a message to type as far as {Mark Slam}, the field saying when it has.</summary>
    internal sealed class WhenAScriptWaitsForAMark
    {
        private const byte   CHANNEL = 2;
        private const ushort AFTER   = 200;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;
        private int                m_Channel;
        private ulong              m_Mark;
        private bool               m_Passed;

        [SetUp]
        public void SetUp()
        {
            m_Field   = new TestField();
            m_Channel = -1;
            m_Mark    = 0;
            m_Passed  = false;

            m_Field.Vm.StartWaitingForDialogueMark = Wait;

            byte[] wait = FieldScriptCompiler.Compile($"WAIT_FOR_DIALOGUE_MARK {CHANNEL} Slam");

            m_Entity = m_Field.Start(new Script().Bytes(wait).Count(AFTER, 40).Return());
            m_Field.Tick(m_Entity, 3);
        }

        [Test]
        public void ThenTheFieldIsAskedForThatMarkOnThatChannel()
        {
            Assert.AreEqual(CHANNEL, m_Channel);
            Assert.AreEqual(Fnv1a64.Hash("Slam"), m_Mark);
        }

        [Test]
        public void ThenItWaitsUntilTheTypingPassesIt()
        {
            Assert.AreEqual(0, m_Field.CountAt(AFTER));
        }

        [Test]
        public void ThenItCarriesOnOnceTheTypingHas()
        {
            m_Passed = true;
            m_Field.Tick(m_Entity, 2);

            Assert.Greater(m_Field.CountAt(AFTER), 0);
        }

        private Func<bool> Wait(byte channel, ulong mark)
        {
            m_Channel = channel;
            m_Mark    = mark;

            return HasPassed;
        }

        private bool HasPassed()
        {
            return m_Passed;
        }
    }
}
