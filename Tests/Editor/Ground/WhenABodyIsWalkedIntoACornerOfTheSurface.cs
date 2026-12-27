using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Ground
{
    /// <summary>Something solid, slanting, closes to the ground's edge ahead, leaving no way past.</summary>
    internal sealed class WhenABodyIsWalkedIntoACornerOfTheSurface
    {
        private GroundField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new GroundField(2f);
            m_Field.Surface.Edge = 0.2f;

            GameObject slant = m_Field.AddBox(new Vector3(0f, 1f, 3f), new Vector3(20f, 2f, 1f));
            slant.transform.rotation = Quaternion.Euler(0f, -45f, 0f);
            Physics.SyncTransforms();

            m_Field.Walk(new Vector3(1f, 0f, 1f), 500);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItIsHeldThere()
        {
            Vector3 held = m_Field.Position;

            m_Field.Tick(50);

            Assert.That(Vector3.Distance(m_Field.Position, held), Is.LessThan(0.01f));
        }

        [Test]
        public void ThenItIsNotPastIt()
        {
            Assert.That(m_Field.Position.z, Is.LessThan(3f));
        }
    }
}
