using NUnit.Framework;

namespace RPGFramework.Field.Tests.Equipment
{
    /// <summary>GET_EQUIPMENT_COUNT for a sword, two carried and three worn.</summary>
    internal sealed class WhenAScriptAsksHowManyThereAre
    {
        [Test]
        public void ThenThoseCarriedAreCounted()
        {
            EquipmentScripts scripts = new EquipmentScripts(2, 3);

            Assert.AreEqual(2, scripts.Equipment.GetCount(EquipmentScripts.SWORD, false));
        }

        [Test]
        public void ThenThoseWornAreCountedWhereAsked()
        {
            EquipmentScripts scripts = new EquipmentScripts(2, 3);

            Assert.AreEqual(5, scripts.Equipment.GetCount(EquipmentScripts.SWORD, true));
        }

        [Test]
        public void ThenMoreThanAVariableHoldsIsItsMost()
        {
            EquipmentScripts scripts = new EquipmentScripts(ushort.MaxValue, 3);

            Assert.AreEqual(ushort.MaxValue, scripts.Equipment.GetCount(EquipmentScripts.SWORD, true));
        }
    }
}
