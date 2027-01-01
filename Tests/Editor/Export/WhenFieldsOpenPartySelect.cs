using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>Scripts opening party select for the party being played, for two and for three, and a shop.</summary>
    internal sealed class WhenFieldsOpenPartySelect
    {
        [Test]
        public void ThenTheMostPartiesAreFound()
        {
            string[] lines = { "OPEN_MENU PartySelect", "OPEN_MENU PartySelect 3", "OPEN_MENU PartySelect 2", "RETURN" };

            Assert.AreEqual(3, FieldOpenedMenuNames.MostPartiesIn(lines));
        }

        [Test]
        public void ThenOpenedForThePartyBeingPlayedItIsNone()
        {
            string[] lines = { "OPEN_MENU PartySelect", "OPEN_MENU PartySelect 0", "OPEN_MENU Counter 7" };

            Assert.AreEqual(0, FieldOpenedMenuNames.MostPartiesIn(lines));
        }
    }
}
