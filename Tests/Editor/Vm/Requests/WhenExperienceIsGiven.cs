using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script giving everyone experience, and bringing a character up to a level.</summary>
    internal sealed class WhenExperienceIsGiven
    {
        private const ulong CHARACTER = 0x3333_0000_0000;

        private TestField m_Field;
        private ulong     m_Who;
        private int       m_Amount;
        private int       m_Level;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Who    = 0;
            m_Amount = 0;
            m_Level  = 0;

            m_Field.Vm.RequestAddExperience += OnAddExperience;
            m_Field.Vm.RequestRaiseLevel    += OnRaiseLevel;
        }

        [Test]
        public void ThenTheAmountIsAskedForThem()
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.AddExperience).ULong(ScriptMembers.EVERYONE).Sources(Source.Immediate, Source.Immediate).Int(500).Return());

            Assert.AreEqual(ScriptMembers.EVERYONE, m_Who);
            Assert.AreEqual(500, m_Amount);
        }

        [Test]
        public void ThenTheLevelIsAskedForThem()
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.RaiseLevel).ULong(CHARACTER).Sources(Source.Immediate, Source.Immediate).UShort(12).Return());

            Assert.AreEqual(CHARACTER, m_Who);
            Assert.AreEqual(12, m_Level);
        }

        private void OnAddExperience(ulong who, int amount)
        {
            m_Who    = who;
            m_Amount = amount;
        }

        private void OnRaiseLevel(ulong who, int level)
        {
            m_Who   = who;
            m_Level = level;
        }
    }
}
