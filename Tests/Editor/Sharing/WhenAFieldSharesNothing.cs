using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>Two fields exported, neither using anything the other does.</summary>
    internal sealed class WhenAFieldSharesNothing
    {
        private CopiedAssets m_Copied;

        [SetUp]
        public void SetUp()
        {
            m_Copied = new SharingFields()
                       .Asset("Knight.fbx", 100)
                       .Asset("Tree.fbx", 100)
                       .Field("Town", "Knight.fbx")
                       .Field("Forest", "Tree.fbx")
                       .Copied;
        }

        [Test]
        public void ThenNothingIsSaid()
        {
            Assert.IsEmpty(CopiedAssetsText.Message(m_Copied, SharingFields.NameOf));
        }

        [Test]
        public void ThenNothingIsChosen()
        {
            Assert.IsEmpty(SharedBundleChoice.Choose(m_Copied, new SharedBundle[0], SharingFields.NameOf));
        }
    }
}
