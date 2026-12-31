using NUnit.Framework;

namespace RPGFramework.Field.Tests.Equipment
{
    /// <summary>ADD_EQUIPMENT with a negative count, which takes those worn too.</summary>
    internal sealed class WhenAScriptTakesAPieceAway
    {
        private EquipmentScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new EquipmentScripts(1, 1);
        }

        [Test]
        public void ThenSoManyAreTakenFromThePartyWhole()
        {
            m_Scripts.Equipment.Add(EquipmentScripts.SWORD, -2);

            Assert.AreEqual(EquipmentScripts.SWORD, m_Scripts.Worn.TakenPiece);
            Assert.AreEqual(2, m_Scripts.Worn.TakenCount);
        }

        [Test]
        public void ThenTheLowestCountThereIsTakesAsManyAsCanBeAsked()
        {
            m_Scripts.Equipment.Add(EquipmentScripts.SWORD, int.MinValue);

            Assert.AreEqual(int.MaxValue, m_Scripts.Worn.TakenCount);
        }
    }
}
