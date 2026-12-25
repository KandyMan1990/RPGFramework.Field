using NUnit.Framework;

namespace RPGFramework.Field.Tests.Export
{
    internal sealed class WhenAnInitAutosaves
    {
        [Test]
        public void ThenItIsRefused()
        {
            string[] problems = SavingField.Problems(SavingField.Init("STOP_MUSIC\nAUTOSAVE\nRETURN"));

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("before the party is placed", problems[0]);
        }

        [Test]
        public void ThenItIsRefusedInAScriptTheInitCallsToo()
        {
            string[] problems = SavingField.Problems(SavingField.Init("STOP_MUSIC\nCALL_SCRIPT 1\nRETURN"), SavingField.Requested("AUTOSAVE\nRETURN_FROM_CALL"));

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("script [1]", problems[0]);
        }
    }
}
