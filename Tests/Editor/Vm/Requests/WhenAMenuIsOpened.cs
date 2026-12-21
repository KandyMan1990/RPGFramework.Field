using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script opens a menu by its name's hash, on an argument, and goes on once the menu has closed.</summary>
    internal sealed class WhenAMenuIsOpened
    {
        private const ulong  MENU     = 0x1122334455667788UL;
        private const ulong  ARGUMENT = 0x8877665544332211UL;
        private const ushort MARK     = 1000;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;
        private ulong              m_Menu;
        private ulong              m_Argument;

        [SetUp]
        public void SetUp()
        {
            m_Field    = new TestField();
            m_Menu     = 0;
            m_Argument = 0;

            m_Field.Vm.RequestOpenMenu += (menu, argument) =>
                                          {
                                              m_Menu     = menu;
                                              m_Argument = argument;
                                          };

            m_Entity = m_Field.Start(new Script().Op(FieldScriptOpCode.OpenMenu).ULong(MENU).ULong(ARGUMENT).SetByte(MARK, 1).Return());

            m_Field.Tick(m_Entity);
        }

        [Test]
        public void ThenThatMenuIsAskedFor()
        {
            Assert.AreEqual(MENU, m_Menu);
        }

        [Test]
        public void ThenItsArgumentGoesWithIt()
        {
            Assert.AreEqual(ARGUMENT, m_Argument);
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
