using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEditor;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenAFieldIsListed
    {
        private SavedFieldList m_List;
        private int            m_Added;

        [SetUp]
        public void SetUp()
        {
            m_List = new SavedFieldList();

            // After the only one with anything to copy, and with the file two fields long.
            m_List.Entries.Delete(2);
            m_List.SaveAndCount();
            Undo.IncrementCurrentGroup();

            m_Added = m_List.Entries.Add(m_List.Tower);
        }

        [TearDown]
        public void TearDown()
        {
            m_List.Delete();
        }

        [Test]
        public void ThenItIsLast()
        {
            CollectionAssert.AreEqual(new[] { "Town", "Cave", "Tower" }, m_List.Names());
            Assert.AreEqual(2, m_Added);
        }

        [Test]
        public void ThenItTakesNothingFromTheOneBefore()
        {
            FieldDefinitionAuthoring added = m_List.Data.Fields[m_Added];

            Assert.IsEmpty(added.LocalisationSheets);
            Assert.IsEmpty(added.LocationName);
            Assert.IsEmpty(added.ExitTransition);
            Assert.IsEmpty(added.EntryTransition);
        }

        [Test]
        public void ThenUnityWritesIt()
        {
            Assert.IsTrue(EditorUtility.IsDirty(m_List.Data));
            Assert.AreEqual(3, m_List.SaveAndCount());
        }

        [Test]
        public void ThenAnUndoTakesItOff()
        {
            Undo.PerformUndo();

            CollectionAssert.AreEqual(new[] { "Town", "Cave" }, m_List.Names());
        }
    }
}
