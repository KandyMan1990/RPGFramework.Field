using NUnit.Framework;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>A field exported again and again with nothing changed.</summary>
    internal sealed class WhenTheGroundIsAsItWasBaked
    {
        private SavedGround m_Saved;
        private string      m_Before;

        [SetUp]
        public void SetUp()
        {
            m_Saved = new SavedGround();

            m_Saved.Export("Field");
            m_Before = SavedGround.Contents("Field");
        }

        [TearDown]
        public void TearDown()
        {
            m_Saved.Delete();
        }

        [Test]
        public void ThenNoFileChanges()
        {
            for (int i = 0; i < 5; i++)
            {
                m_Saved.Export("Field");

                Assert.AreEqual(m_Before, SavedGround.Contents("Field"));
            }
        }
    }
}
