using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A script walks a character to a point two up, in a field without ground where the way there is only drawn.</summary>
    internal sealed class WhenAScriptWalksACharacterToAPointAbove
    {
        private const float HEIGHT = 2f;
        private const float AHEAD  = 6f;

        private FieldWithoutGround m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new FieldWithoutGround();
            m_Field.Driver.MoveTo(new Vector3(0f, HEIGHT, AHEAD), 0f, true);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenTheyClimbAsTheyGo()
        {
            m_Field.Tick(1f, 60);

            Assert.AreEqual(m_Field.Position.z * HEIGHT / AHEAD, m_Field.Position.y, 0.001f);
        }

        [Test]
        public void ThenTheyGoAtTheirOwnSpeedAlongTheGround()
        {
            m_Field.Tick(1f, 60);

            Assert.AreEqual(FieldWithoutGround.SPEED, m_Field.Position.z, 0.001f);
        }

        [Test]
        public void ThenTheyArriveAtItsHeight()
        {
            m_Field.Tick(3f, 60);

            Assert.IsFalse(m_Field.Driver.IsMovingToTarget);
            Assert.AreEqual(HEIGHT, m_Field.Position.y, 0.001f);
        }
    }
}
