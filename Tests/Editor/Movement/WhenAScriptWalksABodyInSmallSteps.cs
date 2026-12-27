using NUnit.Framework;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>
    /// A character facing up the screen or away, walked to its left by a script at one unit a second and a thousand frames
    /// a second, so each step is a thousandth of a unit: with a body, and with none.
    /// </summary>
    [TestFixture(FieldDimension.TwoD, true)]
    [TestFixture(FieldDimension.TwoD, false)]
    [TestFixture(FieldDimension.ThreeD, true)]
    [TestFixture(FieldDimension.ThreeD, false)]
    internal sealed class WhenAScriptWalksABodyInSmallSteps
    {
        private const float FRAME     = 0.001f;
        private const float TOLERANCE = 1e-4f;

        private readonly FieldDimension m_Dimension;
        private readonly bool           m_HasBody;

        private OpenField m_Field;

        public WhenAScriptWalksABodyInSmallSteps(FieldDimension dimension, bool hasBody)
        {
            m_Dimension = dimension;
            m_HasBody   = hasBody;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new OpenField(m_Dimension, 1f, m_HasBody);
            m_Field.Driver.Face(m_Field.At(0f, 1f));
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItTurnsTheWayItGoes()
        {
            m_Field.Driver.MoveTo(m_Field.At(-1f, 0f), 0f, true);
            m_Field.Driver.Tick(FRAME);

            Assert.AreEqual(-1f, m_Field.Driver.Facing.x, TOLERANCE);
        }

        [Test]
        public void ThenOneToldNotToTurnDoesNot()
        {
            m_Field.Driver.MoveTo(m_Field.At(-1f, 0f), 0f, false);
            m_Field.Driver.Tick(FRAME);

            Assert.AreEqual(0f, m_Field.Driver.Facing.x, TOLERANCE);
        }

        [Test]
        public void ThenItArrivesInItsTime()
        {
            m_Field.Driver.MoveTo(m_Field.At(-1f, 0f), 0f, true);

            int frames = 0;

            while (m_Field.Driver.IsMovingToTarget && frames < 2000)
            {
                m_Field.Driver.Tick(FRAME);
                frames++;
            }

            Assert.That(frames, Is.InRange(998, 1002));
        }
    }
}
