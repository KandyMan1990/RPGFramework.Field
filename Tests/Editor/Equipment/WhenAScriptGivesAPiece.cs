using NUnit.Framework;

namespace RPGFramework.Field.Tests.Equipment
{
    /// <summary>ADD_EQUIPMENT with two of a sword.</summary>
    internal sealed class WhenAScriptGivesAPiece
    {
        private EquipmentScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new EquipmentScripts(0, 0);

            m_Scripts.Equipment.Add(EquipmentScripts.SWORD, 2);
        }

        [Test]
        public void ThenThePartyCarriesThem()
        {
            Assert.AreEqual(EquipmentScripts.SWORD, m_Scripts.Carried.AddedPiece);
            Assert.AreEqual(2, m_Scripts.Carried.AddedCount);
        }

        [Test]
        public void ThenNoneAreTakenAway()
        {
            Assert.AreEqual(0, m_Scripts.Worn.TakenCount);
        }
    }
}
