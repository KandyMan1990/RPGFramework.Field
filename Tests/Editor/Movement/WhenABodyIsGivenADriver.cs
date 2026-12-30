using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A character whose body its author set to be smoothed by Unity, which would draw it late.</summary>
    internal sealed class WhenABodyIsGivenADriver
    {
        private GameObject m_Character;

        [SetUp]
        public void SetUp()
        {
            m_Character = new GameObject("Character");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Character);
        }

        [Test]
        public void ThenA2DBodyIsNotSmoothed()
        {
            Rigidbody2D body = m_Character.AddComponent<Rigidbody2D>();
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            MovementDriverFactory.Create(m_Character, 1f, null, FieldDimension.TwoD, null, null, null);

            Assert.AreEqual(RigidbodyInterpolation2D.None, body.interpolation);
        }

        [Test]
        public void ThenA3DBodyIsNotSmoothed()
        {
            Rigidbody body = m_Character.AddComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;

            MovementDriverFactory.Create(m_Character, 1f, null, FieldDimension.ThreeD, null, null, null);

            Assert.AreEqual(RigidbodyInterpolation.None, body.interpolation);
        }
    }
}
