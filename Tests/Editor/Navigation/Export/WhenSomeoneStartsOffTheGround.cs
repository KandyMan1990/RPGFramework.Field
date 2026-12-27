using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>A place someone starts at past the ground's edge, which is half a unit in from the floor's.</summary>
    internal sealed class WhenSomeoneStartsOffTheGround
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
        public void ThenExportNamesTheSpawnPointAndTheNearestGround()
        {
            m_Field.MoveSpawnPoint(new Vector3(7f, 0f, 1f));

            string[] problems = m_Field.Problems();

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("stands off the field's ground, at 7 0 1. Move it to 4.", problems[0]);
        }

        [Test]
        public void ThenExportNamesTheCharacter()
        {
            m_Field.Add("Guard", m_Field.Root, new Vector3(0f, 1f, 0f)).AddComponent<FieldEntity>().gameObject.AddComponent<Rigidbody>();

            string[] problems = m_Field.Problems();

            Assert.AreEqual(1, problems.Length);
            StringAssert.Contains("'Guard' stands off the field's ground, at 0 1 0", problems[0]);
        }

        [Test]
        public void ThenABodyThatNeverWalksMayStandAnywhere()
        {
            m_Field.Add("Poster", m_Field.Root, new Vector3(0f, 2f, 8f)).AddComponent<FieldEntity>();

            CollectionAssert.IsEmpty(m_Field.Problems());
        }
    }
}
