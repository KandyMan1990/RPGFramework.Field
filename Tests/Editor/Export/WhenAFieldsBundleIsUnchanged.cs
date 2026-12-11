using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>Two fields built from what they would be built from now, their bundles in the folder.</summary>
    internal sealed class WhenAFieldsBundleIsUnchanged
    {
        private bool[] m_ToBuild;

        [SetUp]
        public void SetUp()
        {
            BuiltFieldBundles built = new BuiltFieldBundles(new[] { "Town", "Cave" }, new[] { "a1", "b1" });

            m_ToBuild = built.ToBuild(new[] { "Town", "Cave" }, new[] { "a1", "b1" }, new[] { true, true }, false);
        }

        [Test]
        public void ThenNoneIsBuilt()
        {
            CollectionAssert.AreEqual(new[] { false, false }, m_ToBuild);
        }
    }
}
