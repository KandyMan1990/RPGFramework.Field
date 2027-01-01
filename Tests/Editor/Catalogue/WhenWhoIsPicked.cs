using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Catalogue
{
    /// <summary>The list an author picks who from, in a game with a party of two and two characters.</summary>
    internal sealed class WhenWhoIsPicked
    {
        private static readonly string[] m_Characters = { "Hero", "Friend" };

        [Test]
        public void ThenTheWordsComeFirstThenTheSlotsThenTheCharacters()
        {
            List<string> choices = ScriptMembersText.Choices(2, m_Characters);

            Assert.That(choices, Is.EqualTo(new[] { "Party", "Everyone", "Slot0", "Slot1", "Hero", "Friend" }));
        }

        [Test]
        public void ThenTheFirstSlotIsShownAsTheLeader()
        {
            Assert.AreEqual("Slot0: the leader", ScriptMembersText.Describe("Slot0"));
        }

        [Test]
        public void ThenACharacterIsShownByName()
        {
            Assert.AreEqual("Hero", ScriptMembersText.Describe("Hero"));
        }
    }
}
