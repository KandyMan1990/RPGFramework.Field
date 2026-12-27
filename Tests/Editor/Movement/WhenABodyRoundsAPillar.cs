using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>
    /// A character with a body, walked at a pillar at three units a second from beside its middle and further out, so it
    /// slides round. Dead on, it would rightly stand.
    /// </summary>
    [TestFixture(FieldDimension.TwoD, 30)]
    [TestFixture(FieldDimension.TwoD, 1000)]
    [TestFixture(FieldDimension.ThreeD, 30)]
    [TestFixture(FieldDimension.ThreeD, 1000)]
    internal sealed class WhenABodyRoundsAPillar
    {
        private const float SPEED   = 3f;
        private const float SECONDS = 2.5f;
        private const float PILLAR  = 1.5f;

        private readonly FieldDimension m_Dimension;
        private readonly int            m_FramesASecond;

        private OpenField m_Field;

        public WhenABodyRoundsAPillar(FieldDimension dimension, int framesASecond)
        {
            m_Dimension     = dimension;
            m_FramesASecond = framesASecond;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new OpenField(m_Dimension, SPEED);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItNeverSticks([Values(0.05f, 0.11f, 0.2f, 0.33f, 0.47f, 0.6f, 0.74f)] float beside)
        {
            m_Field.AddPillar(PILLAR, beside);
            m_Field.Driver.SetMoveInput(m_Field.At(1f, 0f));

            int frames = Mathf.CeilToInt(SECONDS * m_FramesASecond);

            for (int i = 0; i < frames; i++)
            {
                m_Field.Driver.Tick(1f / m_FramesASecond);
            }

            Assert.That(m_Field.Position.x, Is.GreaterThan(PILLAR + 1f));
        }
    }
}
