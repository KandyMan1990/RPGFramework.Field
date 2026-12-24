using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>A script showing a line that names a potion in English and an elixir in French, both in the sheet Items.</summary>
    internal sealed class WhenALineNamesTextOfAnotherSheet
    {
        private const string POTION = "Items/Potion";
        private const string ELIXIR = "Items/Elixir";

        private FakeLineText      m_Text;
        private DialogueKeysShown m_Shown;
        private List<string>      m_Problems;

        [SetUp]
        public void SetUp()
        {
            m_Text     = new FakeLineText();
            m_Shown    = new DialogueKeysShown(m_Text, m_Text);
            m_Problems = new List<string>();
        }

        [Test]
        public void ThenAFieldListingThatSheetIsFine()
        {
            Check(FakeLineText.LINE, new[] { POTION, ELIXIR }, new[] { POTION, ELIXIR });

            CollectionAssert.IsEmpty(m_Problems);
        }

        [Test]
        public void ThenAFieldNotListingItIsToldWhichToAdd()
        {
            Check(FakeLineText.LINE, new string[0], new[] { POTION, ELIXIR });

            Assert.AreEqual(2, m_Problems.Count);
            StringAssert.Contains("add sheet Items", m_Problems[0]);
        }

        [Test]
        public void ThenOneLanguagesOwnKeyIsCheckedToo()
        {
            Check(FakeLineText.LINE, new[] { POTION }, new[] { POTION });

            Assert.AreEqual(1, m_Problems.Count);
            StringAssert.Contains(ELIXIR, m_Problems[0]);
            StringAssert.Contains("no sheet has", m_Problems[0]);
        }

        [Test]
        public void ThenALineNamingNoneIsFine()
        {
            Check(FakeLineText.PLAIN, new string[0], new string[0]);

            CollectionAssert.IsEmpty(m_Problems);
        }

        [Test]
        public void ThenALineShownTwiceIsReadOnce()
        {
            Check(FakeLineText.LINE, new[] { POTION, ELIXIR }, new[] { POTION, ELIXIR });

            int read = m_Text.Read;

            Check(FakeLineText.LINE, new[] { POTION, ELIXIR }, new[] { POTION, ELIXIR });

            Assert.AreEqual(read, m_Text.Read);
        }

        private void Check(string line, string[] fieldKeys, string[] projectKeys)
        {
            m_Shown.Check(line, "script", fieldKeys, projectKeys, m_Problems);
        }
    }
}
