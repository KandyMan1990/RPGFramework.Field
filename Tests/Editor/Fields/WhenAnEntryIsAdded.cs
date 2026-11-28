using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenAnEntryIsAdded
    {
        private FieldDefinitionAuthoring m_Entry;

        [SetUp]
        public void SetUp()
        {
            m_Entry = new FieldDefinitionAuthoring();
        }

        [Test]
        public void ThenItHasNoSheets()
        {
            CollectionAssert.IsEmpty(m_Entry.LocalisationSheets);
        }

        [Test]
        public void ThenItHasNoLocationName()
        {
            Assert.AreEqual(string.Empty, m_Entry.LocationName);
        }
    }
}
