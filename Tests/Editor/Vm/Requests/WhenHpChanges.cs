using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A trap in slot 0's way: 50 HP and a tenth of their maximum taken, allowed to knock them out.</summary>
    internal sealed class WhenHpChanges
    {
        private const ulong  WHO  = ScriptMembers.FIRST_SLOT;
        private const ushort MARK = 1000;

        private TestField m_Field;
        private ulong     m_Who;
        private int       m_Amount;
        private int       m_Percent;
        private bool      m_AcrossZero;

        [SetUp]
        public void SetUp()
        {
            m_Field      = new TestField();
            m_Who        = 0;
            m_Amount     = 0;
            m_Percent    = 0;
            m_AcrossZero = false;

            m_Field.Vm.RequestAddHp += OnAddHp;

            m_Field.Run(new Script().Op(FieldScriptOpCode.AddHp).ULong(WHO)
                                    .Sources(Source.Immediate, Source.Immediate).Int(-50).Int(-10)
                                    .Sources(Source.Immediate, Source.Immediate).Bool(true)
                                    .SetByte(MARK, 1)
                                    .Return());
        }

        [Test]
        public void ThenItIsAskedForWhoWasMeant()
        {
            Assert.AreEqual(WHO, m_Who);
        }

        [Test]
        public void ThenTheAmountAndThePercentageAreAskedFor()
        {
            Assert.AreEqual(-50, m_Amount);
            Assert.AreEqual(-10, m_Percent);
        }

        [Test]
        public void ThenItMayCrossZero()
        {
            Assert.IsTrue(m_AcrossZero);
        }

        [Test]
        public void ThenTheScriptCarriesOn()
        {
            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }

        private void OnAddHp(ulong who, int amount, int percent, bool acrossZero)
        {
            m_Who        = who;
            m_Amount     = amount;
            m_Percent    = percent;
            m_AcrossZero = acrossZero;
        }
    }
}
