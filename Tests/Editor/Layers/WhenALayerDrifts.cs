using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Layers
{
    /// <summary>Half a unit to the left every second, for ten seconds, in the hundredths of a second a game runs in.</summary>
    internal sealed class WhenALayerDrifts
    {
        private static readonly Vector2 m_Drift = new Vector2(-0.5f, 0f);

        private LayeredField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new LayeredField(Vector2.one / 2f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItHasGoneThatFar()
        {
            m_Field.Layer.Place(m_Field.Camera, DriftForTenSeconds());

            Assert.AreEqual(LayeredField.Home.x - 5f, m_Field.Position.x, 0.001f);
        }

        [Test]
        public void ThenARepeatedOneIsKeptWithinACopy()
        {
            m_Field.Layer.SetRepeats(true, false);

            Assert.That(Mathf.Abs(DriftForTenSeconds().x), Is.LessThan(LayeredField.TILE_WIDTH));
        }

        [Test]
        public void ThenARepeatedOneLooksAsFarAlong()
        {
            m_Field.Layer.SetRepeats(true, false);

            float copies = (DriftForTenSeconds().x + 5f) / LayeredField.TILE_WIDTH;

            Assert.AreEqual(Mathf.Round(copies), copies, 0.001f);
        }

        private Vector2 DriftForTenSeconds()
        {
            Vector2 drifted = Vector2.zero;

            m_Field.Layer.Bind(LayeredField.CameraHome);

            for (int i = 0; i < 1000; i++)
            {
                drifted = m_Field.Layer.DriftOn(drifted, m_Drift, 0.01f);
            }

            return drifted;
        }
    }
}
