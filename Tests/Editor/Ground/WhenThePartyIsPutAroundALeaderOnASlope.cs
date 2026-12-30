using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Tests.Movement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RPGFramework.Field.Tests.Ground
{
    /// <summary>A member put at its place behind the leader, down the slope the leader has come up.</summary>
    internal sealed class WhenThePartyIsPutAroundALeaderOnASlope
    {
        private const int LEADER = 1;
        private const int MEMBER = 2;

        private GroundField m_Field;
        private GameObject  m_Member;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new GroundField(2f);
            m_Member = new GameObject("Member");

            m_Field.Surface.Steepness = 0.5f;
            m_Field.Driver.SetPosition(m_Field.Surface.At(0f, 5f));

            IMovementDriver driver = MovementDriverFactory.Create(m_Member, 2f, null, FieldDimension.ThreeD, null, m_Field.Ground, null);

            Dictionary<int, FieldEntityComponents> entities = new Dictionary<int, FieldEntityComponents>
            {
                { LEADER, Entity(m_Field.Character, m_Field.Driver) },
                { MEMBER, Entity(m_Member, driver) },
            };

            FieldSightLine  sightLine = new FieldSightLine(FieldDimension.ThreeD, null, m_Field.Ground, null, Array.Empty<FieldBlocker>(), Vector3.up);
            FieldFollowers  followers = new FieldFollowers(entities, FieldDimension.ThreeD, Vector3.up, sightLine, m_Field.Ground, null, _ => 2f, new FakePlayerRunStore());
            IFollowerDriver around    = new AroundTheLeaderFollowerDriver(1.5f, 10f);

            followers.Set(LEADER, new[] { MEMBER });
            around.Reset(followers);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Member);
            m_Field.Destroy();
        }

        [Test]
        public void ThenItIsOnTheGround()
        {
            Vector3 at = m_Member.transform.position;

            Assert.AreEqual(m_Field.Surface.At(at.x, at.z).y, at.y, 0.001f);
        }

        [Test]
        public void ThenItIsBehindTheLeader()
        {
            Assert.That(m_Member.transform.position.z, Is.LessThan(4.5f));
        }

        private static FieldEntityComponents Entity(GameObject body, IMovementDriver driver)
        {
            FieldEntityComponents entity = new FieldEntityComponents();

            entity.SetEntity(body.AddComponent<FieldEntity>());
            entity.SetMovementDriver(driver);

            return entity;
        }
    }
}
