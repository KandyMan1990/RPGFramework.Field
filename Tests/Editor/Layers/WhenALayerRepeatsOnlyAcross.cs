using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Layers
{
    /// <summary>Mountains: repeated across, and standing at their own height.</summary>
    internal sealed class WhenALayerRepeatsOnlyAcross
    {
        private LayeredField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new LayeredField(Vector2.one / 2f);
            m_Field.Layer.SetRepeats(true, false);
            m_Field.Layer.Bind(LayeredField.CameraHome);
            m_Field.LookFrom(new Vector2(50f, 20f));
            m_Field.Layer.Place(m_Field.Camera, Vector2.zero);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItIsOneCopyHigh()
        {
            Assert.AreEqual(LayeredField.TILE_HEIGHT, m_Field.Renderer.size.y);
        }

        [Test]
        public void ThenItIsAtItsOwnHeight()
        {
            Assert.AreEqual(LayeredField.Home.y, m_Field.Position.y);
        }
    }
}
