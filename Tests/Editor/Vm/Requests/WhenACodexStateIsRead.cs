using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A codex entry keeping its state, 2, at 30, read into a variable at 40.</summary>
    internal sealed class WhenACodexStateIsRead
    {
        private const ushort ENTRY  = 30;
        private const ushort RESULT = 40;

        private TestField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();

            m_Field.Memory.WriteByte(MemoryBank.Persistent, ENTRY, 2);
            m_Field.Run(new Script().Op(FieldScriptOpCode.GetCodexState).Sources(Source.Persistent, Source.Persistent).UShort(ENTRY).UShort(RESULT).Return());
        }

        [Test]
        public void ThenTheDestinationHoldsIt()
        {
            Assert.AreEqual(2, m_Field.Memory.ReadByte(MemoryBank.Persistent, RESULT));
        }

        [Test]
        public void ThenTheEntryKeepsIt()
        {
            Assert.AreEqual(2, m_Field.Memory.ReadByte(MemoryBank.Persistent, ENTRY));
        }
    }
}
