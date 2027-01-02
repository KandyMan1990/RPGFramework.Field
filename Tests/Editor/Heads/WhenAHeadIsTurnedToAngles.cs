using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace RPGFramework.Field.Tests.Heads
{
    /// <summary>A head that was following somebody, limited to 20 and 10, sent 100 to the right, 30 down and 40 to its left shoulder over two seconds.</summary>
    internal sealed class WhenAHeadIsTurnedToAngles
    {
        private const float TOLERANCE = 0.01f;

        private HeadLook m_Head;

        [SetUp]
        public void SetUp()
        {
            m_Head = default;
            m_Head.SetLimits(20f, 10f);
            m_Head.LookAt(Vector3.forward, 3, 0f);
            m_Head.Aim(Quaternion.identity, Vector3.zero, Vector3.forward);
            m_Head.Tick(0f);
            m_Head.LookAtAngles(new float3(100f, -30f, -40f), 2f);
        }

        [Test]
        public void ThenItIsHalfwayHalfwayThrough()
        {
            m_Head.Tick(1f);

            AssertAt(50f, -15f, -20f);
        }

        [Test]
        public void ThenItArrivesPastItsLimitsWhenTheTimeIsUp()
        {
            m_Head.Tick(2f);

            AssertAt(100f, -30f, -40f);
            Assert.IsFalse(m_Head.IsTurning);
        }

        [Test]
        public void ThenItFollowsNobodyAnyMore()
        {
            Assert.AreEqual(FieldEntity.NO_ENTITY, m_Head.FollowedEntity);
            Assert.IsFalse(m_Head.NeedsAim);
        }

        [Test]
        public void ThenItStaysThere()
        {
            m_Head.Tick(2f);
            m_Head.Tick(5f);

            AssertAt(100f, -30f, -40f);
            Assert.IsFalse(m_Head.HasGoneForward);
        }

        [Test]
        public void ThenLookingForwardGivesItBack()
        {
            m_Head.Tick(2f);
            m_Head.LookForward(1f);
            m_Head.Tick(1f);

            AssertAt(0f, 0f, 0f);
            Assert.IsTrue(m_Head.HasGoneForward);
        }

        [Test]
        public void ThenLookingAtSomethingStraightensIt()
        {
            m_Head.Tick(2f);
            m_Head.LookAt(Vector3.forward, FieldEntity.NO_ENTITY, 1f);
            m_Head.Aim(Quaternion.identity, Vector3.zero, Vector3.forward);
            m_Head.Tick(1f);

            AssertAt(0f, 0f, 0f);
        }

        private void AssertAt(float yaw, float pitch, float roll)
        {
            Assert.AreEqual(yaw, m_Head.Angles.x, TOLERANCE);
            Assert.AreEqual(pitch, m_Head.Angles.y, TOLERANCE);
            Assert.AreEqual(roll, m_Head.Angles.z, TOLERANCE);
        }
    }
}
