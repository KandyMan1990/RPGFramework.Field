using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>A second ground beside the first.</summary>
    internal sealed class WhenAFieldHasTwoGrounds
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
        public void ThenExportAsksForOne()
        {
            m_Field.AddGround().name = "Upstairs";

            string[] problems = m_Field.Problems();

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("but a field is walked on one", problems[0]);
        }
    }
}
