using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>Three fields exported, two of them drawing one character, whose model and picture are 3 MB.</summary>
    internal sealed class WhenTwoFieldsUseOneAsset
    {
        private const long MEGABYTE = 1024 * 1024;

        private CopiedAssets m_Copied;

        [SetUp]
        public void SetUp()
        {
            m_Copied = new SharingFields()
                       .Asset("Knight.png", MEGABYTE)
                       .Asset("Knight.fbx", 2 * MEGABYTE)
                       .Asset("Tree.fbx", MEGABYTE)
                       .Field("Town", "Knight.fbx", "Knight.png")
                       .Field("Cave", "Knight.fbx", "Knight.png")
                       .Field("Forest", "Tree.fbx")
                       .Copied;
        }

        [Test]
        public void ThenItIsListedOnce()
        {
            Assert.AreEqual(1, m_Copied.Rows.Length);
        }

        [Test]
        public void ThenWhatGoesWithItIsListedWithItTheLargestFirst()
        {
            CollectionAssert.AreEqual(new[] { "Knight.fbx", "Knight.png" }, m_Copied.Rows[0].Assets);
        }

        [Test]
        public void ThenItSaysHowManyFields()
        {
            StringAssert.Contains("Knight.fbx and 1 more, in 2 fields", CopiedAssetsText.Message(m_Copied, SharingFields.NameOf));
        }

        [Test]
        public void ThenSharingItSavesEveryCopyButOne()
        {
            Assert.AreEqual(3 * MEGABYTE, m_Copied.Copied);
        }
    }
}
