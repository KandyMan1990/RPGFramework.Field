using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>Two fields unchanged since they were built, the second's bundle gone from the folder.</summary>
    internal sealed class WhenAFieldsBundleIsMissing
    {
        private bool[] m_ToBuild;

        [SetUp]
        public void SetUp()
        {
            BuiltFieldBundles built = new BuiltFieldBundles(new[] { "Town", "Cave" }, new[] { "a1", "b1" });

            m_ToBuild = built.ToBuild(new[] { "Town", "Cave" }, new[] { "a1", "b1" }, new[] { true, false }, false);
        }

        [Test]
        public void ThenItIsBuilt()
        {
            CollectionAssert.AreEqual(new[] { false, true }, m_ToBuild);
        }
    }
}
