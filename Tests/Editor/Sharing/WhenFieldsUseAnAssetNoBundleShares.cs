using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEditor;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>A field drawing with a material, its picture and its shader, none of them shared.</summary>
    internal sealed class WhenFieldsUseAnAssetNoBundleShares
    {
        private SavedFields   m_Fields;
        private BundledAssets m_Town;

        [OneTimeSetUp]
        public void SetUp()
        {
            m_Fields = new SavedFields();
            m_Town   = new BundledAssetReader(EditorUserBuildSettings.activeBuildTarget, new SharedBundle[0]).Field(m_Fields.Town);
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            m_Fields.Delete();
        }

        [Test]
        public void ThenItsBundleHoldsEverythingItUses()
        {
            CollectionAssert.AreEquivalent(new[] { m_Fields.Material, m_Fields.Picture, m_Fields.Shader }, m_Town.Holds);
        }

        [Test]
        public void ThenTheFieldItselfIsLeftOut()
        {
            CollectionAssert.AreEqual(m_Town.Holds, m_Town.Uses);
        }
    }
}
