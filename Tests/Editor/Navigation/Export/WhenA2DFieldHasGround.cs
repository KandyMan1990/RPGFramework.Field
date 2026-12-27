using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>Ground in a field that is not 3D.</summary>
    internal sealed class WhenA2DFieldHasGround
    {
        private GroundToExport m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new GroundToExport(FieldShape.TwoD).WithFloor();
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenExportRefusesIt()
        {
            string[] problems = m_Field.Problems();

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("but only a 3D field has one", problems[0]);
        }
    }
}
