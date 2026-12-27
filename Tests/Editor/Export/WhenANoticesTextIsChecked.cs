using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>A field listing every sheet, and a notice whose text asks for a name, a number or neither.</summary>
    internal sealed class WhenANoticesTextIsChecked
    {
        private static readonly string[] m_Keys = { FakeLineText.RECEIVED, FakeLineText.AMOUNT, FakeLineText.PLAIN, FakeLineText.MARKED_WORD, "Items/Potion" };

        [Test]
        public void ThenANameItIsNotGivenIsAProblemInEachLanguage()
        {
            CollectionAssert.AreEqual(new[]
                                      {
                                          "script shows [Notices/Received], whose text in en-GB: " + FakeLineText.NAME_PROBLEM,
                                          "script shows [Notices/Received], whose text in fr-FR: " + FakeLineText.NAME_PROBLEM
                                      },
                                      Problems("SHOW_NOTICE Notices/Received \"\" 3"));
        }

        [Test]
        public void ThenOneGivenANameIsFineBesideOneGivenNone()
        {
            Assert.AreEqual(2, Problems("SHOW_NOTICE Notices/Received \"\" 3", "SHOW_NOTICE Notices/Received Items/Potion 3").Count);
        }

        [Test]
        public void ThenItsNumberIsNoProblemAsItIsInAMessage()
        {
            CollectionAssert.IsEmpty(Problems("SHOW_NOTICE Field/Amount \"\" 3"));
            CollectionAssert.IsNotEmpty(Problems("SHOW_DIALOGUE_WINDOW 0 Field/Amount true"));
        }

        [Test]
        public void ThenNamingWhatHoldsACommandIsAProblem()
        {
            List<string> problems = Problems("SHOW_NOTICE Notices/Received Items/Marked 3");

            Assert.AreEqual(2, problems.Count, string.Join("; ", problems));
            StringAssert.Contains("naming [Items/Marked], whose own words in en-GB hold a command", problems[0]);
        }

        [Test]
        public void ThenOneNamingNothingIsFineWithoutAName()
        {
            CollectionAssert.IsEmpty(Problems("SHOW_NOTICE Field/Plain"));
        }

        private static List<string> Problems(params string[] lines)
        {
            FakeLineText text     = new FakeLineText();
            FieldTextUse use      = new FieldTextUse(new DialogueKeysShown(text, text), m_Keys, new List<string>(), m_Keys);
            List<string> problems = new List<string>();

            use.Validate(lines, "script", problems);

            return problems;
        }
    }
}
