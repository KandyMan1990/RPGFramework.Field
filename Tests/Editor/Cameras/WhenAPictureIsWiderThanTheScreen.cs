using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace RPGFramework.Field.Tests.Cameras
{
    /// <summary>A picture framed at 16 by 9 on a screen of 4 by 3.</summary>
    internal sealed class WhenAPictureIsWiderThanTheScreen
    {
        private const float SHAPE = 16f / 9f;

        private float   m_Size;
        private float   m_FieldOfView;
        private RectInt m_Picture;

        [SetUp]
        public void SetUp()
        {
            m_Size        = PictureShape.OrthographicSize(6f, SHAPE, 1024f / 768f);
            m_FieldOfView = PictureShape.FieldOfView(60f, SHAPE, 1024f / 768f);
            m_Picture     = PictureShape.Within(1024, 768, SHAPE);
        }

        [Test]
        public void ThenAFlatViewIsTallerByTheDifference()
        {
            Assert.That(m_Size, Is.EqualTo(8f).Within(0.001f));
        }

        [Test]
        public void ThenAPerspectiveViewIsAsWideAsItWas()
        {
            float framed = math.tan(math.radians(60f) / 2f) * SHAPE;
            float shown  = math.tan(math.radians(m_FieldOfView) / 2f) * 1024f / 768f;

            Assert.That(shown, Is.EqualTo(framed).Within(0.001f));
        }

        [Test]
        public void ThenThePictureKeptHasBarsAboveAndBelow()
        {
            Assert.That(m_Picture, Is.EqualTo(new RectInt(0, 96, 1024, 576)));
        }
    }
}
