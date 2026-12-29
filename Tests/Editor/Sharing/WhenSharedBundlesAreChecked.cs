using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEditor;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>Shared bundles an author has listed, checked before a build.</summary>
    internal sealed class WhenSharedBundlesAreChecked
    {
        private SavedFields m_Assets;
        private string[]    m_Fields;

        [OneTimeSetUp]
        public void SetUp()
        {
            m_Assets = new SavedFields();
            m_Fields = new[] { AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m_Assets.Town)) };
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            m_Assets.Delete();
        }

        [Test]
        public void ThenBundlesOfDifferentAssetsAreRight()
        {
            CollectionAssert.IsEmpty(Problems(new SharedBundle("Party", new[] { m_Assets.Material }), new SharedBundle("Town", new[] { m_Assets.Picture })));
        }

        [Test]
        public void ThenAnAssetInTwoIsRefused()
        {
            StringAssert.Contains("Party and Town", Only(new SharedBundle("Party", new[] { m_Assets.Material }), new SharedBundle("Town", new[] { m_Assets.Material })));
        }

        [Test]
        public void ThenTwoOfOneNameAreRefused()
        {
            StringAssert.Contains("named Party", Only(new SharedBundle("Party", new[] { m_Assets.Material }), new SharedBundle("Party", new[] { m_Assets.Picture })));
        }

        [Test]
        public void ThenOneWithNoNameIsRefused()
        {
            StringAssert.Contains("no name", Only(new SharedBundle(string.Empty, new[] { m_Assets.Material })));
        }

        [Test]
        public void ThenADeletedAssetIsRefused()
        {
            StringAssert.Contains("deleted", Only(new SharedBundle("Party", new[] { "0123456789abcdef0123456789abcdef" })));
        }

        [Test]
        public void ThenAFieldIsRefused()
        {
            StringAssert.Contains("is a field", Only(new SharedBundle("Party", new[] { m_Fields[0] })));
        }

        private string Only(params SharedBundle[] bundles)
        {
            string[] problems = Problems(bundles);

            Assert.AreEqual(1, problems.Length);

            return problems[0];
        }

        private string[] Problems(params SharedBundle[] bundles) => SharedBundleCheck.Problems(bundles, m_Fields);
    }
}
