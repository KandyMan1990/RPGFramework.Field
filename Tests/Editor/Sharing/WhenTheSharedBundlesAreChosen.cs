using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>
    /// Choose For Me pressed over four fields with one bundle shared already: the author's Tiles, holding a knight that saves
    /// 300. Left copied are a shader in all four (300), a tileset in two (400) and a sound in two (10).
    /// </summary>
    internal sealed class WhenTheSharedBundlesAreChosen
    {
        private SharedBundle   m_Authors;
        private SharedBundle[] m_Existing;
        private CopiedAssets   m_Copied;
        private SharedBundle[] m_Chosen;

        [SetUp]
        public void SetUp()
        {
            m_Authors  = new SharedBundle("Tiles", new[] { "Knight.fbx" });
            m_Existing = new[] { m_Authors };

            m_Copied = new SharingFields()
                       .Asset("Knight.fbx", 100)
                       .Asset("Lit.shader", 100)
                       .Asset("Tiles.png", 400)
                       .Asset("Step.wav", 10)
                       .SharedBundle("Tiles", "Knight.fbx")
                       .Field("Town", "Knight.fbx", "Lit.shader", "Tiles.png")
                       .Field("Inn", "Knight.fbx", "Lit.shader", "Tiles.png")
                       .Field("Cave", "Knight.fbx", "Lit.shader", "Step.wav")
                       .Field("Mine", "Knight.fbx", "Lit.shader", "Step.wav")
                       .Copied;

            m_Chosen = SharedBundleChoice.Choose(m_Copied, m_Existing, SharingFields.NameOf);
        }

        [Test]
        public void ThenTheLargestSavingComesFirst()
        {
            CollectionAssert.AreEqual(new[] { "Tiles.png" }, m_Chosen[0].Assets);
            CollectionAssert.AreEqual(new[] { "Lit.shader" }, m_Chosen[1].Assets);
        }

        [Test]
        public void ThenItStopsOnceLittleIsLeft()
        {
            Assert.AreEqual(2, m_Chosen.Length);
        }

        [Test]
        public void ThenEachIsNamedForItsLargestAsset()
        {
            Assert.AreEqual("Lit", m_Chosen[1].Name);
        }

        [Test]
        public void ThenNoneTakesTheNameOfOneThereIs()
        {
            Assert.AreEqual("Tiles 2", m_Chosen[0].Name);
        }

        [Test]
        public void ThenTheAuthorsOwnAreLeftAlone()
        {
            Assert.AreEqual("Tiles", m_Authors.Name);
            CollectionAssert.AreEqual(new[] { "Knight.fbx" }, m_Authors.Assets);
        }

        [Test]
        public void ThenWhatTheAuthorsOwnSavesIsCounted()
        {
            Assert.AreEqual(300, m_Copied.Saved);
        }
    }
}
