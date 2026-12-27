using NUnit.Framework;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A character with a body, walking at three units a second as the game stops for a third of a second.</summary>
    [TestFixture(FieldDimension.TwoD)]
    [TestFixture(FieldDimension.ThreeD)]
    internal sealed class WhenABodyWalksThroughALongFrame
    {
        private const float SPEED     = 3f;
        private const float HITCH     = 1f / 3f;
        private const float TOLERANCE = 1e-4f;

        private readonly FieldDimension m_Dimension;

        private OpenField m_Field;

        public WhenABodyWalksThroughALongFrame(FieldDimension dimension)
        {
            m_Dimension = dimension;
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
        public void ThenByHandItGoesNoFurtherThanATriggerIsSeenIn()
        {
            m_Field.Driver.SetMoveInput(m_Field.At(1f, 0f));
            m_Field.Driver.Tick(HITCH);

            Assert.AreEqual(SPEED * 0.05f, m_Field.Position.x, TOLERANCE);
        }

        [Test]
        public void ThenByAScriptItGoesAllTheWay()
        {
            m_Field.Driver.MoveTo(m_Field.At(10f, 0f), 0f, true);
            m_Field.Driver.Tick(HITCH);

            Assert.AreEqual(SPEED * HITCH, m_Field.Position.x, TOLERANCE);
        }

        [Test]
        public void ThenAWallStillStopsIt()
        {
            m_Field.AddWall(1f, 0f);

            m_Field.Driver.MoveTo(m_Field.At(10f, 0f), 0f, true);
            m_Field.Driver.Tick(HITCH);
            m_Field.Driver.Tick(HITCH);

            Assert.That(m_Field.Position.x, Is.InRange(0.38f, 0.4f));
        }
    }
}
