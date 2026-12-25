using NUnit.Framework;

namespace RPGFramework.Field.Tests.Export
{
    internal sealed class WhenAFieldAutosavesAndNamesNoMusic
    {
        private string[] m_Problems;

        [SetUp]
        public void SetUp()
        {
            m_Problems = SavingField.Problems(SavingField.Init("RETURN"), SavingField.Talk("YIELD\nAUTOSAVE\nAUTOSAVE\nRETURN"));
        }

        [Test]
        public void ThenItIsRefusedOnce()
        {
            Assert.AreEqual(1, m_Problems.Length);
        }

        [Test]
        public void ThenTheScriptThatSavesIsNamed()
        {
            StringAssert.StartsWith("Cave / 'Dragon' script [1] (OnInteraction) uses AUTOSAVE", m_Problems[0]);
        }

        [Test]
        public void ThenWhatToPutInTheInitIsSaid()
        {
            StringAssert.Contains("PLAY_MUSIC", m_Problems[0]);
            StringAssert.Contains("STOP_MUSIC", m_Problems[0]);
        }
    }
}
