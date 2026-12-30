using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A script slides a character straight up, as a lift carries one, in a field without ground.</summary>
    internal sealed class WhenAScriptSlidesACharacterUp
    {
        private FieldWithoutGround m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new FieldWithoutGround();
            m_Field.Driver.MoveTo(new Vector3(0f, 2f, 0f), 0f, false);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenTheyAreStillOnTheWayUntilTheyReachItsHeight()
        {
            m_Field.Tick(0.5f, 60);

            Assert.IsTrue(m_Field.Driver.IsMovingToTarget);
            Assert.AreEqual(1.5f, m_Field.Position.y, 0.001f);
        }

        [Test]
        public void ThenTheyArrive()
        {
            m_Field.Tick(1f, 60);

            Assert.IsFalse(m_Field.Driver.IsMovingToTarget);
            Assert.AreEqual(2f, m_Field.Position.y, 0.001f);
        }
    }
}
