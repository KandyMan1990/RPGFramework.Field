using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Navigation.Tests
{
    /// <summary>Ground 20 across with a wall down its right, and a slope of 30 degrees on its left.</summary>
    internal sealed class WhenGroundIsWalked
    {
        private BakedGround m_Ground;

        [SetUp]
        public void SetUp()
        {
            m_Ground = new BakedGround().WithFloor(-10f, 10f, -10f, 0f, 0f).WithWall(5f, 5.5f, -10f, 0f).WithSlope(-6f, 0f, 8f, 30f).Bake();
        }

        [TearDown]
        public void TearDown()
        {
            m_Ground.Destroy();
        }

        [Test]
        public void ThenAFloorIsStoodOnExactly()
        {
            Assert.AreEqual(0f, m_Ground.Walker.Walk(BakedGround.At(0f, 0.05f, -5f), Vector3.right * 0.1f).y, 0.001f);
        }

        [Test]
        public void ThenAnEdgeIsSlidAlong()
        {
            Vector3 position = BakedGround.At(4f, 0f, -8f);
            Vector3 step     = new Vector3(1f, 0f, 1f).normalized * 0.1f;

            for (int i = 0; i < 40; i++)
            {
                position = m_Ground.Walker.Walk(position, step);
            }

            // Against the wall after half a unit, and carried along it all the way by the half of each step that is along it.
            Assert.AreEqual(BakedGround.At(0f, 0f, -8f + 40f * step.z).z, position.z, 0.05f);
        }

        [Test]
        public void ThenAWallIsNotWalkedInto()
        {
            Vector3 position = BakedGround.At(4f, 0f, -5f);

            for (int i = 0; i < 40; i++)
            {
                position = m_Ground.Walker.Walk(position, Vector3.right * 0.1f);
            }

            // Half a unit short of its face, as wide as the body is.
            Assert.AreEqual(BakedGround.At(4.5f, 0f, 0f).x, position.x, 0.1f);
        }

        [Test]
        public void ThenASlopeIsWalkedAtTheSameSpeed()
        {
            Vector3 position = m_Ground.Walker.Walk(BakedGround.At(-6f, 1f, 1.8f), Vector3.zero);
            Vector3 last     = position;
            float   walked   = 0f;

            for (int i = 0; i < 30; i++)
            {
                position =  m_Ground.Walker.Walk(position, Vector3.forward * 0.08f);
                walked   += Vector3.Distance(position, last);
                last     =  position;
            }

            Assert.AreEqual(30 * 0.08f, walked, 0.03f);
        }

        [Test]
        public void ThenAPlaceAboveASlopeIsStraightDownToIt()
        {
            m_Ground.Walker.TryFindNearest(BakedGround.At(-6f, 3.5f, 3.5f), 3f, out Vector3 nearest);

            Assert.That(Vector3.Distance(nearest, BakedGround.At(-6f, 3.5f * Mathf.Tan(30f * Mathf.Deg2Rad), 3.5f)), Is.LessThan(0.08f));
        }

        [Test]
        public void ThenNothingIsFoundPastReach()
        {
            Assert.IsFalse(m_Ground.Walker.TryFindNearest(BakedGround.At(0f, 10f, -5f), 3f, out _));
        }
    }
}
