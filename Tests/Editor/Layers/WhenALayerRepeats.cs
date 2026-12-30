using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Layers
{
    /// <summary>
    /// A layer repeated both ways, following a third of a camera that has gone a long way, on screens of four shapes and with
    /// its sprite's pivot in the middle, at a corner and between the two.
    /// </summary>
    [TestFixture(16f / 9f, 0.5f)]
    [TestFixture(4f / 3f,  0f)]
    [TestFixture(21f / 9f, 0.25f)]
    [TestFixture(9f / 16f, 1f)]
    internal sealed class WhenALayerRepeats
    {
        private static readonly Vector2 m_Seen = new Vector2(37.3f, -12.6f);

        private readonly float m_Shape;
        private readonly float m_Pivot;

        private LayeredField m_Field;

        public WhenALayerRepeats(float shape, float pivot)
        {
            m_Shape = shape;
            m_Pivot = pivot;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new LayeredField(new Vector2(m_Pivot, m_Pivot));

            m_Field.Camera.aspect = m_Shape;
            m_Field.Layer.SetMovement(Vector2.one / 3f, Vector2.zero);
            m_Field.Layer.SetRepeats(true, true);
            m_Field.Layer.Bind(LayeredField.CameraHome);
            m_Field.LookFrom(m_Seen);
            m_Field.Layer.Place(m_Field.Camera, Vector2.zero);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItFillsTheScreenAcross()
        {
            float half = LayeredField.HEIGHT * m_Shape / 2f;

            Assert.That(m_Field.Corner.x, Is.LessThan(m_Seen.x - half));
            Assert.That(m_Field.Corner.x + m_Field.Renderer.size.x, Is.GreaterThan(m_Seen.x + half));
        }

        [Test]
        public void ThenItFillsTheScreenDown()
        {
            float half = LayeredField.HEIGHT / 2f;

            Assert.That(m_Field.Corner.y, Is.LessThan(m_Seen.y - half));
            Assert.That(m_Field.Corner.y + m_Field.Renderer.size.y, Is.GreaterThan(m_Seen.y + half));
        }

        [Test]
        public void ThenEachCopyIsWhereOneFollowingTheCameraWouldBe()
        {
            float corner = LayeredField.Home.x + (m_Seen.x - LayeredField.CameraHome.x) / 3f - m_Pivot * LayeredField.TILE_WIDTH;
            float copies = (corner - m_Field.Corner.x) / LayeredField.TILE_WIDTH;

            Assert.AreEqual(Mathf.Round(copies), copies, 0.001f);
        }

        [Test]
        public void ThenOnlyWholeCopiesAreMade()
        {
            float copies = m_Field.Renderer.size.x / LayeredField.TILE_WIDTH;

            Assert.AreEqual(Mathf.Round(copies), copies);
        }
    }
}
