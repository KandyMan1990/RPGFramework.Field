using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>Ground with nothing under it to bake.</summary>
    internal sealed class WhenTheGroundHasNoFloor
    {
        private GroundToExport m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new GroundToExport(FieldShape.ThreeD);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenExportSaysNobodyCouldWalk()
        {
            string[] problems = m_Field.Problems();

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("that bakes to nothing", problems[0]);
        }
    }
}
