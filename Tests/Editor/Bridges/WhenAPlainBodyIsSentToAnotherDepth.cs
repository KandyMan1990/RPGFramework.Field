using NUnit.Framework;
using RPGFramework.Field.Tests.Movement;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>A scripted walk of a 2D body with no rigidbody to a point nearer the camera, in a field with no bridge.</summary>
    internal sealed class WhenAPlainBodyIsSentToAnotherDepth
    {
        private OpenField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new OpenField(FieldDimension.TwoD, 2f, false);
            m_Field.Driver.MoveTo(new Vector3(1f, 0f, -3f), 0f, true);

            BridgeField.WalkToTarget(m_Field.Driver);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItArrives()
        {
            Assert.IsFalse(m_Field.Driver.IsMovingToTarget);
        }

        [Test]
        public void ThenItKeepsItsOwnDepth()
        {
            Assert.AreEqual(0f, m_Field.Position.z);
        }
    }
}
