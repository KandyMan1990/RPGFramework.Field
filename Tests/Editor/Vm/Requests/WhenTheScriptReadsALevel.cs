using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>The average level of everyone, 12, read into a variable.</summary>
    internal sealed class WhenTheScriptReadsALevel
    {
        private const ushort RESULT = 40;

        private TestField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();

            m_Field.Vm.GetLevel = who => who == ScriptMembers.EVERYONE ? 12 : 0;
        }

        [Test]
        public void ThenItIsStored()
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.GetLevel).ULong(ScriptMembers.EVERYONE).Sources(Source.Persistent, Source.Immediate).UShort(RESULT).Return());

            Assert.AreEqual(12, m_Field.Memory.ReadUshort(MemoryBank.Persistent, RESULT));
        }
    }
}
