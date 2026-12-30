using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A script walks a character on a solid slope two high, in a field without ground, its points written on the slope or the floor.</summary>
    [TestFixture(10f, 30)]
    [TestFixture(10f, 1000)]
    [TestFixture(30f, 30)]
    [TestFixture(30f, 1000)]
    [TestFixture(45f, 30)]
    [TestFixture(45f, 1000)]
    internal sealed class WhenAScriptWalksACharacterOnARamp
    {
        private const float HEIGHT = 2f;
        private const float FOOT   = 2f;

        private readonly float m_Degrees;
        private readonly int   m_FramesASecond;

        private FieldWithoutGround m_Field;
        private float              m_Top;

        public WhenAScriptWalksACharacterOnARamp(float degrees, int framesASecond)
        {
            m_Degrees       = degrees;
            m_FramesASecond = framesASecond;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new FieldWithoutGround();
            m_Field.AddFloor(0f, -20f, FOOT);

            m_Top = m_Field.AddRamp(FOOT, HEIGHT, m_Degrees);

            m_Field.AddFloor(HEIGHT, m_Top, m_Top + 20f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenTheyArriveHalfWayUp()
        {
            Send(HEIGHT * 0.5f, (FOOT + m_Top) * 0.5f);

            Assert.IsFalse(m_Field.Driver.IsMovingToTarget);
        }

        [Test]
        public void ThenTheyArriveAtItsTop()
        {
            Send(HEIGHT, m_Top + 1f);

            Assert.IsFalse(m_Field.Driver.IsMovingToTarget);
            Assert.AreEqual(HEIGHT, m_Field.Position.y, 0.011f);
        }

        [Test]
        public void ThenTheyArriveAtItsFoot()
        {
            m_Field.Driver.SetPosition(new Vector3(0f, HEIGHT, m_Top + 1f));
            Send(0f, 0f);

            Assert.IsFalse(m_Field.Driver.IsMovingToTarget);
            Assert.AreEqual(0f, m_Field.Position.y, 0.011f);
        }

        private void Send(float height, float ahead)
        {
            m_Field.Driver.MoveTo(new Vector3(0f, height, ahead), 0f, true);
            m_Field.Tick(8f, m_FramesASecond);
        }
    }
}
