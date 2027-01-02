using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Fields
{
    /// <summary>A reload makes everything in the editor anew, so a copy made afterwards stands for the one it forgot.</summary>
    internal sealed class WhenScriptsReloadWithAFieldOpen
    {
        private const string KEY = "RPGFramework.Field.Tests." + nameof(WhenScriptsReloadWithAFieldOpen);

        private SavedFieldList m_List;
        private string         m_Path;
        private GameObject     m_Root;
        private OpenFieldCopy  m_After;

        [SetUp]
        public void SetUp()
        {
            m_List = new SavedFieldList();
            m_Path = AssetDatabase.GetAssetPath(m_List.Town);

            OpenFieldCopy before = new OpenFieldCopy(KEY);

            before.Open(m_List.Town);
            FieldEntityBodyBuilder.CreateEntityRecord(before.Entities, "Guard");
            before.MarkChanged();

            m_Root  = before.Root;
            m_After = new OpenFieldCopy(KEY);
        }

        [TearDown]
        public void TearDown()
        {
            m_After.Close();
            m_List.Delete();
        }

        [Test]
        public void ThenTheSameCopyIsFound()
        {
            Assert.IsTrue(m_After.IsOpen);
            Assert.AreSame(m_Root, m_After.Root);
            Assert.AreEqual(m_Path, m_After.Path);
        }

        [Test]
        public void ThenItsChangesAreStillThere()
        {
            Assert.AreEqual(1, m_After.Entities.Entities.Count);
        }

        [Test]
        public void ThenTheyAreStillUnsaved()
        {
            Assert.IsTrue(m_After.HasUnsavedChanges);
            Assert.IsEmpty(SavedEntities());
        }

        [Test]
        public void ThenSavingWritesThem()
        {
            m_After.Save();

            Assert.IsFalse(m_After.HasUnsavedChanges);
            Assert.AreEqual(1, SavedEntities().Length);
        }

        [Test]
        public void ThenOneSavedIsFoundWithNothingUnsaved()
        {
            m_After.Save();

            OpenFieldCopy again = new OpenFieldCopy(KEY);

            Assert.IsTrue(again.IsOpen);
            Assert.IsFalse(again.HasUnsavedChanges);
        }

        [Test]
        public void ThenOneClosedIsNotFound()
        {
            m_After.Close();

            Assert.IsFalse(new OpenFieldCopy(KEY).IsOpen);
            Assert.IsTrue(m_Root == null);
        }

        private FieldEntityRecord[] SavedEntities()
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(m_Path).GetComponent<FieldEntities>().Entities.ToArray();
        }
    }
}
