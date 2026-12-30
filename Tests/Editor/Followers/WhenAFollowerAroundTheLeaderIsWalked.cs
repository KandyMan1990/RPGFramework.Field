using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Tests.Movement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RPGFramework.Field.Tests.Followers
{
    /// <summary>A member whose own speed is 3, following a leader in a field whose player runs at 2.94 times its walk.</summary>
    internal sealed class WhenAFollowerAroundTheLeaderIsWalked
    {
        private const int   LEADER    = 1;
        private const int   MEMBER    = 2;
        private const float OWN_SPEED = 3f;
        private const float RUN_SPEED = 2.94f;

        private GameObject      m_Leader;
        private GameObject      m_Member;
        private IMovementDriver m_Driver;
        private IFollowerParty  m_Party;

        [SetUp]
        public void SetUp()
        {
            m_Leader = new GameObject("Leader");
            m_Member = new GameObject("Member");
            m_Driver = MovementDriverFactory.Create(m_Member, 1f, Array.Empty<FieldBlocker>(), FieldDimension.ThreeD, null, null, null);

            Dictionary<int, FieldEntityComponents> entities = new Dictionary<int, FieldEntityComponents>
            {
                { LEADER, Entity(m_Leader, MovementDriverFactory.Create(m_Leader, 1f, Array.Empty<FieldBlocker>(), FieldDimension.ThreeD, null, null, null)) },
                { MEMBER, Entity(m_Member, m_Driver) },
            };

            FieldSightLine sightLine = new FieldSightLine(FieldDimension.ThreeD, null, null, null, Array.Empty<FieldBlocker>(), Vector3.up);
            FieldFollowers followers = new FieldFollowers(entities, FieldDimension.ThreeD, Vector3.up, sightLine, null, null, _ => OWN_SPEED, new FakePlayerRunStore { RunSpeed = RUN_SPEED });

            followers.Set(LEADER, new[] { MEMBER });

            m_Party = followers;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Leader);
            Object.DestroyImmediate(m_Member);
        }

        [Test]
        public void ThenRunningItGoesAtTheRunSpeed()
        {
            m_Party.Walk(0, Vector3.forward, true);

            Assert.AreEqual(OWN_SPEED * RUN_SPEED, m_Driver.MoveSpeed, 1e-5f);
        }

        [Test]
        public void ThenWalkingItGoesAtItsOwn()
        {
            m_Party.Walk(0, Vector3.forward, false);

            Assert.AreEqual(OWN_SPEED, m_Driver.MoveSpeed, 1e-5f);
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
