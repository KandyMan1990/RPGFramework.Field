using NUnit.Framework;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>A field that autosaves, its music started by a script nothing runs on a load.</summary>
    internal sealed class WhenItsMusicIsInAnotherScript
    {
        [Test]
        public void ThenItIsRefused()
        {
            string[] problems = SavingField.Problems(SavingField.Init("RETURN"),
                                                     SavingField.Talk("AUTOSAVE\nCALL_SCRIPT 2\nRETURN"),
                                                     SavingField.Requested("PLAY_MUSIC Boss 0\nRETURN_FROM_CALL"));

            Assert.AreEqual(1, problems.Length);
        }
    }
}
