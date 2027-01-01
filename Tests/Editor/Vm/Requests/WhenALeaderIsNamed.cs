using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script naming a leader by their name's hash, followed by an instruction marking that it went on.</summary>
    internal sealed class WhenALeaderIsNamed
    {
        private const ulong  CHARACTER = 0x3333;
        private const ushort MARK      = 1000;

        private TestField m_Field;
        private ulong     m_Leader;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Leader = 1;

            m_Field.Vm.RequestSetLeader += character => m_Leader = character;
        }

        [TestCase(CHARACTER)]
        [TestCase(0UL)]
        public void ThenTheyOrNobodyIsAskedFor(ulong character)
        {
            Run(character);

            Assert.AreEqual(character, m_Leader);
        }

        [Test]
        public void ThenTheScriptCarriesOn()
        {
            Run(CHARACTER);

            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }

        private void Run(ulong character)
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.SetLeader).ULong(character).SetByte(MARK, 1).Return());
        }
    }
}
