using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Navigation.Tests
{
    /// <summary>Two points either side of a wall open at one end, and a floor no way leads to.</summary>
    internal sealed class WhenAWayRoundIsAskedFor
    {
        private BakedGround m_Ground;

        [SetUp]
        public void SetUp()
        {
            m_Ground = new BakedGround().WithFloor(-10f, 10f, -10f, 10f, 0f).WithFloor(14f, 20f, -3f, 3f, 0f).WithWall(-0.05f, 0.05f, -10f, 5f).Bake();
        }

        [TearDown]
        public void TearDown()
        {
            m_Ground.Destroy();
        }

        [Test]
        public void ThenItGoesFirstToTheWallsOpenEnd()
        {
            Assert.IsTrue(m_Ground.Walker.TryFindWay(BakedGround.At(-2f, 0f, 0f), BakedGround.At(2f, 0f, 0f), out Vector3 next));
            Assert.That(next.z, Is.InRange(5f, 6.5f));
            Assert.That(next.x - BakedGround.At(0f, 0f, 0f).x, Is.InRange(-1f, 0f));
        }

        [Test]
        public void ThenFollowedToItsEndItArrives()
        {
            Vector3 at     = BakedGround.At(-2f, 0f, 0f);
            Vector3 target = BakedGround.At(2f, 0f, 0f);

            for (int i = 0; i < 10 && Vector3.Distance(at, target) > 0.11f; i++)
            {
                m_Ground.Walker.TryFindWay(at, target, out at);
            }

            Assert.That(Vector3.Distance(at, target), Is.LessThan(0.11f));
        }

        [Test]
        public void ThenWithNothingBetweenItIsTheFarPoint()
        {
            m_Ground.Walker.TryFindWay(BakedGround.At(-2f, 0f, 7f), BakedGround.At(2f, 0f, 7f), out Vector3 next);

            Assert.That(Vector3.Distance(next, BakedGround.At(2f, 0f, 7f)), Is.LessThan(0.1f));
        }

        [Test]
        public void ThenToAFloorCutOffThereIsNone()
        {
            Assert.IsFalse(m_Ground.Walker.TryFindWay(BakedGround.At(2f, 0f, 0f), BakedGround.At(17f, 0f, 0f), out Vector3 _));
        }
    }
}
