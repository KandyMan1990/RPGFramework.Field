using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Ground
{
    /// <summary>A character walks for a second, at 2 units a second, in a field with ground to hold it to.</summary>
    internal sealed class WhenABodyWalksOnASurface
    {
        private GroundField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new GroundField(2f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItGoesWhereTheSurfaceSays()
        {
            m_Field.Surface.Steepness = 0.5f;
            m_Field.Walk(Vector3.forward, 50);

            Assert.That(Vector3.Distance(m_Field.Position, new Vector3(0f, 1f, 2f)), Is.LessThan(0.001f));
        }

        [Test]
        public void ThenItComesDownASlopeToo()
        {
            m_Field.Surface.Steepness = 0.5f;
            m_Field.Walk(Vector3.back, 50);

            Assert.That(Vector3.Distance(m_Field.Position, new Vector3(0f, -1f, -2f)), Is.LessThan(0.001f));
        }

        [Test]
        public void ThenItSlidesAlongTheEdge()
        {
            m_Field.Surface.Edge = 0.5f;
            m_Field.Walk(new Vector3(1f, 0f, 1f), 50);

            Assert.That(Vector3.Distance(m_Field.Position, new Vector3(0.5f, 0f, Mathf.Sqrt(2f))), Is.LessThan(0.001f));
        }

        [Test]
        public void ThenTheGroundsCollidersDoNotStopIt()
        {
            m_Field.AddToGround(new Vector3(0f, 0.5f, 1.5f), Vector3.one);
            m_Field.Walk(Vector3.forward, 50);

            Assert.AreEqual(2f, m_Field.Position.z, 0.001f);
        }

        [Test]
        public void ThenSomethingSolidOutsideItDoes()
        {
            m_Field.AddBox(new Vector3(0f, 1f, 1.5f), new Vector3(4f, 2f, 1f));
            m_Field.Walk(Vector3.forward, 50);

            // Its near face is at 1, and the body is half a unit round.
            Assert.AreEqual(0.5f, m_Field.Position.z, 0.01f);
        }

        [Test]
        public void ThenItSlidesAlongSomethingSolid()
        {
            m_Field.AddBox(new Vector3(0f, 1f, 1.5f), new Vector3(20f, 2f, 1f));
            m_Field.Walk(new Vector3(1f, 0f, 1f), 50);

            Assert.AreEqual(Mathf.Sqrt(2f), m_Field.Position.x, 0.01f);
        }

        [Test]
        public void ThenACharacterInTheWayDoes()
        {
            m_Field.AddCharacter(new Vector3(0f, 0f, 2f));
            m_Field.Walk(Vector3.forward, 50);

            Assert.AreEqual(1f, m_Field.Position.z, 0.01f);
        }

        [Test]
        public void ThenThatCharacterIsPushed()
        {
            FieldEntity other = m_Field.AddCharacter(new Vector3(0f, 0f, 2f));
            m_Field.Walk(Vector3.forward, 50);

            CollectionAssert.AreEqual(new[] { other }, m_Field.Driver.Pushed);
        }

        [Test]
        public void ThenWalkingAwayFromThatCharacterDoesNotPushIt()
        {
            m_Field.AddCharacter(new Vector3(0f, 0f, 2f));
            m_Field.Walk(Vector3.forward, 50);
            m_Field.Walk(Vector3.back, 1);

            CollectionAssert.IsEmpty(m_Field.Driver.Pushed);
        }
    }
}
