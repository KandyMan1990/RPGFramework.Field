using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Navigation.Tests
{
    /// <summary>A thin wall across the middle of the ground, open at one end.</summary>
    internal sealed class WhenAWallStandsInAStraightWalk
    {
        private BakedGround m_Ground;

        [SetUp]
        public void SetUp()
        {
            m_Ground = new BakedGround().WithFloor(-10f, 10f, -10f, 10f, 0f).WithWall(-0.05f, 0.05f, -10f, 5f).Bake();
        }

        [TearDown]
        public void TearDown()
        {
            m_Ground.Destroy();
        }

        [Test]
        public void ThenTheWalkIsNotClear()
        {
            Assert.IsFalse(m_Ground.Walker.IsClear(BakedGround.At(-2f, 0f, 0f), BakedGround.At(2f, 0f, 0f)));
        }

        [Test]
        public void ThenOnePastItsEndIs()
        {
            Assert.IsTrue(m_Ground.Walker.IsClear(BakedGround.At(-2f, 0f, 7f), BakedGround.At(2f, 0f, 7f)));
        }

        [Test]
        public void ThenOneAlongItIs()
        {
            m_Ground.Walker.TryFindNearest(BakedGround.At(-0.3f, 0f, -5f), 1f, out Vector3 from);
            m_Ground.Walker.TryFindNearest(BakedGround.At(-0.3f, 0f, 3f), 1f, out Vector3 to);

            Assert.IsTrue(m_Ground.Walker.IsClear(from, to));
        }
    }
}
