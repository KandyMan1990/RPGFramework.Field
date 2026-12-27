using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>
    /// A field showing Notices/Received about Items/Potion, both in the project's sheets, and listing some of them or none.
    /// </summary>
    internal sealed class WhenANoticesSheetIsNotListed
    {
        private const string POTION = "Items/Potion";

        [Test]
        public void ThenItsTextIsAProblem()
        {
            List<string> problems = Problems(POTION);

            Assert.AreEqual(1, problems.Count, string.Join("; ", problems));
            StringAssert.Contains("[Notices/Received], which none of this field's sheets has", problems[0]);
        }

        [Test]
        public void ThenWhatItNamesIsAProblemToo()
        {
            List<string> problems = Problems(FakeLineText.RECEIVED);

            Assert.AreEqual(1, problems.Count, string.Join("; ", problems));
            StringAssert.Contains("[Items/Potion], which none of this field's sheets has", problems[0]);
        }

        [Test]
        public void ThenAFieldListingBothIsFine()
        {
            CollectionAssert.IsEmpty(Problems(FakeLineText.RECEIVED, POTION));
        }

        private static List<string> Problems(params string[] fieldKeys)
        {
            FakeLineText text     = new FakeLineText();
            FieldTextUse use      = new FieldTextUse(new DialogueKeysShown(text, text), fieldKeys, new List<string>(), new[] { FakeLineText.RECEIVED, POTION });
            List<string> problems = new List<string>();

            use.Validate(new[] { $"SHOW_NOTICE {FakeLineText.RECEIVED} {POTION} 3" }, "script", problems);

            return problems;
        }
    }
}
