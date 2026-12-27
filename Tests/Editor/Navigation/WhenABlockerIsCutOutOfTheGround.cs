using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace RPGFramework.Field.Navigation.Tests
{
    /// <summary>What stands for a closed blocker's colliders on the ground, so no way round leads through it.</summary>
    internal sealed class WhenABlockerIsCutOutOfTheGround
    {
        private GameObject m_Blocker;

        [SetUp]
        public void SetUp()
        {
            m_Blocker = new GameObject("Blocker");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Blocker);
        }

        [Test]
        public void ThenABoxIsCutOutWhole()
        {
            BoxCollider box = m_Blocker.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1f, 0f);
            box.size   = new Vector3(2f, 3f, 0.4f);

            NavMeshObstacle obstacle = CutOut();

            Assert.AreEqual(NavMeshObstacleShape.Box, obstacle.shape);
            Assert.AreEqual(box.center, obstacle.center);
            Assert.AreEqual(box.size, obstacle.size);
            Assert.IsTrue(obstacle.carving);
        }

        [Test]
        public void ThenAnUprightCapsuleIsCutOutRound()
        {
            CapsuleCollider capsule = m_Blocker.AddComponent<CapsuleCollider>();
            capsule.radius = 0.7f;
            capsule.height = 3f;

            NavMeshObstacle obstacle = CutOut();

            Assert.AreEqual(NavMeshObstacleShape.Capsule, obstacle.shape);
            Assert.That(Vector3.Distance(obstacle.size, new Vector3(1.4f, 3f, 1.4f)), Is.LessThan(0.001f));
        }

        [Test]
        public void ThenACapsuleOnItsSideIsCutOutAsLongAsItLies()
        {
            CapsuleCollider capsule = m_Blocker.AddComponent<CapsuleCollider>();
            capsule.direction = 0;
            capsule.radius    = 0.5f;
            capsule.height    = 4f;

            Assert.That(Vector3.Distance(CutOut().size, new Vector3(4f, 1f, 1f)), Is.LessThan(0.001f));
        }

        [Test]
        public void ThenATriggerIsLeftWalkable()
        {
            m_Blocker.AddComponent<BoxCollider>().isTrigger = true;

            Assert.IsNull(CutOut());
        }

        [Test]
        public void ThenEachOfItsCollidersIsCutOut()
        {
            m_Blocker.AddComponent<BoxCollider>();
            m_Blocker.AddComponent<BoxCollider>();

            CutOut();

            Assert.AreEqual(2, m_Blocker.GetComponentsInChildren<NavMeshObstacle>().Length);
        }

        private NavMeshObstacle CutOut()
        {
            BlockerCarving.AddTo(m_Blocker.AddComponent<FieldBlocker>());

            return m_Blocker.GetComponentInChildren<NavMeshObstacle>();
        }
    }
}
