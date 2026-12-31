using System;
using System.Threading.Tasks;
using NUnit.Framework;

namespace RPGFramework.Field.Tests.Equipment
{
    /// <summary>OPTIMISE_EQUIPMENT for a character, by the game's own optimiser, the equipment database loaded for it.</summary>
    internal sealed class WhenAScriptDressesAMember
    {
        private EquipmentScripts m_Scripts;

        [SetUp]
        public void SetUp()
        {
            m_Scripts = new EquipmentScripts(0, 0);
        }

        [Test]
        public void ThenItIsBeingDoneWhileTheDatabaseLoads()
        {
            Task dressing = m_Scripts.Equipment.OptimiseAsync(EquipmentScripts.HERO);

            Assert.IsTrue(m_Scripts.Equipment.IsOptimising);
            Assert.AreEqual(-1, m_Scripts.Optimiser.Dressed);
            Assert.IsFalse(dressing.IsCompleted);
        }

        [Test]
        public void ThenTheGamesOptimiserDressesTheirRecord()
        {
            Dress();

            Assert.AreEqual(EquipmentScripts.HERO_RECORD, m_Scripts.Optimiser.Dressed);
            Assert.AreSame(m_Scripts.Database, m_Scripts.Optimiser.Equipment);
        }

        [Test]
        public void ThenItIsDone()
        {
            Dress();

            Assert.IsFalse(m_Scripts.Equipment.IsOptimising);
        }

        [Test]
        public void ThenTheDatabaseIsLetGo()
        {
            Dress();

            Assert.IsTrue(m_Scripts.Database.IsDisposed);
        }

        [Test]
        public void ThenACharacterNoRecordHoldsIsDoneAtOnce()
        {
            Task dressing = m_Scripts.Equipment.OptimiseAsync(EquipmentScripts.STRANGER);

            Assert.IsTrue(dressing.IsCompletedSuccessfully);
            Assert.IsFalse(m_Scripts.Equipment.IsOptimising);
        }

        [Test]
        public void ThenADatabaseThatDoesNotLoadHoldsNoScript()
        {
            Task dressing = m_Scripts.Equipment.OptimiseAsync(EquipmentScripts.HERO);

            m_Scripts.Database.FailToLoad();

            Assert.IsFalse(m_Scripts.Equipment.IsOptimising);
            Assert.IsNotNull(dressing.Exception);
            Assert.IsNotNull(dressing.Exception.InnerException as InvalidOperationException);
        }

        private void Dress()
        {
            Task dressing = m_Scripts.Equipment.OptimiseAsync(EquipmentScripts.HERO);

            m_Scripts.Database.FinishLoading();

            Assert.IsTrue(dressing.IsCompletedSuccessfully);
        }
    }
}
