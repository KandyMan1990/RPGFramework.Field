using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>Two fields unchanged since they were built, their bundles in the folder, asked to be built afresh.</summary>
    internal sealed class WhenEveryFieldIsRebuilt
    {
        private bool[] m_ToBuild;

        [SetUp]
        public void SetUp()
        {
            BuiltFieldBundles built = new BuiltFieldBundles(new[] { "Town", "Cave" }, new[] { "a1", "b1" });

            m_ToBuild = built.ToBuild(new[] { "Town", "Cave" }, new[] { "a1", "b1" }, new[] { true, true }, true);
        }

        [Test]
        public void ThenEachIsBuilt()
        {
            CollectionAssert.AreEqual(new[] { true, true }, m_ToBuild);
        }
    }
}
