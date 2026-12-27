using NUnit.Framework;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>A copy of a field, naming the ground of the one it was copied from, widened, and both exported.</summary>
    internal sealed class WhenAFieldIsCopiedFromAnother
    {
        private SavedGround m_Saved;

        [SetUp]
        public void SetUp()
        {
            m_Saved = new SavedGround();

            m_Saved.Export("Field");
            m_Saved.Copy("Field", "Copy");
            m_Saved.Widen("Copy");
            m_Saved.Export("Field", "Copy");
        }

        [TearDown]
        public void TearDown()
        {
            m_Saved.Delete();
        }

        [Test]
        public void ThenItHasGroundOfItsOwn()
        {
            Assert.AreEqual("Assets/GroundTests/NavMesh-Copy.asset", SavedGround.GroundOf("Copy"));
        }

        [Test]
        public void ThenTheOtherKeepsIts()
        {
            Assert.AreEqual("Assets/GroundTests/NavMesh-Field.asset", SavedGround.GroundOf("Field"));
        }
    }
}
