using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>Two fields sharing nearly all they have in common, a small sound left copied.</summary>
    internal sealed class WhenLittleIsLeftToShare
    {
        private CopiedAssets m_Copied;

        [SetUp]
        public void SetUp()
        {
            m_Copied = new SharingFields()
                       .Asset("Knight.fbx", 1000)
                       .Asset("Step.wav", 10)
                       .SharedBundle("Party", "Knight.fbx")
                       .Field("Town", "Knight.fbx", "Step.wav")
                       .Field("Cave", "Knight.fbx", "Step.wav")
                       .Copied;
        }

        [Test]
        public void ThenExportSaysNothing()
        {
            Assert.IsEmpty(CopiedAssetsText.Message(m_Copied, SharingFields.NameOf));
        }

        [Test]
        public void ThenChoosingAgainMakesNoBundle()
        {
            Assert.IsEmpty(SharedBundleChoice.Choose(m_Copied, new SharedBundle[0], SharingFields.NameOf));
        }

        [Test]
        public void ThenItIsStillListed()
        {
            Assert.AreEqual("Step.wav", m_Copied.Rows[0].Assets[0]);
        }
    }
}
