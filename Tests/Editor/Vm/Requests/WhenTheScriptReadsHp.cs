using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>The party's HP read into a variable: 70,000 between them, 35 per cent of the most they can have.</summary>
    internal sealed class WhenTheScriptReadsHp
    {
        private const ushort RESULT = 40;

        private TestField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();

            m_Field.Vm.GetHp = Hp;
        }

        [Test]
        public void ThenTheHpIsStored()
        {
            Run(false);

            Assert.AreEqual(70000, m_Field.Memory.ReadInt(MemoryBank.Persistent, RESULT));
        }

        [Test]
        public void ThenThePercentageIsStoredWhereAsked()
        {
            Run(true);

            Assert.AreEqual(35, m_Field.Memory.ReadInt(MemoryBank.Persistent, RESULT));
        }

        private static int Hp(ulong who, bool percent)
        {
            if (who != ScriptMembers.PARTY)
            {
                return 0;
            }

            return percent ? 35 : 70000;
        }

        private void Run(bool percent)
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.GetHp).ULong(ScriptMembers.PARTY).Sources(Source.Immediate, Source.Persistent).Bool(percent).UShort(RESULT).Return());
        }
    }
}
