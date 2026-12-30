using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Tests.Movement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RPGFramework.Field.Tests.Followers
{
    /// <summary>Two members placed where their leader stands, in a 2D field, where who is higher on the screen is drawn behind.</summary>
    internal sealed class WhenAMemberStandsOnTheLeadersSpot
    {
        private const int LEADER = 1;

        private static readonly Vector3 m_Spot = new Vector3(3f, 2f, 0f);

        private GameObject[]   m_Bodies;
        private IFollowerParty m_Party;

        [SetUp]
        public void SetUp()
        {
            Dictionary<int, FieldEntityComponents> entities = new Dictionary<int, FieldEntityComponents>();

            m_Bodies = new GameObject[3];

            for (int i = 0; i < m_Bodies.Length; i++)
            {
                m_Bodies[i] = new GameObject("Member");

                FieldEntityComponents entity = new FieldEntityComponents();
                entity.SetEntity(m_Bodies[i].AddComponent<FieldEntity>());
                entity.SetMovementDriver(MovementDriverFactory.Create(m_Bodies[i], 1f, Array.Empty<FieldBlocker>(), FieldDimension.TwoD, null, null, null));

                entities.Add(LEADER + i, entity);
            }

            m_Bodies[0].transform.position = m_Spot;

            FieldSightLine sightLine = new FieldSightLine(FieldDimension.TwoD, null, null, null, Array.Empty<FieldBlocker>(), Vector3.back);
            FieldFollowers followers = new FieldFollowers(entities, FieldDimension.TwoD, Vector3.back, sightLine, null, null, _ => 1f, new FakePlayerRunStore());

            followers.Set(LEADER, new[] { LEADER + 1, LEADER + 2 });

            m_Party = followers;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < m_Bodies.Length; i++)
            {
                Object.DestroyImmediate(m_Bodies[i]);
            }
        }

        [Test]
        public void ThenItIsBehindTheLeader()
        {
            m_Party.Place(0, m_Spot, Vector3.down);

            Assert.Greater(m_Bodies[1].transform.position.y, m_Spot.y);
        }

        [Test]
        public void ThenTheNextIsBehindIt()
        {
            m_Party.Place(0, m_Spot, Vector3.down);
            m_Party.Place(1, m_Spot, Vector3.down);

            Assert.Greater(m_Bodies[2].transform.position.y, m_Bodies[1].transform.position.y);
        }

        [Test]
        public void ThenItIsNotSeenToBeAnywhereElse()
        {
            m_Party.Place(1, m_Spot, Vector3.down);

            Assert.AreEqual(0f, Vector3.Distance(m_Spot, m_Bodies[2].transform.position), 0.01f);
        }

        [Test]
        public void ThenAnywhereElseIsLeftAsItIs()
        {
            m_Party.Place(0, m_Spot + Vector3.left, Vector3.down);

            Assert.AreEqual(m_Spot + Vector3.left, m_Bodies[1].transform.position);
        }
    }
}
