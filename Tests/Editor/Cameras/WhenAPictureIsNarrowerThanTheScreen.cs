using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Cameras
{
    /// <summary>A picture framed at 16 by 9 on a screen of 21 by 9.</summary>
    internal sealed class WhenAPictureIsNarrowerThanTheScreen
    {
        private const float SHAPE = 16f / 9f;

        private float   m_Size;
        private float   m_FieldOfView;
        private RectInt m_Picture;

        [SetUp]
        public void SetUp()
        {
            m_Size        = PictureShape.OrthographicSize(6f, SHAPE, 2560f / 1080f);
            m_FieldOfView = PictureShape.FieldOfView(60f, SHAPE, 2560f / 1080f);
            m_Picture     = PictureShape.Within(2560, 1080, SHAPE);
        }

        [Test]
        public void ThenAFlatViewIsAsTallAsItWas()
        {
            Assert.That(m_Size, Is.EqualTo(6f).Within(0.001f));
        }

        [Test]
        public void ThenAPerspectiveViewIsAsTallAsItWas()
        {
            Assert.That(m_FieldOfView, Is.EqualTo(60f).Within(0.001f));
        }

        [Test]
        public void ThenThePictureKeptHasBarsAtItsSides()
        {
            Assert.That(m_Picture, Is.EqualTo(new RectInt(320, 0, 1920, 1080)));
        }
    }
}
