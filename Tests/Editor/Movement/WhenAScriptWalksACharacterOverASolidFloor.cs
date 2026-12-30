using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A script walks a character to a point five ahead, on a field without ground whose flat floor is solid.</summary>
    [TestFixture(30)]
    [TestFixture(1000)]
    internal sealed class WhenAScriptWalksACharacterOverASolidFloor
    {
        private const float AHEAD = 5f;
        private const float SKIN  = 0.0101f;

        private readonly int m_FramesASecond;

        private FieldWithoutGround m_Field;

        public WhenAScriptWalksACharacterOverASolidFloor(int framesASecond)
        {
            m_FramesASecond = framesASecond;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new FieldWithoutGround();
            m_Field.AddFloor(0f, -20f, 20f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenTheyArriveAtAPointUnderIt([Values(0f, 0.002f, 0.05f, 1f)] float under)
        {
            Send(under);

            Assert.IsFalse(m_Field.Driver.IsMovingToTarget);
            Assert.AreEqual(AHEAD, m_Field.Position.z, 0.002f);
        }

        [Test]
        public void ThenTheyStandOnIt([Values(0f, 0.002f, 0.05f, 1f)] float under)
        {
            Send(under);

            Assert.That(m_Field.Position.y, Is.InRange(0f, SKIN));
        }

        [Test]
        public void ThenTheyArrivePastAKerb()
        {
            m_Field.AddKerb(2f, 0.3f);
            Send(0f);

            Assert.IsFalse(m_Field.Driver.IsMovingToTarget);
            Assert.That(m_Field.Position.y, Is.InRange(0f, SKIN));
        }

        private void Send(float under)
        {
            m_Field.Driver.MoveTo(new Vector3(0f, -under, AHEAD), 0f, true);
            m_Field.Tick(AHEAD / FieldWithoutGround.SPEED + 0.5f, m_FramesASecond);
        }
    }
}
