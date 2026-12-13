using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script opens a shop by its name's hash, and goes on once the shop has closed.</summary>
    internal sealed class WhenAShopIsOpened
    {
        private const ulong  SHOP = 0x8877665544332211UL;
        private const ushort MARK = 1000;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;
        private ulong              m_Shop;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();
            m_Shop  = 0;

            m_Field.Vm.RequestOpenShop += shop => m_Shop = shop;

            m_Entity = m_Field.Start(new Script().Op(FieldScriptOpCode.OpenShop).ULong(SHOP).SetByte(MARK, 1).Return());

            m_Field.Tick(m_Entity);
        }

        [Test]
        public void ThenTheShopIsAskedFor()
        {
            Assert.AreEqual(SHOP, m_Shop);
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
