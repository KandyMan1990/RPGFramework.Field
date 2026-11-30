using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>The party holding seven of one item and none of another, each counted into a variable.</summary>
    internal sealed class WhenTheScriptCountsAnItem
    {
        private const ulong  HELD    = 0x3333;
        private const ulong  MISSING = 0x4444;
        private const ushort RESULT  = 40;

        private TestField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();

            m_Field.Vm.GetItemCount = item => item == HELD ? 7 : 0;
        }

        [Test]
        public void ThenTheCountIsStored()
        {
            Run(HELD);

            Assert.AreEqual(7, m_Field.Memory.ReadUshort(MemoryBank.Persistent, RESULT));
        }

        [Test]
        public void ThenOneThePartyLacksStoresNone()
        {
            m_Field.Memory.WriteUshort(MemoryBank.Persistent, RESULT, 5);

            Run(MISSING);

            Assert.AreEqual(0, m_Field.Memory.ReadUshort(MemoryBank.Persistent, RESULT));
        }

        private void Run(ulong item)
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.GetItemCount).ULong(item).Sources(Source.Persistent, Source.Immediate).UShort(RESULT).Return());
        }
    }
}
