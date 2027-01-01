using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script resting the party, followed by an instruction marking that it went on.</summary>
    internal sealed class WhenThePartyRests
    {
        private const ushort MARK = 1000;

        private TestField m_Field;
        private ulong     m_Who;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();
            m_Who   = 0;

            m_Field.Vm.RequestRest += who => m_Who = who;

            m_Field.Run(new Script().Op(FieldScriptOpCode.Rest).ULong(ScriptMembers.PARTY).SetByte(MARK, 1).Return());
        }

        [Test]
        public void ThenItIsAskedForThem()
        {
            Assert.AreEqual(ScriptMembers.PARTY, m_Who);
        }

        [Test]
        public void ThenTheScriptCarriesOn()
        {
            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }
    }
}
