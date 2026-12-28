using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A poisoned character asked about into a variable, for the poison and for another status.</summary>
    internal sealed class WhenTheScriptAsksAboutAStatus
    {
        private const ulong  CHARACTER = 0x3333;
        private const ulong  POISON    = 0x90150;
        private const ulong  BLIND     = 0xB11D;
        private const ushort RESULT    = 40;

        private TestField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();

            m_Field.Vm.HasCharacterStatus = (character, status) => character == CHARACTER && status == POISON;
        }

        [Test]
        public void ThenTheOneTheyHaveIsStored()
        {
            Ask(POISON);

            Assert.IsTrue(m_Field.Memory.ReadBool(MemoryBank.Persistent, RESULT));
        }

        [Test]
        public void ThenOneTheyDoNotHaveIsStoredAsNot()
        {
            m_Field.Memory.WriteBool(MemoryBank.Persistent, RESULT, true);

            Ask(BLIND);

            Assert.IsFalse(m_Field.Memory.ReadBool(MemoryBank.Persistent, RESULT));
        }

        private void Ask(ulong status)
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.GetCharacterStatus).ULong(CHARACTER).ULong(status).Sources(Source.Persistent, Source.Immediate).UShort(RESULT).Return());
        }
    }
}
