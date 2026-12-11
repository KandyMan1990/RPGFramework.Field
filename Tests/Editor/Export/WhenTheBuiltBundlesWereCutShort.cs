using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>A record whose last line a write never finished.</summary>
    internal sealed class WhenTheBuiltBundlesWereCutShort
    {
        private bool[] m_ToBuild;

        [SetUp]
        public void SetUp()
        {
            BuiltFieldBundles read = BuiltFieldBundles.Parse("a1 Town\nb1");

            m_ToBuild = read.ToBuild(new[] { "Town", "Cave" }, new[] { "a1", "b1" }, new[] { true, true }, false);
        }

        [Test]
        public void ThenOnlyTheFieldsWhoseLinesAreWholeAreKept()
        {
            CollectionAssert.AreEqual(new[] { false, true }, m_ToBuild);
        }
    }
}
