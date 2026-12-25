using NUnit.Framework;

namespace RPGFramework.Field.Tests.Export
{
    internal sealed class WhenAFieldOnlyBlocksSaving
    {
        [TestCase("SAVE_ACCESSIBILITY false")]
        [TestCase("OPEN_MENU Party")]
        public void ThenItNeedsNoMusic(string line)
        {
            CollectionAssert.IsEmpty(SavingField.Problems(SavingField.Init("RETURN"), SavingField.Talk(line + "\nRETURN")));
        }
    }
}
