using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script locking a character by their name's hash, followed by an instruction marking that it went on.</summary>
    internal sealed class WhenACharacterIsLocked
    {
        private const ulong  CHARACTER = 0x3333;
        private const ushort MARK      = 1000;

        private TestField m_Field;
        private ulong     m_Character;
        private bool      m_Locked;

        [SetUp]
        public void SetUp()
        {
            m_Field     = new TestField();
            m_Character = 0;
            m_Locked    = false;

            m_Field.Vm.RequestSetCharacterLocked += (character, locked) =>
            {
                m_Character = character;
                m_Locked    = locked;
            };

            m_Field.Run(new Script().Op(FieldScriptOpCode.SetCharacterLocked).ULong(CHARACTER).Sources(Source.Immediate, Source.Immediate).Bool(true).SetByte(MARK, 1).Return());
        }

        [Test]
        public void ThenTheCharacterIsAskedFor()
        {
            Assert.AreEqual(CHARACTER, m_Character);
        }

        [Test]
        public void ThenTheyAreLocked()
        {
            Assert.IsTrue(m_Locked);
        }

        [Test]
        public void ThenTheScriptCarriesOn()
        {
            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }
    }
}
