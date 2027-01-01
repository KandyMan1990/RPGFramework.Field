using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A character in 3D put where somebody else, half as tall as they are wide, already stands, then walked away.</summary>
    internal sealed class WhenACharacterIsPutOnTopOfAnother
    {
        private const float FRAME = 1f / 60f;

        private GameObject      m_Other;
        private GameObject      m_Character;
        private IMovementDriver m_Driver;

        [SetUp]
        public void SetUp()
        {
            m_Other     = Body("Other");
            m_Character = Body("Character");
            m_Driver    = MovementDriverFactory.Create(m_Character, 3f, null, FieldDimension.ThreeD, null, null, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Character);
            Object.DestroyImmediate(m_Other);
        }

        [TestCase(0f)]
        [TestCase(0.1f)]
        [TestCase(0.3f)]
        public void ThenTheyWalkOffAlongTheGround(float apart)
        {
            WalkFrom(apart);

            Assert.That(m_Character.transform.position.y, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(m_Character.transform.position.x, Is.GreaterThan(1.5f));
        }

        [Test]
        public void ThenTheyCannotWalkBackInside()
        {
            WalkFrom(0f);

            m_Driver.SetMoveInput(Vector3.left);
            Tick(90);

            Assert.That(m_Character.transform.position.x, Is.InRange(1f, 1.05f));
        }

        private void WalkFrom(float apart)
        {
            m_Driver.SetPosition(new Vector3(apart, 0f, 0f));
            Physics.SyncTransforms();

            m_Driver.SetMoveInput(Vector3.right);
            Tick(60);
        }

        private void Tick(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                m_Driver.Tick(FRAME);
                Physics.SyncTransforms();
            }
        }

        private static GameObject Body(string name)
        {
            GameObject body = new GameObject(name);
            body.AddComponent<FieldEntity>();
            body.AddComponent<Rigidbody>().isKinematic = true;

            BoxCollider box = body.AddComponent<BoxCollider>();
            box.size   = new Vector3(1f, 0.5f, 1f);
            box.center = new Vector3(0f, 0.25f, 0f);

            return body;
        }
    }
}
