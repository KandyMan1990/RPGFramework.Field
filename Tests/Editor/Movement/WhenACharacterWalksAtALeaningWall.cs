using NUnit.Framework;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>The player walks a character at a wall for some time, on a flat field without ground, the wall leaning back from them or over them.</summary>
    [TestFixture(2f)]
    [TestFixture(20f)]
    [TestFixture(-2f)]
    [TestFixture(-20f)]
    internal sealed class WhenACharacterWalksAtALeaningWall
    {
        private readonly float m_Degrees;

        private FieldWithoutGround m_Field;

        public WhenACharacterWalksAtALeaningWall(float degrees)
        {
            m_Degrees = degrees;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new FieldWithoutGround();
            m_Field.AddLeaningWall(2f, m_Degrees);
            m_Field.WalkAhead(3f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenTheyStayLevel()
        {
            Assert.AreEqual(0f, m_Field.Position.y, 0.0001f);
        }

        [Test]
        public void ThenItStopsThem()
        {
            Assert.That(m_Field.Position.z, Is.LessThan(2.5f));
        }
    }
}
