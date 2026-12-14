using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script allowing party select, then blocking it, followed by an instruction marking that it went on.</summary>
    internal sealed class WhenPartySelectIsAllowed
    {
        private const ushort MARK = 1000;

        private TestField m_Field;
        private int       m_Asked;
        private bool      m_Enabled;

        [SetUp]
        public void SetUp()
        {
            m_Field   = new TestField();
            m_Asked   = 0;
            m_Enabled = false;

            m_Field.Vm.RequestSetPartySelectEnabled += enabled =>
            {
                m_Asked++;
                m_Enabled = enabled;
            };

            Allow(true);
        }

        [Test]
        public void ThenTheModuleIsTold()
        {
            Assert.AreEqual(1, m_Asked);
            Assert.IsTrue(m_Enabled);
        }

        [Test]
        public void ThenItCanBeBlockedAgain()
        {
            Allow(false);

            Assert.IsFalse(m_Enabled);
        }

        [Test]
        public void ThenTheScriptCarriesOn()
        {
            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }

        private void Allow(bool enabled)
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.PartySelectAccessibility).Sources(Source.Immediate, Source.Immediate).Bool(enabled).SetByte(MARK, 1).Return());
        }
    }
}
