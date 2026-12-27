using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Ground
{
    /// <summary>A blocker's collider across the way, opened and closed as a script does.</summary>
    internal sealed class WhenABlockerClosesOnASurface
    {
        private GroundField m_Field;
        private GameObject  m_Blocker;

        [SetUp]
        public void SetUp()
        {
            m_Field   = new GroundField(2f);
            m_Blocker = m_Field.AddBox(new Vector3(0f, 1f, 1.1f), new Vector3(4f, 2f, 1f));
            m_Blocker.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItStopsABodyAtOnce()
        {
            m_Blocker.SetActive(true);
            m_Field.Walk(Vector3.forward, 50);

            Assert.AreEqual(0.1f, m_Field.Position.z, 0.01f);
        }

        [Test]
        public void ThenOpenedAgainItDoesNot()
        {
            m_Blocker.SetActive(true);
            m_Field.Walk(Vector3.forward, 50);
            m_Blocker.SetActive(false);
            m_Field.Walk(Vector3.forward, 50);

            Assert.AreEqual(2.1f, m_Field.Position.z, 0.01f);
        }

        [Test]
        public void ThenABodyInsideItCanWalkOut()
        {
            // Ground no wider than the body, so there is no way out to the side.
            m_Field.Surface.Edge = 0f;
            m_Field.Driver.SetPosition(new Vector3(0f, 0f, 1.1f));
            m_Blocker.SetActive(true);
            m_Field.Walk(Vector3.back, 100);

            Assert.That(m_Field.Position.z, Is.LessThan(0.1f));
        }
    }
}
