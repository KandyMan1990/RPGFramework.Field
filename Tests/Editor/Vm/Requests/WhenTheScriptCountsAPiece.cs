using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>The party carrying two of a sword and wearing three more, counted into a variable.</summary>
    internal sealed class WhenTheScriptCountsAPiece
    {
        private const ulong  SWORD  = 0x3333;
        private const ushort RESULT = 40;

        private TestField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();

            m_Field.Vm.GetEquipmentCount = Count;
        }

        [Test]
        public void ThenThoseCarriedAreStored()
        {
            Run(false);

            Assert.AreEqual(2, m_Field.Memory.ReadUshort(MemoryBank.Persistent, RESULT));
        }

        [Test]
        public void ThenThoseWornAreStoredWithThemWhereAsked()
        {
            Run(true);

            Assert.AreEqual(5, m_Field.Memory.ReadUshort(MemoryBank.Persistent, RESULT));
        }

        private static int Count(ulong piece, bool worn)
        {
            if (piece != SWORD)
            {
                return 0;
            }

            return worn ? 5 : 2;
        }

        private void Run(bool worn)
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.GetEquipmentCount).ULong(SWORD).Sources(Source.Immediate, Source.Persistent).Bool(worn).UShort(RESULT).Return());
        }
    }
}
