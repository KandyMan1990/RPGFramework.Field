using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script opens party select, and goes on once it has closed.</summary>
    internal sealed class WhenPartySelectIsOpened
    {
        private const ushort MARK = 1000;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;
        private int                m_Asked;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();
            m_Asked = 0;

            m_Field.Vm.RequestOpenPartySelect += () => m_Asked++;

            m_Entity = m_Field.Start(new Script().Op(FieldScriptOpCode.OpenPartySelect).SetByte(MARK, 1).Return());

            m_Field.Tick(m_Entity);
        }

        [Test]
        public void ThenTheMenuIsAskedFor()
        {
            Assert.AreEqual(1, m_Asked);
        }

        [Test]
        public void ThenTheScriptWaitsForTheNextTick()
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
