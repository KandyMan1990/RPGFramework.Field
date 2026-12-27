using NUnit.Framework;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>A field exported with ground nobody has baked.</summary>
    internal sealed class WhenTheGroundWasNeverBaked
    {
        private SavedGround m_Saved;

        [SetUp]
        public void SetUp()
        {
            m_Saved = new SavedGround();

            m_Saved.Export("Field");
        }

        [TearDown]
        public void TearDown()
        {
            m_Saved.Delete();
        }

        [Test]
        public void ThenExportSavesItBesideTheField()
        {
            Assert.AreEqual("Assets/GroundTests/NavMesh-Field.asset", SavedGround.GroundOf("Field"));
        }
    }
}
