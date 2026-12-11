using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>A field added since the others were built, a bundle of its name already in the folder.</summary>
    internal sealed class WhenAFieldWasNeverBuilt
    {
        private bool[] m_ToBuild;

        [SetUp]
        public void SetUp()
        {
            BuiltFieldBundles built = new BuiltFieldBundles(new[] { "Town", "Cave" }, new[] { "a1", "b1" });

            m_ToBuild = built.ToBuild(new[] { "Town", "Cave", "Port" }, new[] { "a1", "b1", "c1" }, new[] { true, true, true }, false);
        }

        [Test]
        public void ThenItIsBuilt()
        {
            CollectionAssert.AreEqual(new[] { false, false, true }, m_ToBuild);
        }
    }
}
