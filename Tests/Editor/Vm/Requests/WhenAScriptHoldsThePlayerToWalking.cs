using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script letting the player run or holding them to walking, which the field keeps on its context.</summary>
    internal sealed class WhenAScriptHoldsThePlayerToWalking
    {
        private const ushort MARK = 1000;

        private TestField    m_Field;
        private FieldContext m_Context;

        [SetUp]
        public void SetUp()
        {
            m_Field   = new TestField();
            m_Context = new FieldContext(m_Field.Vm, new FieldEntityRuntime[0], new byte[0], new byte[0], new FieldLayerState[0], 0);

            m_Field.Vm.RequestSetRunningEnabled += m_Context.SetRunningEnabled;
        }

        [Test]
        public void ThenAFieldStartsWithRunningAllowed()
        {
            Assert.IsTrue(m_Context.RunningEnabled);
        }

        [Test]
        public void ThenOneCanStopIt()
        {
            Switch(false);

            Assert.IsFalse(m_Context.RunningEnabled);
        }

        [Test]
        public void ThenOneCanAllowItAgain()
        {
            Switch(false);
            Switch(true);

            Assert.IsTrue(m_Context.RunningEnabled);
        }

        [Test]
        public void ThenTheScriptCarriesOn()
        {
            Switch(false);

            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }

        private void Switch(bool enabled)
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.SetRunningEnabled).Sources(Source.Immediate, Source.Immediate).Bool(enabled).SetByte(MARK, 1).Return());
        }
    }
}
