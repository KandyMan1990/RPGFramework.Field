using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenAFieldIsDeletedWithItsScriptsOpen
    {
        private const string KEY = "RPGFramework.Field.Tests." + nameof(WhenAFieldIsDeletedWithItsScriptsOpen);

        private SavedFieldList m_List;
        private string         m_Path;
        private OpenFieldCopy  m_Copy;

        [SetUp]
        public void SetUp()
        {
            m_List = new SavedFieldList();
            m_Path = AssetDatabase.GetAssetPath(m_List.Town);
            m_Copy = new OpenFieldCopy(KEY);

            m_Copy.Open(m_List.Town);
            m_Copy.MarkChanged();

            AssetDatabase.DeleteAsset(m_Path);

            m_Copy.Save();
        }

        [TearDown]
        public void TearDown()
        {
            m_Copy.Close();
            m_List.Delete();
        }

        [Test]
        public void ThenSavingMakesNoPrefab()
        {
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>(m_Path));
        }

        [Test]
        public void ThenItsChangesAreStillOpenAndUnsaved()
        {
            Assert.IsTrue(m_Copy.IsOpen);
            Assert.IsTrue(m_Copy.HasUnsavedChanges);
        }
    }
}
