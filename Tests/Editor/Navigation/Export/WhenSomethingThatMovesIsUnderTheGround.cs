using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>A body or a blocker where the ground's colliders are, which would be baked into it.</summary>
    internal sealed class WhenSomethingThatMovesIsUnderTheGround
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
        public void ThenExportNamesTheBlocker()
        {
            m_Field.Add("Gate", m_Field.Ground, new Vector3(3f, 0f, 3f)).AddComponent<FieldBlocker>();

            string[] problems = m_Field.Problems();

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("'Gate' is a blocker under 'Ground'", problems[0]);
        }

        [Test]
        public void ThenExportNamesTheBody()
        {
            m_Field.Add("Guard", m_Field.Ground, new Vector3(3f, 0f, 3f)).AddComponent<FieldEntity>();

            string[] problems = m_Field.Problems();

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("'Guard' is an entity's body under 'Ground'", problems[0]);
        }
    }
}
