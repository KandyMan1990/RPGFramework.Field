using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEditor;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenAListedFieldIsDeleted
    {
        private SavedFieldList m_List;

        [SetUp]
        public void SetUp()
        {
            m_List = new SavedFieldList();
            m_List.Entries.Delete(1);
        }

        [TearDown]
        public void TearDown()
        {
            m_List.Delete();
        }

        [Test]
        public void ThenTheOthersStayInOrder()
        {
            CollectionAssert.AreEqual(new[] { "Town", "Tower" }, m_List.Names());
        }

        [Test]
        public void ThenUnityWritesTheListWithoutIt()
        {
            Assert.AreEqual(2, m_List.SaveAndCount());
        }

        [Test]
        public void ThenAnUndoBringsItBackWhole()
        {
            Undo.PerformUndo();

            CollectionAssert.AreEqual(new[] { "Town", "Cave", "Tower" }, m_List.Names());

            FieldDefinitionAuthoring cave = m_List.Data.Fields[1];

            CollectionAssert.AreEqual(new[] { m_List.Sheet }, cave.LocalisationSheets);
            Assert.AreEqual("Places/Cave", cave.LocationName);
            Assert.AreEqual("Wipe",        cave.ExitTransition);
            Assert.AreEqual("Iris",        cave.EntryTransition);
        }
    }
}
