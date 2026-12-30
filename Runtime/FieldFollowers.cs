using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// The leader and the members following it as the field module hands them to its <see cref="IFollowerDriver" />:
    /// where the driver places a member, its body is put, and the move kept as the velocity its animation reads.
    /// </summary>
    internal sealed class FieldFollowers : IFollowerParty
    {
        // How far up a 2D screen each member on the leader's own spot is put, so the leader is drawn in front of them: too
        // little to see, and what still settles it far from the origin.
        private const float BEHIND_THE_LEADER = 0.001f;

        private readonly Dictionary<int, FieldEntityComponents> m_Entities;
        private readonly FieldDimension                         m_Dimension;
        private readonly Vector3                                m_Up;
        private readonly FieldSightLine                         m_SightLine;
        private readonly FieldGround                            m_Ground;
        private readonly FieldBridges                           m_Bridges;
        private readonly Func<int, float>                       m_OwnSpeed;
        private readonly IPlayerRunStore                        m_RunStore;
        private          int                                    m_LeaderId;
        private          int[]                                  m_FollowerIds;
        private          Vector3[]                              m_Velocities;
        private          bool[]                                 m_Placed;
        private          Component[]                            m_Bodies;
        private          float                                  m_DeltaTime;

        /// <param name="entities">The field's entities by id.</param>
        /// <param name="dimension">The field's dimension.</param>
        /// <param name="up">The field's up.</param>
        /// <param name="sightLine">What says whether a wall stands between two points.</param>
        /// <param name="ground">What the field holds its characters to, or null.</param>
        /// <param name="bridges">A 2D field's bridges, or null.</param>
        /// <param name="ownSpeed">An entity's own walking speed, as its scripts left it.</param>
        /// <param name="runStore">The player's run speed, which a member runs at too, so it keeps up.</param>
        internal FieldFollowers(Dictionary<int, FieldEntityComponents> entities, FieldDimension dimension, Vector3 up, FieldSightLine sightLine, FieldGround ground, FieldBridges bridges, Func<int, float> ownSpeed, IPlayerRunStore runStore)
        {
            m_Entities    = entities;
            m_Dimension   = dimension;
            m_Up          = up;
            m_SightLine   = sightLine;
            m_Ground      = ground;
            m_Bridges     = bridges;
            m_OwnSpeed    = ownSpeed;
            m_RunStore    = runStore;
            m_LeaderId    = FieldEntity.NO_ENTITY;
            m_FollowerIds = Array.Empty<int>();
            m_Velocities  = Array.Empty<Vector3>();
            m_Placed      = Array.Empty<bool>();
            m_Bodies      = Array.Empty<Component>();
            m_DeltaTime   = 0f;
        }

        /// <summary>The entities following, in party order.</summary>
        internal IReadOnlyList<int> FollowerIds => m_FollowerIds;

        internal bool HasLeader => m_LeaderId != FieldEntity.NO_ENTITY;

        internal void Set(int leaderId, int[] followerIds)
        {
            m_LeaderId    = leaderId;
            m_FollowerIds = followerIds;
            m_Velocities  = new Vector3[followerIds.Length];
            m_Placed      = new bool[followerIds.Length];
            m_Bodies      = new Component[followerIds.Length];

            // The rigidbody a member's walk is cast with, found once as the party changes.
            for (int i = 0; i < followerIds.Length; i++)
            {
                GameObject body = m_Entities[followerIds[i]].Entity.gameObject;

                m_Bodies[i] = body.TryGetComponent(out Rigidbody body3D) ? body3D : body.GetComponent<Rigidbody2D>();
            }
        }

        internal bool Follows(int entityId) => Array.IndexOf(m_FollowerIds, entityId) >= 0;

        /// <summary>A frame begins: no member has moved in it yet.</summary>
        internal void BeginTick(float deltaTime)
        {
            m_DeltaTime = deltaTime;

            Array.Clear(m_Velocities, 0, m_Velocities.Length);
            Array.Clear(m_Placed, 0, m_Placed.Length);
        }

        /// <summary>
        /// The velocity a following member was placed at this frame, for its animation; false for any other entity, and
        /// for one walking with its own movement, whose animation reads that.
        /// </summary>
        internal bool TryGetVelocity(int entityId, out Vector3 velocity)
        {
            int follower = Array.IndexOf(m_FollowerIds, entityId);

            velocity = follower >= 0 ? m_Velocities[follower] : Vector3.zero;

            return follower >= 0 && m_Placed[follower];
        }

        Vector3 IFollowerParty.LeaderPosition => m_Entities[m_LeaderId].Entity.transform.position;

        Vector3 IFollowerParty.LeaderFacing => m_Entities[m_LeaderId].MovementDriver?.Facing ?? Vector3.zero;

        int IFollowerParty.Count => m_FollowerIds.Length;

        Vector3 IFollowerParty.Up => m_Up;

        bool IFollowerParty.Is2D => m_Dimension == FieldDimension.TwoD;

        Vector3 IFollowerParty.PositionOf(int follower) => m_Entities[m_FollowerIds[follower]].Entity.transform.position;

        void IFollowerParty.Place(int follower, Vector3 position, Vector3 facing)
        {
            FieldEntityComponents entity = m_Entities[m_FollowerIds[follower]];
            Vector3               before = entity.Entity.transform.position;

            // A spot beside the leader is given at the leader's depth, whichever level it is on.
            if (m_Bridges != null)
            {
                position.z = m_Bridges.DepthAfter(position, position);
            }

            position = BehindTheLeader(follower, position);

            entity.MovementDriver.SetPosition(position);

            Vector3 along = Vector3.ProjectOnPlane(facing, m_Up);

            if (along.sqrMagnitude > 0.000001f)
            {
                entity.MovementDriver.Face(along.normalized);
            }

            Vector3 moved = m_Dimension == FieldDimension.TwoD ? (Vector2)(position - before) : position - before;

            m_Velocities[follower] = m_DeltaTime > 0f ? moved / m_DeltaTime : Vector3.zero;
            m_Placed[follower]     = true;
        }

        // Those at one height on the screen are drawn in whatever order Unity comes to them.
        private Vector3 BehindTheLeader(int follower, Vector3 position)
        {
            Vector3 leader = m_Entities[m_LeaderId].Entity.transform.position;

            if (m_Dimension != FieldDimension.TwoD || (Vector2)position != (Vector2)leader)
            {
                return position;
            }

            return position + Vector3.up * (BEHIND_THE_LEADER * (follower + 1));
        }

        void IFollowerParty.Walk(int follower, Vector3 to, bool running)
        {
            int             entityId = m_FollowerIds[follower];
            IMovementDriver driver   = m_Entities[entityId].MovementDriver;

            driver.SetMoveSpeed(m_OwnSpeed(entityId) * (running ? m_RunStore.RunSpeed : 1f));
            driver.MoveTo(to, 0f, true);
        }

        void IFollowerParty.Stop(int follower)
        {
            m_Entities[m_FollowerIds[follower]].MovementDriver.StopMove();
        }

        bool IFollowerParty.IsWalking(int follower) => m_Entities[m_FollowerIds[follower]].MovementDriver.IsMovingToTarget;

        Vector3 IFollowerParty.StepFrom(Vector3 position, Vector3 step) => m_Ground != null ? m_Ground.Walk(position, step) : position + step;

        bool IFollowerParty.IsClear(Vector3 from, Vector3 to) => m_SightLine.IsClear(from, to);

        bool IFollowerParty.CanWalk(int follower, Vector3 to)
        {
            return m_SightLine.CanWalk(m_Bodies[follower], m_Entities[m_FollowerIds[follower]].Entity.transform.position, to);
        }

        bool IFollowerParty.TryFindWay(int follower, Vector3 to, out Vector3 next)
        {
            next = to;

            return m_Ground != null && m_Ground.TryFindWay(m_Entities[m_FollowerIds[follower]].Entity.transform.position, to, out next);
        }
    }
}
