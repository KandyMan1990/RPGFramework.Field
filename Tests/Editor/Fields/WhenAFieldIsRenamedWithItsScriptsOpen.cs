using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenAFieldIsRenamedWithItsScriptsOpen
    {
        private const string KEY = "RPGFramework.Field.Tests." + nameof(WhenAFieldIsRenamedWithItsScriptsOpen);

        private SavedFieldList m_List;
        private string         m_OldPath;
        private OpenFieldCopy  m_Copy;

        [SetUp]
        public void SetUp()
        {
            m_List    = new SavedFieldList();
            m_OldPath = AssetDatabase.GetAssetPath(m_List.Town);
            m_Copy    = new OpenFieldCopy(KEY);

            m_Copy.Open(m_List.Town);
            FieldEntityBodyBuilder.CreateEntityRecord(m_Copy.Entities, "Guard");
            m_Copy.MarkChanged();

            AssetDatabase.RenameAsset(m_OldPath, "Village");
        }

        [TearDown]
        public void TearDown()
        {
            m_Copy.Close();
            m_List.Delete();
        }

        [Test]
        public void ThenItIsStillThatFieldsCopy()
        {
            Assert.AreEqual(m_List.Data.Fields[0].Prefab, m_Copy.Prefab);
        }

        [Test]
        public void ThenSavingWritesToTheListedField()
        {
            m_Copy.Save();

            Assert.IsFalse(m_Copy.HasUnsavedChanges);
            Assert.AreEqual(1, m_List.Data.Fields[0].Prefab.GetComponent<FieldEntities>().Entities.Count);
        }

        [Test]
        public void ThenSavingMakesNoSecondPrefab()
        {
            m_Copy.Save();

            Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>(m_OldPath));
        }

        [Test]
        public void ThenSavingKeepsTheNewName()
        {
            m_Copy.Save();

            CollectionAssert.AreEqual(new[] { "Village", "Cave", "Tower" }, m_List.Names());
        }

        [Test]
        public void ThenAScriptReloadStillFindsItsPrefab()
        {
            Assert.AreEqual(m_List.Data.Fields[0].Prefab, new OpenFieldCopy(KEY).Prefab);
        }
    }
}
