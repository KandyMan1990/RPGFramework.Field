using NUnit.Framework;

namespace RPGFramework.Field.Tests.Equipment
{
    /// <summary>REMOVE_ALL_EQUIPMENT for a character.</summary>
    internal sealed class WhenAScriptUndressesAMember
    {
        private EquipmentScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new EquipmentScripts(0, 0);
        }

        [Test]
        public void ThenTheirRecordIsUndressed()
        {
            m_Scripts.Equipment.RemoveAll(EquipmentScripts.HERO);

            Assert.AreEqual(EquipmentScripts.HERO_RECORD, m_Scripts.Worn.Undressed);
        }

        [Test]
        public void ThenACharacterNoRecordHoldsChangesNoOne()
        {
            m_Scripts.Equipment.RemoveAll(EquipmentScripts.STRANGER);

            Assert.AreEqual(-1, m_Scripts.Worn.Undressed);
        }
    }
}
