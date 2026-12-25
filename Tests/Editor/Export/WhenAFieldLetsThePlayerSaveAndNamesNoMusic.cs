using NUnit.Framework;

namespace RPGFramework.Field.Tests.Export
{
    internal sealed class WhenAFieldLetsThePlayerSaveAndNamesNoMusic
    {
        [TestCase("SAVE_ACCESSIBILITY true")]
        [TestCase("SAVE_ACCESSIBILITY $MaySave")]
        [TestCase("OPEN_MENU Save")]
        public void ThenItIsRefusedNamingWhatAllowsIt(string line)
        {
            string[] problems = SavingField.Problems(SavingField.Init("RETURN"), SavingField.Talk(line + "\nRETURN"));

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("lets the player save", problems[0]);
        }

        [TestCase("SAVE_ACCESSIBILITY true")]
        [TestCase("OPEN_MENU Save")]
        public void ThenMusicInTheInitIsEnough(string line)
        {
            CollectionAssert.IsEmpty(SavingField.Problems(SavingField.Init("PLAY_MUSIC Cave 0\nRETURN"), SavingField.Talk(line + "\nRETURN")));
        }
    }
}
