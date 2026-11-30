using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    internal sealed class WhenItemsChange
    {
        private const ulong POTION = 0x3333;

        private TestField m_Field;
        private ulong     m_Item;
        private int       m_Count;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();
            m_Item  = 0;
            m_Count = 0;

            m_Field.Vm.RequestAddItem += (item, count) =>
                                         {
                                             m_Item  = item;
                                             m_Count = count;
                                         };
        }

        [Test]
        public void ThenAddingAsksForTheItemAndCount()
        {
            Run(2);

            Assert.AreEqual(POTION, m_Item);
            Assert.AreEqual(2, m_Count);
        }

        [Test]
        public void ThenANegativeCountAsksForThemTakenAway()
        {
            Run(-1);

            Assert.AreEqual(-1, m_Count);
        }

        private void Run(int count)
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.AddItem).ULong(POTION).Sources(Source.Immediate, Source.Immediate).Int(count).Return());
        }
    }
}
