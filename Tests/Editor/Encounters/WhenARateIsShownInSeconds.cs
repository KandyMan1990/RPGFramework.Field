using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Encounters
{
    /// <summary>The Encounters tab's seconds, counted as a config is made, turned back into the checks a battle takes.</summary>
    internal sealed class WhenARateIsShownInSeconds
    {
        private const float TOLERANCE    = 0.01f;
        private const int   WALKING_STEP = 2;
        private const int   RUNNING_STEP = 5;

        private FieldEncounterConfig m_Config;

        [SetUp]
        public void SetUp()
        {
            m_Config = EncounterTable.Config();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Config);
        }

        [Test]
        public void ThenWalkingTakesAboutFourteenChecks()
        {
            Assert.AreEqual(13.855f, Checks(WALKING_STEP), TOLERANCE);
        }

        [Test]
        public void ThenRunningTakesAboutNine()
        {
            Assert.AreEqual(8.649f, Checks(RUNNING_STEP), TOLERANCE);
        }

        [Test]
        public void ThenADangerStepOfEveryRollTakesOneCheck()
        {
            Assert.AreEqual(1f, Checks(FieldEncounterConfig.ROLLS), TOLERANCE);
        }

        [Test]
        public void ThenTwiceTheRateTakesHalfTheTime()
        {
            float once  = EncounterMeter.AverageSeconds(m_Config, 16, WALKING_STEP);
            float twice = EncounterMeter.AverageSeconds(m_Config, 32, WALKING_STEP);

            Assert.AreEqual(once / 2f, twice, TOLERANCE);
        }

        private float Checks(int dangerPerCheck)
        {
            return EncounterMeter.AverageSeconds(m_Config, 1, dangerPerCheck) * m_Config.ChecksPerSecondAtRateOne;
        }
    }
}
