using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>A field's scripts showing lines on its dialogue channels and waiting for marks in them.</summary>
    internal sealed class WhenAScriptsMarkIsChecked
    {
        private DialogueMarkUse m_Use;

        [SetUp]
        public void SetUp()
        {
            FakeLineText text = new FakeLineText();

            m_Use = new DialogueMarkUse(new DialogueMarks(text, text));
        }

        [TestCase("SHOW_DIALOGUE_WINDOW_NO_WAIT 0 " + FakeLineText.MARKED)]
        [TestCase("SHOW_DIALOGUE_WINDOW_NO_WAIT_DISMISSIBLE 0 " + FakeLineText.MARKED)]
        [TestCase("SHOW_DIALOGUE_AT_NO_WAIT 0 " + FakeLineText.MARKED + " 10 20")]
        [TestCase("SHOW_DIALOGUE_WINDOW 0 " + FakeLineText.MARKED + " true")]
        [TestCase("ASK_PLAYER_TO_MAKE_A_CHOICE $Answer 0 " + FakeLineText.MARKED + " 0 Last " + FakeLineText.PLAIN)]
        [TestCase("ASK_PLAYER_AT $Answer 0 10 20 " + FakeLineText.PLAIN + " 0 Last " + FakeLineText.PLAIN + " " + FakeLineText.MARKED)]
        public void ThenOneTheLineHasIsFine(string show)
        {
            CollectionAssert.IsEmpty(Problems(show, "WAIT_FOR_DIALOGUE_MARK 0 Slam"));
        }

        [Test]
        public void ThenOneShownByAnotherScriptIsFine()
        {
            m_Use.Read(new[] { "WAIT_FOR_DIALOGUE_MARK 0 Slam" }, "waiting");

            CollectionAssert.IsEmpty(Problems("SHOW_DIALOGUE_WINDOW_NO_WAIT 0 " + FakeLineText.MARKED));
        }

        [Test]
        public void ThenOneNoLineHasIsRefusedNamingThoseTheyHave()
        {
            string[] problems = Problems("SHOW_DIALOGUE_WINDOW_NO_WAIT 0 " + FakeLineText.MARKED, "WAIT_FOR_DIALOGUE_MARK 0 Slma");

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("{Mark Slma}", problems[0]);
            StringAssert.Contains("Their marks are Slam", problems[0]);
        }

        [Test]
        public void ThenOneOnAnotherChannelIsRefused()
        {
            string[] problems = Problems("SHOW_DIALOGUE_WINDOW_NO_WAIT 0 " + FakeLineText.MARKED, "WAIT_FOR_DIALOGUE_MARK 1 Slam");

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("channel [1]", problems[0]);
        }

        [Test]
        public void ThenOneALanguageHasLostIsRefusedNamingTheLanguage()
        {
            string[] problems = Problems("SHOW_DIALOGUE_WINDOW_NO_WAIT 0 " + FakeLineText.LOST, "WAIT_FOR_DIALOGUE_MARK 0 Bell");

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("fr-FR", problems[0]);
        }

        [Test]
        public void ThenALanguageWithNoTextYetIsLeftOut()
        {
            CollectionAssert.IsEmpty(Problems("SHOW_DIALOGUE_WINDOW_NO_WAIT 0 " + FakeLineText.UNTRANSLATED, "WAIT_FOR_DIALOGUE_MARK 0 Knock"));
        }

        [Test]
        public void ThenALineWithoutItBesideOneThatHasItIsFine()
        {
            CollectionAssert.IsEmpty(Problems("SHOW_DIALOGUE_WINDOW_NO_WAIT 0 " + FakeLineText.PLAIN,
                                              "SHOW_DIALOGUE_WINDOW_NO_WAIT 0 " + FakeLineText.MARKED,
                                              "WAIT_FOR_DIALOGUE_MARK 0 Slam"));
        }

        private string[] Problems(params string[] lines)
        {
            List<string> problems = new List<string>();

            m_Use.Read(lines, "script");
            m_Use.Validate("Field", problems);

            return problems.ToArray();
        }
    }
}
