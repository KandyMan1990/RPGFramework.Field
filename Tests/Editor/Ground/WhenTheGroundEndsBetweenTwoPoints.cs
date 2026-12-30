using System;
using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Ground
{
    /// <summary>What a member of the party sees of the field, whose ground ends two units across from it.</summary>
    internal sealed class WhenTheGroundEndsBetweenTwoPoints
    {
        private GroundField    m_Field;
        private FieldSightLine m_SightLine;
        private Rigidbody      m_Body;

        [SetUp]
        public void SetUp()
        {
            m_Field = new GroundField(2f);
            m_Field.Surface.Edge = 2f;

            m_Body      = m_Field.Character.GetComponent<Rigidbody>();
            m_SightLine = new FieldSightLine(FieldDimension.ThreeD, null, m_Field.Ground, null, Array.Empty<FieldBlocker>(), Vector3.up);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItCannotBeSeenPast()
        {
            Assert.IsFalse(m_SightLine.IsClear(Vector3.zero, Vector3.right * 3f));
        }

        [Test]
        public void ThenItCannotBeWalkedPast()
        {
            Assert.IsFalse(m_SightLine.CanWalk(m_Body, Vector3.zero, Vector3.right * 3f));
        }

        [Test]
        public void ThenWhatIsOfTheGroundIsNoWall()
        {
            m_Field.AddToGround(new Vector3(0f, 0.5f, 2f), Vector3.one);

            Assert.IsTrue(m_SightLine.IsClear(Vector3.zero, Vector3.forward * 4f));
            Assert.IsTrue(m_SightLine.CanWalk(m_Body, Vector3.zero, Vector3.forward * 4f));
        }

        [Test]
        public void ThenAWallPastWhatIsOfTheGroundIsOne()
        {
            m_Field.AddToGround(new Vector3(0f, 0.5f, 2f), Vector3.one);
            m_Field.AddBox(new Vector3(0f, 1f, 3.5f), new Vector3(4f, 2f, 0.2f));

            Assert.IsFalse(m_SightLine.IsClear(Vector3.zero, Vector3.forward * 4f));
            Assert.IsFalse(m_SightLine.CanWalk(m_Body, Vector3.zero, Vector3.forward * 4f));
        }
    }
}
