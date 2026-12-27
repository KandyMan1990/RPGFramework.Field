using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>A spawn point, a character and a scripted walk, all on the ground.</summary>
    internal sealed class WhenEveryoneStandsOnTheGround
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
        public void ThenExportAcceptsIt()
        {
            m_Field.Add("Character", m_Field.Root, new Vector3(3f, 0f, 3f)).AddComponent<FieldEntity>().gameObject.AddComponent<Rigidbody>();
            m_Field.AddScript("MOVE_ENTITY_AND_WAIT -3 0 2");

            CollectionAssert.IsEmpty(m_Field.Problems());
        }
    }
}
