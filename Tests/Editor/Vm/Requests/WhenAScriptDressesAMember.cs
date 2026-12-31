using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>OPTIMISE_EQUIPMENT, which loads what it needs, so the script waits for it.</summary>
    internal sealed class WhenAScriptDressesAMember
    {
        private const ulong  HERO  = 0x1111;
        private const ushort AFTER = 200;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;
        private ulong              m_Character;
        private bool               m_Dressing;

        [SetUp]
        public void SetUp()
        {
            m_Field     = new TestField();
            m_Character = 0;
            m_Dressing  = true;

            m_Field.Vm.RequestOptimiseEquipment += OnOptimiseEquipment;
            m_Field.Vm.IsOptimisingEquipment    =  IsDressing;

            m_Entity = m_Field.Start(new Script().Op(FieldScriptOpCode.OptimiseEquipment).ULong(HERO).Count(AFTER, 1).Return());
            m_Field.Tick(m_Entity, 3);
        }

        [Test]
        public void ThenItAsksForTheCharacter()
        {
            Assert.AreEqual(HERO, m_Character);
        }

        [Test]
        public void ThenTheScriptWaitsWhileTheyAreDressed()
        {
            Assert.AreEqual(0, m_Field.CountAt(AFTER));
        }

        [Test]
        public void ThenTheScriptCarriesOnOnceTheyAre()
        {
            m_Dressing = false;
            m_Field.Tick(m_Entity, 2);

            Assert.AreEqual(1, m_Field.CountAt(AFTER));
        }

        private void OnOptimiseEquipment(ulong character)
        {
            m_Character = character;
        }

        private bool IsDressing()
        {
            return m_Dressing;
        }
    }
}
