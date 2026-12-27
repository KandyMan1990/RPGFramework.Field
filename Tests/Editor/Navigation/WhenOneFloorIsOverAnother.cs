using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Navigation.Tests
{
    /// <summary>A bridge four units over the ground.</summary>
    internal sealed class WhenOneFloorIsOverAnother
    {
        private const float BRIDGE = 4f;

        private BakedGround m_Ground;

        [SetUp]
        public void SetUp()
        {
            m_Ground = new BakedGround().WithFloor(-10f, 10f, -10f, 10f, 0f).WithFloor(-10f, 10f, -2f, 2f, BRIDGE).Bake();
        }

        [TearDown]
        public void TearDown()
        {
            m_Ground.Destroy();
        }

        [TestCase(0f)]
        [TestCase(BRIDGE)]
        public void ThenEachIsKeptTo(float height)
        {
            Vector3 position = BakedGround.At(-5f, height, 0f);

            for (int i = 0; i < 50; i++)
            {
                position = m_Ground.Walker.Walk(position, Vector3.right * 0.1f);
            }

            Assert.That(Vector3.Distance(position, BakedGround.At(0f, height, 0f)), Is.LessThan(0.05f));
        }

        [Test]
        public void ThenThereIsNoStraightWalkFromOneToTheOther()
        {
            Assert.IsFalse(m_Ground.Walker.IsClear(BakedGround.At(-5f, 0f, 0f), BakedGround.At(0f, BRIDGE, 0f)));
        }

        [Test]
        public void ThenThereIsAlongTheBridge()
        {
            Assert.IsTrue(m_Ground.Walker.IsClear(BakedGround.At(-5f, BRIDGE, 0f), BakedGround.At(5f, BRIDGE, 1f)));
        }
    }
}
