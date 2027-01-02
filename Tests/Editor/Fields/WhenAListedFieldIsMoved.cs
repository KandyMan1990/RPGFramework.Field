using NUnit.Framework;
using UnityEditor;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenAListedFieldIsMoved
    {
        private SavedFieldList m_List;

        [SetUp]
        public void SetUp()
        {
            m_List = new SavedFieldList();
            m_List.Entries.Move(0, 2);
        }

        [TearDown]
        public void TearDown()
        {
            m_List.Delete();
        }

        [Test]
        public void ThenItIsInItsNewPlace()
        {
            CollectionAssert.AreEqual(new[] { "Cave", "Tower", "Town" }, m_List.Names());
        }

        [Test]
        public void ThenUnityHasItToWrite()
        {
            Assert.IsTrue(EditorUtility.IsDirty(m_List.Data));
        }

        [Test]
        public void ThenAnUndoPutsItBack()
        {
            Undo.PerformUndo();

            CollectionAssert.AreEqual(new[] { "Town", "Cave", "Tower" }, m_List.Names());
        }
    }
}
