using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A character with a body, walked across open ground at three units a second for one short frame.</summary>
    [TestFixture(FieldDimension.TwoD)]
    [TestFixture(FieldDimension.ThreeD)]
    internal sealed class WhenABodyWalksForOneFrame
    {
        private const float SPEED     = 3f;
        private const float FRAME     = 1f / 144f;
        private const float TOLERANCE = 1e-5f;

        private readonly FieldDimension m_Dimension;

        private OpenField m_Field;

        public WhenABodyWalksForOneFrame(FieldDimension dimension)
        {
            m_Dimension = dimension;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new OpenField(m_Dimension, SPEED);

            m_Field.Driver.SetMoveInput(m_Field.At(1f, 0f));
            m_Field.Driver.Tick(FRAME);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItHasMovedByTheFrame()
        {
            Assert.AreEqual(SPEED * FRAME, m_Field.Position.x, TOLERANCE);
        }

        [Test]
        public void ThenItFacesTheWayItGoes()
        {
            Assert.AreEqual(1f, m_Field.Driver.Facing.x, TOLERANCE);
        }

        [Test]
        public void ThenItStopsInTheFrameTheInputDoes()
        {
            Vector3 stood = m_Field.Position;

            m_Field.Driver.SetMoveInput(Vector3.zero);
            m_Field.Driver.Tick(FRAME);

            Assert.AreEqual(stood, m_Field.Position);
        }
    }
}
