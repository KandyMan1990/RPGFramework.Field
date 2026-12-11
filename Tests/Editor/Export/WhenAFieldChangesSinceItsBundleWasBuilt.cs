using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>Two fields built, the second built now from something else.</summary>
    internal sealed class WhenAFieldChangesSinceItsBundleWasBuilt
    {
        private bool[] m_ToBuild;

        [SetUp]
        public void SetUp()
        {
            BuiltFieldBundles built = new BuiltFieldBundles(new[] { "Town", "Cave" }, new[] { "a1", "b1" });

            m_ToBuild = built.ToBuild(new[] { "Town", "Cave" }, new[] { "a1", "b2" }, new[] { true, true }, false);
        }

        [Test]
        public void ThenOnlyItIsBuilt()
        {
            CollectionAssert.AreEqual(new[] { false, true }, m_ToBuild);
        }
    }
}
