using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A codex entry keeping its state at 30, set by number and from a variable at 31.</summary>
    internal sealed class WhenACodexStateIsSet
    {
        private const ushort ENTRY = 30;
        private const ushort STATE = 31;

        private TestField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();
        }

        [Test]
        public void ThenTheEntrysByteHoldsIt()
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.SetCodexState).Sources(Source.Persistent, Source.Immediate).UShort(ENTRY).Byte(2).Return());

            Assert.AreEqual(2, m_Field.Memory.ReadByte(MemoryBank.Persistent, ENTRY));
        }

        [Test]
        public void ThenAStateFromAVariableIsWritten()
        {
            m_Field.Memory.WriteByte(MemoryBank.Persistent, STATE, 3);

            m_Field.Run(new Script().Op(FieldScriptOpCode.SetCodexState).Sources(Source.Persistent, Source.Persistent).UShort(ENTRY).UShort(STATE).Return());

            Assert.AreEqual(3, m_Field.Memory.ReadByte(MemoryBank.Persistent, ENTRY));
        }

        [Test]
        public void ThenALowerStateIsWrittenToo()
        {
            m_Field.Memory.WriteByte(MemoryBank.Persistent, ENTRY, 2);

            m_Field.Run(new Script().Op(FieldScriptOpCode.SetCodexState).Sources(Source.Persistent, Source.Immediate).UShort(ENTRY).Byte(1).Return());

            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, ENTRY));
        }
    }
}
