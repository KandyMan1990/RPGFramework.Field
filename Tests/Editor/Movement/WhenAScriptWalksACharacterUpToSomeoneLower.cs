using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A script walks a character up to someone whose own place is below the solid floor, as a body made with its middle at its origin is.</summary>
    internal sealed class WhenAScriptWalksACharacterUpToSomeoneLower
    {
        private const float AHEAD = 6f;
        private const float STOP  = 1.5f;

        private FieldWithoutGround m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new FieldWithoutGround();
            m_Field.AddFloor(0f, -20f, 20f);
            m_Field.Driver.MoveTo(new Vector3(0f, -2f, AHEAD), STOP, true);
            m_Field.Tick(4f, 60);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenTheyArrive()
        {
            Assert.IsFalse(m_Field.Driver.IsMovingToTarget);
        }

        [Test]
        public void ThenTheyStopAsFarShortAsTheyWereTold()
        {
            Assert.AreEqual(AHEAD - STOP, m_Field.Position.z, 0.002f);
        }
    }
}
