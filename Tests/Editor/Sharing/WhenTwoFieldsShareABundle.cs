using System;
using NUnit.Framework;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>The player goes from one field to another that shares a bundle with it.</summary>
    internal sealed class WhenTwoFieldsShareABundle
    {
        private const ulong PARTY = 1;
        private const ulong TOWN  = 2;
        private const ulong CAVE  = 3;

        private FakeSharedBundleLoader m_Loader;
        private ISharedFieldBundles    m_Bundles;

        [SetUp]
        public void SetUp()
        {
            m_Loader  = new FakeSharedBundleLoader();
            m_Bundles = new SharedFieldBundles(m_Loader);

            m_Bundles.HoldAsync(new[] { PARTY, TOWN }).GetAwaiter().GetResult();
            m_Bundles.HoldAsync(new[] { PARTY, CAVE }).GetAwaiter().GetResult();
        }

        [Test]
        public void ThenItIsLoadedOnce()
        {
            CollectionAssert.AreEqual(new[] { "load 1", "load 2", "unload 2", "load 3" }, m_Loader.Said);
        }

        [Test]
        public void ThenItGoesWithTheLastOfThem()
        {
            m_Loader.Forget();

            m_Bundles.HoldAsync(Array.Empty<ulong>()).GetAwaiter().GetResult();

            CollectionAssert.AreEquivalent(new[] { "unload 1", "unload 3" }, m_Loader.Said);
        }

        [Test]
        public void ThenOneTakenAgainAfterItWentIsLoadedAgain()
        {
            m_Loader.Forget();

            m_Bundles.HoldAsync(new[] { TOWN }).GetAwaiter().GetResult();

            CollectionAssert.Contains(m_Loader.Said, "load 2");
        }
    }
}
