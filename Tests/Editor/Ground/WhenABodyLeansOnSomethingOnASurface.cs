using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Ground
{
    /// <summary>A character walking at something solid on its ground, slowly and in very short frames as well as long ones.</summary>
    [TestFixture(0.5f, 30)]
    [TestFixture(0.5f, 1000)]
    [TestFixture(8.82f, 30)]
    [TestFixture(8.82f, 1000)]
    internal sealed class WhenABodyLeansOnSomethingOnASurface
    {
        private readonly float m_Speed;
        private readonly int   m_FramesASecond;

        private GroundField m_Field;

        public WhenABodyLeansOnSomethingOnASurface(float speed, int framesASecond)
        {
            m_Speed         = speed;
            m_FramesASecond = framesASecond;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new GroundField(m_Speed);
            m_Field.AddBox(new Vector3(0f, 1f, 1.1f), new Vector3(20f, 2f, 1f));
            m_Field.Driver.SetMoveInput(Vector3.forward);

            for (int i = 0; i < m_FramesASecond; i++)
            {
                m_Field.Driver.Tick(1f / m_FramesASecond);
            }
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItDoesNotShake()
        {
            float least = float.MaxValue;
            float most  = float.MinValue;

            for (int i = 0; i < 100; i++)
            {
                m_Field.Driver.Tick(1f / m_FramesASecond);

                least = Mathf.Min(least, m_Field.Position.z);
                most  = Mathf.Max(most, m_Field.Position.z);
            }

            Assert.That(most - least, Is.LessThan(0.0015f));
        }
    }
}
