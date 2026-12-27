using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Ground
{
    /// <summary>A script put a character on a table a unit over the ground, and it then walks, at 2 units a second.</summary>
    internal sealed class WhenABodyWalksFromOffTheSurface
    {
        private static readonly Vector3 m_OnTheTable = new Vector3(0f, 1f, 0f);

        private GroundField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new GroundField(2f);
            m_Field.Driver.SetPosition(m_OnTheTable);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItStaysWhereItWasPutUntilThen()
        {
            m_Field.Tick(10);

            Assert.AreEqual(m_OnTheTable, m_Field.Position);
        }

        [Test]
        public void ThenItComesDownAtItsOwnSpeed()
        {
            m_Field.Walk(Vector3.forward, 10);

            Assert.AreEqual(1f - 10 * 0.04f, m_Field.Position.y, 0.001f);
        }

        [Test]
        public void ThenItGoesBackOnToIt()
        {
            m_Field.Walk(Vector3.forward, 50);

            Assert.AreEqual(0f, m_Field.Position.y, 0.001f);
        }

        [Test]
        public void ThenAScriptedWalkToWhereItIsOverBringsItDown()
        {
            m_Field.Driver.MoveTo(Vector3.zero, 0f, true);
            m_Field.Tick(60);

            Assert.That(m_Field.Position.magnitude, Is.LessThan(0.002f));
        }
    }
}
