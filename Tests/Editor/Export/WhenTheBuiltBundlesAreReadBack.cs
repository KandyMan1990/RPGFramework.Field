using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>The record of two fields' bundles, one named with a space, written as text and read back.</summary>
    internal sealed class WhenTheBuiltBundlesAreReadBack
    {
        private BuiltFieldBundles m_Read;

        [SetUp]
        public void SetUp()
        {
            BuiltFieldBundles built = new BuiltFieldBundles(new[] { "Town", "Old Mine" }, new[] { "a1", "b1" });

            m_Read = BuiltFieldBundles.Parse(built.Text);
        }

        [Test]
        public void ThenEachFieldKeepsItsHash()
        {
            bool[] toBuild = m_Read.ToBuild(new[] { "Town", "Old Mine" }, new[] { "a1", "b1" }, new[] { true, true }, false);

            CollectionAssert.AreEqual(new[] { false, false }, toBuild);
        }

        [Test]
        public void ThenAFieldItDoesNotHoldIsBuilt()
        {
            bool[] toBuild = m_Read.ToBuild(new[] { "Mine" }, new[] { "b1" }, new[] { true }, false);

            CollectionAssert.AreEqual(new[] { true }, toBuild);
        }
    }
}
