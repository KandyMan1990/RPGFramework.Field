using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Cameras
{
    /// <summary>A picture framed at 16 by 9 on a screen a pixel wider, as one of 1366 by 768 is.</summary>
    internal sealed class WhenAPictureIsTheScreensShape
    {
        private const float SHAPE = 16f / 9f;

        private float   m_Size;
        private float   m_FieldOfView;
        private RectInt m_Picture;

        [SetUp]
        public void SetUp()
        {
            m_Size        = PictureShape.OrthographicSize(6f, SHAPE, 1366f / 768f);
            m_FieldOfView = PictureShape.FieldOfView(60f, SHAPE, 1366f / 768f);
            m_Picture     = PictureShape.Within(1366, 768, SHAPE);
        }

        [Test]
        public void ThenAFlatViewIsAsItWas()
        {
            Assert.That(m_Size, Is.EqualTo(6f).Within(0.001f));
        }

        [Test]
        public void ThenAPerspectiveViewIsAsItWas()
        {
            Assert.That(m_FieldOfView, Is.EqualTo(60f).Within(0.001f));
        }

        [Test]
        public void ThenThePictureKeptHasNoBars()
        {
            Assert.That(m_Picture, Is.EqualTo(new RectInt(0, 0, 1366, 768)));
        }
    }
}
