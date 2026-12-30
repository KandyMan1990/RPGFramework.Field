using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Layers
{
    /// <summary>A field as it opens, seen from where its first camera stands in the prefab.</summary>
    internal sealed class WhenTheCameraIsWhereItWasPut
    {
        private LayeredField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new LayeredField(Vector2.one / 2f);
            m_Field.Layer.SetMovement(new Vector2(0.5f, 1f), Vector2.zero);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenALayerIsWhereItWasPutToo()
        {
            Place();

            Assert.AreEqual((Vector2)LayeredField.Home, m_Field.Position);
        }

        [Test]
        public void ThenARepeatedOnesCopiesAreInStepWithTheSpriteThere()
        {
            Vector2 corner = m_Field.Corner;

            m_Field.Layer.SetRepeats(true, true);
            Place();

            float copies = (corner.x - m_Field.Corner.x) / LayeredField.TILE_WIDTH;

            Assert.AreEqual(Mathf.Round(copies), copies, 0.001f);
        }

        private void Place()
        {
            m_Field.Layer.Bind(LayeredField.CameraHome);
            m_Field.Layer.Place(m_Field.Camera, Vector2.zero);
        }
    }
}
