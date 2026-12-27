using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Ground
{
    /// <summary>A script slides a character up and out over the ground's edge, as a lift carries one, a step of the ground in its way.</summary>
    internal sealed class WhenAScriptSlidesABodyOffTheSurface
    {
        private static readonly Vector3 m_To = new Vector3(2f, 2f, 0f);

        private GroundField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new GroundField(2f);
            m_Field.Surface.Edge = 0.5f;
            m_Field.AddToGround(new Vector3(1.5f, 1f, 0f), new Vector3(1f, 2f, 4f));
            m_Field.Driver.MoveTo(m_To, 0f, false);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItGoesStraight()
        {
            m_Field.Tick(35);

            Assert.AreEqual(m_Field.Position.x, m_Field.Position.y, 0.001f);
        }

        [Test]
        public void ThenItGetsThere()
        {
            m_Field.Tick(80);

            Assert.That(Vector3.Distance(m_Field.Position, m_To), Is.LessThan(0.002f));
        }
    }
}
