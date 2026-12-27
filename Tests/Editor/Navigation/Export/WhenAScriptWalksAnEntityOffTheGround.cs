using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>A script's move to a point past the ground's edge.</summary>
    internal sealed class WhenAScriptWalksAnEntityOffTheGround
    {
        private GroundToExport m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new GroundToExport(FieldShape.ThreeD).WithFloor();
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenExportNamesTheNearestGround()
        {
            m_Field.AddScript("MOVE_ENTITY 9 0 1");

            string[] problems = m_Field.Problems();

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("uses MOVE_ENTITY to 9 0 1, off the field's ground", problems[0]);
        }

        [Test]
        public void ThenAPointOnlyAboveItIsAccepted()
        {
            m_Field.AddScript("GLIDE_ENTITY_AND_WAIT 2 1.5 2");

            CollectionAssert.IsEmpty(m_Field.Problems());
        }

        [Test]
        public void ThenASlideMayLeaveIt()
        {
            m_Field.AddScript("SLIDE_ENTITY_AND_WAIT 9 0 1");

            CollectionAssert.IsEmpty(m_Field.Problems());
        }

        [Test]
        public void ThenAPointOfVariablesIsLeftToTheGame()
        {
            m_Field.AddScript("MOVE_ENTITY $StandX $StandY $StandZ");

            CollectionAssert.IsEmpty(m_Field.Problems());
        }
    }
}
