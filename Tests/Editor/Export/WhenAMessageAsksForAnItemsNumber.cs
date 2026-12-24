using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>
    /// A script showing a line that asks for the number an item's effect is given, which only a menu describing the item
    /// has, and one that names a word whose own text holds a command.
    /// </summary>
    internal sealed class WhenAMessageAsksForAnItemsNumber
    {
        private DialogueKeysShown m_Shown;
        private List<string>      m_Problems;

        [SetUp]
        public void SetUp()
        {
            FakeLineText text = new FakeLineText();

            m_Shown    = new DialogueKeysShown(text, text);
            m_Problems = new List<string>();
        }

        [Test]
        public void ThenItIsAProblemInEachLanguage()
        {
            m_Shown.Check(FakeLineText.AMOUNT, "script", new string[0], new string[0], m_Problems);

            CollectionAssert.AreEqual(new[]
                                      {
                                          "script shows [Field/Amount], whose text in en-GB: " + FakeLineText.AMOUNT_PROBLEM,
                                          "script shows [Field/Amount], whose text in fr-FR: " + FakeLineText.AMOUNT_PROBLEM
                                      },
                                      m_Problems);
        }

        [Test]
        public void ThenAWordHoldingACommandIsAProblemToo()
        {
            string[] keys = { FakeLineText.MARKED_WORD };

            m_Shown.Check(FakeLineText.WORDY, "script", keys, keys, m_Problems);

            Assert.AreEqual(1, m_Problems.Count);
            StringAssert.Contains("in en-GB: it names [Items/Marked], whose own words hold a command", m_Problems[0]);
        }
    }
}
