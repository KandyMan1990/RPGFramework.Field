using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script shows a line that waits for no one: its text, what it names and a number.</summary>
    internal sealed class WhenAScriptShowsANotice
    {
        private const ulong  TEXT   = 0x1122334455667788UL;
        private const ulong  POTION = 0x3333;
        private const ushort MARK   = 1000;

        private TestField m_Field;
        private ulong     m_Text;
        private ulong     m_Name;
        private int       m_Number;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Text   = 0;
            m_Name   = 0;
            m_Number = 0;

            m_Field.Vm.RequestShowNotice += (text, name, number) =>
                                            {
                                                m_Text   = text;
                                                m_Name   = name;
                                                m_Number = number;
                                            };

            FieldEntityRuntime entity = m_Field.Start(new Script().Op(FieldScriptOpCode.ShowNotice)
                                                                  .ULong(TEXT)
                                                                  .ULong(POTION)
                                                                  .Sources(Source.Immediate, Source.Immediate)
                                                                  .Int(3)
                                                                  .SetByte(MARK, 1)
                                                                  .Return());

            m_Field.Tick(entity);
        }

        [Test]
        public void ThenItIsAskedForWithItsNameAndNumber()
        {
            Assert.AreEqual(TEXT, m_Text);
            Assert.AreEqual(POTION, m_Name);
            Assert.AreEqual(3, m_Number);
        }

        [Test]
        public void ThenTheScriptCarriesOnAtOnce()
        {
            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }
    }
}
