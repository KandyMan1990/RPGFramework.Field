using NUnit.Framework;
using RPGFramework.Field.Editor;
using RPGFramework.Hashing;
using UnityEditor;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>Two fields drawing with one material, which a shared bundle holds.</summary>
    internal sealed class WhenAnAssetIsShared
    {
        private SavedFields  m_Fields;
        private SharedBundle m_Bundle;
        private FieldSharing m_Sharing;

        [OneTimeSetUp]
        public void SetUp()
        {
            m_Fields  = new SavedFields();
            m_Bundle  = new SharedBundle("Party", new[] { m_Fields.Material });
            m_Sharing = new FieldSharing(new[] { m_Fields.Town, m_Fields.Cave }, new[] { m_Bundle }, EditorUserBuildSettings.activeBuildTarget);
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            m_Fields.Delete();
        }

        [Test]
        public void ThenNoFieldHoldsItOrWhatOnlyItNeeds()
        {
            BundledAssets town = new BundledAssetReader(EditorUserBuildSettings.activeBuildTarget, new[] { m_Bundle }).Field(m_Fields.Town);

            CollectionAssert.IsEmpty(town.Holds);
        }

        [Test]
        public void ThenWhatOnlyItNeedsIsInItsBundle()
        {
            BundledAssets party = new BundledAssetReader(EditorUserBuildSettings.activeBuildTarget, new[] { m_Bundle }).Shared(m_Bundle);

            CollectionAssert.AreEquivalent(new[] { m_Fields.Material, m_Fields.Picture, m_Fields.Shader }, party.Holds);
        }

        [Test]
        public void ThenEachFieldNamesTheBundle()
        {
            CollectionAssert.AreEqual(new[] { Fnv1a64.Hash("Party") }, m_Sharing.BundlesOf(0));
            CollectionAssert.AreEqual(new[] { Fnv1a64.Hash("Party") }, m_Sharing.BundlesOf(1));
        }

        [Test]
        public void ThenTheBundleSaysHowManyFieldsUseIt()
        {
            Assert.AreEqual(2, m_Sharing.FieldsUsing(m_Bundle));
        }

        [Test]
        public void ThenAFieldIsBuiltAgainOnceItIsInAnother()
        {
            SharedBundle town  = new SharedBundle("Town", new[] { m_Fields.Material });
            FieldSharing moved = new FieldSharing(new[] { m_Fields.Town, m_Fields.Cave }, new[] { town }, EditorUserBuildSettings.activeBuildTarget);

            Assert.AreNotEqual(m_Sharing.TakenFrom(0), moved.TakenFrom(0));
        }
    }
}
