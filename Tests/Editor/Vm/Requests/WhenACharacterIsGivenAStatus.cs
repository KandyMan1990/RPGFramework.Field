using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script giving a character a status, each by its name's hash, followed by an instruction marking that it went on.</summary>
    internal sealed class WhenACharacterIsGivenAStatus
    {
        private const ulong  CHARACTER = 0x3333;
        private const ulong  STATUS    = 0x90150;
        private const ushort MARK      = 1000;

        private TestField m_Field;
        private ulong     m_Character;
        private ulong     m_Status;
        private bool      m_On;

        [SetUp]
        public void SetUp()
        {
            m_Field     = new TestField();
            m_Character = 0;
            m_Status    = 0;
            m_On        = false;

            m_Field.Vm.RequestSetCharacterStatus += (character, status, on) =>
            {
                m_Character = character;
                m_Status    = status;
                m_On        = on;
            };

            m_Field.Run(new Script().Op(FieldScriptOpCode.SetCharacterStatus).ULong(CHARACTER).ULong(STATUS).Sources(Source.Immediate, Source.Immediate).Bool(true).SetByte(MARK, 1).Return());
        }

        [Test]
        public void ThenTheCharacterIsAskedFor()
        {
            Assert.AreEqual(CHARACTER, m_Character);
        }

        [Test]
        public void ThenTheStatusIsAskedFor()
        {
            Assert.AreEqual(STATUS, m_Status);
        }

        [Test]
        public void ThenTheyAreGivenIt()
        {
            Assert.IsTrue(m_On);
        }

        [Test]
        public void ThenTheScriptCarriesOn()
        {
            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }
    }
}
