using NUnit.Framework;
using RPGFramework.Core.SharedTypes;
using RPGFramework.Menu.SharedTypes.Constants;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script plays a tutorial by its name's hash, and goes on once it is over.</summary>
    internal sealed class WhenATutorialIsRun
    {
        private const ulong  TUTORIAL = 0x1122334455667788UL;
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

            m_Entity = m_Field.Start(new Script().Op(FieldScriptOpCode.RunTutorial).ULong(TUTORIAL).SetByte(MARK, 1).Return());

            m_Field.Tick(m_Entity);
        }

        [Test]
        public void ThenTheMenuThatPlaysOneIsAskedFor()
        {
            Assert.AreEqual(MenuIds.Tutorial, m_Menu);
        }

        [Test]
        public void ThenItIsOpenedOnTheTutorial()
        {
            Assert.AreEqual(TUTORIAL, m_Argument);
        }

        [Test]
        public void ThenTheScriptWaitsForItToBeOver()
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
