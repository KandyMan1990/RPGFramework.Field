using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>
    /// Scripts opening the party menu, name entry on a character twice and a game's own menu on a character, read for
    /// the menus' editor and for the chosen names export counts.
    /// </summary>
    internal sealed class WhenFieldsOpenMenus
    {
        private static readonly string[] m_Lines =
        {
            "OPEN_MENU Party",
            "OPEN_MENU NameEntry Knight",
            "SET_BYTE $Mark 1",
            "OPEN_MENU NameEntry Knight",
            "OPEN_MENU Bestiary Archer"
        };

        private List<string>    m_Menus;
        private HashSet<string> m_Characters;

        [SetUp]
        public void SetUp()
        {
            m_Menus      = new List<string>();
            m_Characters = new HashSet<string>();

            FieldOpenedMenuNames.Read(m_Lines, m_Menus, m_Characters);
        }

        [Test]
        public void ThenEachMenuNamedIsListed()
        {
            CollectionAssert.AreEqual(new[] { "Party", "NameEntry", "Bestiary" }, m_Menus);
        }

        [Test]
        public void ThenNameEntrysCharactersAreCounted()
        {
            CollectionAssert.Contains(m_Characters, "Knight");
        }

        [Test]
        public void ThenAGamesMenuOpenedOnACharacterIsNotCounted()
        {
            CollectionAssert.DoesNotContain(m_Characters, "Archer");
        }
    }
}
