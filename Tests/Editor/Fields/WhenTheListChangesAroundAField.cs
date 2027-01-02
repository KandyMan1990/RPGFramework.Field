using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenTheListChangesAroundAField
    {
        private const int CAVE = 1;

        private SavedFieldList m_List;
        private GameObject[]   m_Before;

        [SetUp]
        public void SetUp()
        {
            m_List   = new SavedFieldList();
            m_Before = m_List.Entries.Prefabs();
        }

        [TearDown]
        public void TearDown()
        {
            m_List.Delete();
        }

        [Test]
        public void ThenOneListedAfterItLeavesItThere()
        {
            m_List.Entries.Add(null);

            Assert.IsTrue(m_List.Entries.IsStillAt(CAVE, m_Before));
        }

        [Test]
        public void ThenOneDeletedBeforeItMovesIt()
        {
            m_List.Entries.Delete(0);

            Assert.IsFalse(m_List.Entries.IsStillAt(CAVE, m_Before));
        }

        [Test]
        public void ThenItsOwnDeletionTakesItAway()
        {
            m_List.Entries.Delete(CAVE);

            Assert.IsFalse(m_List.Entries.IsStillAt(CAVE, m_Before));
        }

        [Test]
        public void ThenADeletionLeavingNothingInItsPlaceTakesItAway()
        {
            m_List.Entries.Delete(2);

            Assert.IsFalse(m_List.Entries.IsStillAt(2, m_Before));
        }

        [Test]
        public void ThenAnotherPrefabPickedForItLeavesItThere()
        {
            m_List.Pick(CAVE, m_List.Tower);

            Assert.IsTrue(m_List.Entries.IsStillAt(CAVE, m_Before));
        }

        [Test]
        public void ThenUndoingAMoveOfItTakesItAway()
        {
            m_List.Entries.Move(CAVE, 0);
            m_Before = m_List.Entries.Prefabs();

            Undo.PerformUndo();

            Assert.IsFalse(m_List.Entries.IsStillAt(0, m_Before));
        }
    }
}
