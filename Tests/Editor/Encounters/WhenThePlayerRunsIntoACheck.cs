using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Encounters
{
    /// <summary>A second's run at a check a second, as the config is made, and a roll of 255.</summary>
    internal sealed class WhenThePlayerRunsIntoACheck
    {
        private FakeFieldEncounterStore m_Store;
        private FieldEncounterConfig    m_Config;

        [SetUp]
        public void SetUp()
        {
            m_Config = EncounterTable.OneCheckASecond();
            m_Store  = new FakeFieldEncounterStore();

            new EncounterMeter(m_Store, m_Config, Rolls.Of(255)).Walk(1f, 1f, true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Config);
        }

        [Test]
        public void ThenTheDangerRisesByFive()
        {
            Assert.AreEqual(5, m_Store.Danger);
        }
    }
}
