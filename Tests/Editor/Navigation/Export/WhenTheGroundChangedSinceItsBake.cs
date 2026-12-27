using NUnit.Framework;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>A field whose floor was widened after its ground was baked.</summary>
    internal sealed class WhenTheGroundChangedSinceItsBake
    {
        private SavedGround m_Saved;
        private string      m_Before;
        private string      m_Asset;

        [SetUp]
        public void SetUp()
        {
            m_Saved = new SavedGround();

            m_Saved.Export("Field");
            m_Before = SavedGround.Contents("Field");
            m_Asset  = SavedGround.GroundOf("Field");

            m_Saved.Widen("Field");
            m_Saved.Export("Field");
        }

        [TearDown]
        public void TearDown()
        {
            m_Saved.Delete();
        }

        [Test]
        public void ThenExportBakesItAgain()
        {
            Assert.AreNotEqual(m_Before, SavedGround.Contents("Field"));
        }

        [Test]
        public void ThenItIsKeptInTheSameAsset()
        {
            Assert.AreEqual(m_Asset, SavedGround.GroundOf("Field"));
        }
    }
}
