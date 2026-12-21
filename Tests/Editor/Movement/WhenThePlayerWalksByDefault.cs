using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A game whose player walks unless Run is held, once the stick is tilted nine tenths of the way.</summary>
    internal sealed class WhenThePlayerWalksByDefault
    {
        private const bool ALLOWED = true;

        private PlayerRunRule m_Rule;

        [SetUp]
        public void SetUp()
        {
            m_Rule = new PlayerRunRule(new FakePlayerRunStore { RunsByDefault = false });
        }

        [Test]
        public void ThenAKeyWalks()
        {
            Assert.IsFalse(m_Rule.Runs(Vector2.right, false, ALLOWED));
        }

        [Test]
        public void ThenRunHeldRuns()
        {
            Assert.IsTrue(m_Rule.Runs(Vector2.right, true, ALLOWED));
        }

        [Test]
        public void ThenAStickTiltedShortOfTheRunTiltWalksWithRunHeld()
        {
            Assert.IsFalse(m_Rule.Runs(new Vector2(0.5f, 0f), true, ALLOWED));
        }

        [Test]
        public void ThenAFieldHoldingThePlayerToWalkingWalksWithRunHeld()
        {
            Assert.IsFalse(m_Rule.Runs(Vector2.right, true, false));
        }
    }
}
