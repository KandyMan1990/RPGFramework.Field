using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A game whose player runs unless Run is held, once the stick is tilted nine tenths of the way.</summary>
    internal sealed class WhenThePlayerRunsByDefault
    {
        private const bool ALLOWED = true;

        private FakePlayerRunStore m_Store;
        private PlayerRunRule      m_Rule;

        [SetUp]
        public void SetUp()
        {
            m_Store = new FakePlayerRunStore();
            m_Rule  = new PlayerRunRule(m_Store);
        }

        [Test]
        public void ThenAKeyRuns()
        {
            Assert.IsTrue(m_Rule.Runs(Vector2.right, false, ALLOWED));
        }

        [Test]
        public void ThenADiagonalRuns()
        {
            Assert.IsTrue(m_Rule.Runs(new Vector2(1f, 1f).normalized, false, ALLOWED));
        }

        [Test]
        public void ThenALowerRunTiltTheGameSetsRunsAtLess()
        {
            m_Store.RunTilt = 0.5f;

            Assert.IsTrue(m_Rule.Runs(new Vector2(0f, 0.6f), false, ALLOWED));
        }

        [Test]
        public void ThenRunHeldWalks()
        {
            Assert.IsFalse(m_Rule.Runs(Vector2.right, true, ALLOWED));
        }

        [Test]
        public void ThenAStickTiltedPastTheRunTiltRuns()
        {
            Assert.IsTrue(m_Rule.Runs(new Vector2(0f, 0.95f), false, ALLOWED));
        }

        [Test]
        public void ThenAStickTiltedShortOfItWalks()
        {
            Assert.IsFalse(m_Rule.Runs(new Vector2(0.5f, 0f), false, ALLOWED));
        }

        [Test]
        public void ThenAFieldHoldingThePlayerToWalkingWalks()
        {
            Assert.IsFalse(m_Rule.Runs(Vector2.right, false, false));
        }

        [Test]
        public void ThenStandingStillDoesNotRun()
        {
            Assert.IsFalse(m_Rule.Runs(Vector2.zero, false, ALLOWED));
        }
    }
}
