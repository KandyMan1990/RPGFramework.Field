using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script resting the party, followed by an instruction marking that it went on.</summary>
    internal sealed class WhenThePartyRests
    {
        private const ushort MARK = 1000;

        private TestField m_Field;
        private int       m_Rests;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();
            m_Rests = 0;

            m_Field.Vm.RequestRestParty += () => m_Rests++;

            m_Field.Run(new Script().Op(FieldScriptOpCode.RestParty).SetByte(MARK, 1).Return());
        }

        [Test]
        public void ThenItIsAskedForOnce()
        {
            Assert.AreEqual(1, m_Rests);
        }

        [Test]
        public void ThenTheScriptCarriesOn()
        {
            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }
    }
}
