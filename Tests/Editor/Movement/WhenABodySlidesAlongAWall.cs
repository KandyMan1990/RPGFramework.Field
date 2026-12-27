using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>
    /// A character with a body, pushed across the ground at a wall leaning away from it, slow and fast, in long frames
    /// and very short ones.
    /// </summary>
    [TestFixture(FieldDimension.TwoD, 0.5f, 30)]
    [TestFixture(FieldDimension.TwoD, 0.5f, 1000)]
    [TestFixture(FieldDimension.TwoD, 8.82f, 30)]
    [TestFixture(FieldDimension.TwoD, 8.82f, 1000)]
    [TestFixture(FieldDimension.ThreeD, 0.5f, 30)]
    [TestFixture(FieldDimension.ThreeD, 0.5f, 1000)]
    [TestFixture(FieldDimension.ThreeD, 8.82f, 30)]
    [TestFixture(FieldDimension.ThreeD, 8.82f, 1000)]
    internal sealed class WhenABodySlidesAlongAWall
    {
        private const float LEAN      = 40f;
        private const float DISTANCE  = 3f;
        private const float TOLERANCE = 0.0005f;

        private readonly FieldDimension m_Dimension;
        private readonly float          m_Speed;
        private readonly int            m_FramesASecond;

        private OpenField m_Field;
        private float     m_ShortestStep;
        private float     m_LongestStep;
        private float     m_Nearest;

        public WhenABodySlidesAlongAWall(FieldDimension dimension, float speed, int framesASecond)
        {
            m_Dimension     = dimension;
            m_Speed         = speed;
            m_FramesASecond = framesASecond;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field        = new OpenField(m_Dimension, m_Speed);
            m_ShortestStep = float.MaxValue;
            m_LongestStep  = 0f;
            m_Nearest      = float.MaxValue;

            m_Field.AddWall(1f, LEAN);
            m_Field.Driver.SetMoveInput(m_Field.At(1f, 0f));

            int     frames = Mathf.CeilToInt(DISTANCE / m_Speed * m_FramesASecond);
            Vector3 last   = m_Field.Position;

            for (int i = 0; i < frames; i++)
            {
                m_Field.Driver.Tick(1f / m_FramesASecond);

                // Only once it is sliding: it has reached the wall well before a third of the way.
                if (i > frames / 3)
                {
                    float step = Vector3.Distance(m_Field.Position, last);

                    m_ShortestStep = Mathf.Min(m_ShortestStep, step);
                    m_LongestStep  = Mathf.Max(m_LongestStep, step);
                    m_Nearest      = Mathf.Min(m_Nearest, m_Field.Clearance());
                }

                last = m_Field.Position;
            }
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenEveryStepIsAsLongAsTheLast()
        {
            Assert.That(m_LongestStep - m_ShortestStep, Is.LessThan(TOLERANCE));
        }

        [Test]
        public void ThenItKeepsMoving()
        {
            float along = m_Speed / m_FramesASecond * Mathf.Sin(LEAN * Mathf.Deg2Rad);

            Assert.AreEqual(along, m_LongestStep, TOLERANCE);
        }

        [Test]
        public void ThenItIsNeverInsideTheWall()
        {
            // A 3D body keeps its hundredth along the way it goes, which is less straight across to a wall that leans.
            Assert.That(m_Nearest, Is.GreaterThan(0.007f));
        }
    }
}
