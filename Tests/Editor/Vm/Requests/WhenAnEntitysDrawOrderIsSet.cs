using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    internal sealed class WhenAnEntitysDrawOrderIsSet
    {
        private const ushort MARK = 1000;

        private TestField          m_Field;
        private FieldEntityRuntime m_Runner;
        private int                m_Entity;
        private int                m_Order;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Entity = -1;
            m_Order  = 0;

            m_Field.Vm.RequestSetEntityDrawOrder += OnOrder;

            m_Runner = m_Field.Run(new Script().Op(FieldScriptOpCode.SetEntityDrawOrder)
                                               .Sources(Source.Immediate, Source.Immediate).Int(-15)
                                               .SetByte(MARK, 1)
                                               .Return());
        }

        [Test]
        public void ThenItIsThisEntitysOrder()
        {
            Assert.AreEqual(m_Runner.EntityId, m_Entity);
        }

        [Test]
        public void ThenItIsTheOrderGiven()
        {
            Assert.AreEqual(-15, m_Order);
        }

        [Test]
        public void ThenTheScriptCarriesOnAtOnce()
        {
            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }

        private void OnOrder(int entityId, int order)
        {
            m_Entity = entityId;
            m_Order  = order;
        }
    }
}
