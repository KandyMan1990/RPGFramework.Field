using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Ground
{
    /// <summary>A script's point written a fifth of a unit over the slope it is on.</summary>
    internal sealed class WhenAScriptWalksToAPointAboveTheGround
    {
        private GroundField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new GroundField(2f);
            m_Field.Surface.Steepness = 0.5f;
            m_Field.Driver.MoveTo(new Vector3(0f, 0.7f, 1f), 0f, true);
            m_Field.Tick(60);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItArrives()
        {
            Assert.IsFalse(m_Field.Driver.IsMovingToTarget);
        }

        [Test]
        public void ThenItIsOnTheGround()
        {
            Assert.That(Vector3.Distance(m_Field.Position, new Vector3(0f, 0.5f, 1f)), Is.LessThan(0.002f));
        }
    }
}
