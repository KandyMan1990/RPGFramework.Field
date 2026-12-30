using NUnit.Framework;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>The player walks a character ahead, on a flat field without ground, at something they could be lifted onto.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    internal sealed class WhenACharacterWalksAtSomethingLow
    {
        private const float LEVEL = 0.0101f;

        private readonly bool m_FloorIsSolid;

        private FieldWithoutGround m_Field;

        public WhenACharacterWalksAtSomethingLow(bool floorIsSolid)
        {
            m_FloorIsSolid = floorIsSolid;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new FieldWithoutGround();

            if (m_FloorIsSolid)
            {
                m_Field.AddFloor(0f, -20f, 20f);
            }
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenAKerbStopsThem([Values(0.05f, 0.3f, 0.45f)] float height)
        {
            m_Field.AddKerb(2f, height);
            m_Field.WalkAhead(3f);

            Assert.That(m_Field.Position.z, Is.LessThan(2f));
            Assert.That(m_Field.Position.y, Is.InRange(0f, LEVEL));
        }

        [Test]
        public void ThenARampStopsThemAtItsFoot([Values(5f, 20f, 45f, 80f)] float degrees)
        {
            m_Field.AddRamp(2f, 2f, degrees);
            m_Field.WalkAhead(3f);

            Assert.That(m_Field.Position.z, Is.LessThan(2.1f));
            Assert.That(m_Field.Position.y, Is.InRange(0f, LEVEL));
        }

        [Test]
        public void ThenTheyGoRoundARock([Values(0.25f, 1f)] float radius)
        {
            m_Field.AddRock(0.1f, 2f, radius);
            m_Field.WalkAhead(3f);

            Assert.That(m_Field.Position.z, Is.GreaterThan(4f));
            Assert.That(m_Field.Position.y, Is.InRange(0f, LEVEL));
        }
    }
}
