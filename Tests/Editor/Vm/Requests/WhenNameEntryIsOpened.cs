using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script opens name entry for a character by their name's hash, and goes on once it has closed.</summary>
    internal sealed class WhenNameEntryIsOpened
    {
        private const ulong  CHARACTER = 0x8877665544332211UL;
        private const ushort MARK      = 1000;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;
        private ulong              m_Character;

        [SetUp]
        public void SetUp()
        {
            m_Field     = new TestField();
            m_Character = 0;

            m_Field.Vm.RequestOpenNameEntry += character => m_Character = character;

            m_Entity = m_Field.Start(new Script().Op(FieldScriptOpCode.OpenNameEntry).ULong(CHARACTER).SetByte(MARK, 1).Return());

            m_Field.Tick(m_Entity);
        }

        [Test]
        public void ThenTheMenuIsAskedForThatCharacter()
        {
            Assert.AreEqual(CHARACTER, m_Character);
        }

        [Test]
        public void ThenTheScriptWaitsForItToClose()
        {
            Assert.AreEqual(0, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }

        [Test]
        public void ThenTheNextTickCarriesOn()
        {
            m_Field.Tick(m_Entity);

            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }
    }
}
