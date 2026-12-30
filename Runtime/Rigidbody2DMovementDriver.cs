using System.Collections.Generic;
using RPGFramework.Field.FieldVmArgs;
using Unity.Mathematics;
using UnityEngine;

namespace RPGFramework.Field
{
    internal sealed class Rigidbody2DMovementDriver : MonoBehaviour, IMovementDriver
    {
        private const float SKIN_WIDTH         = 0.01f;
        private const int   MAX_SLIDES         = 3;
        private const int   MAX_SETTLES        = 3;
        private const float MIN_MOTION_SQR     = 1e-10f;
        private const float MIN_SETTLE         = 0.00001f;
        private const float MIN_PUSH           = 0.0001f;
        private const float MIN_MOVE_INPUT_SQR = 0.0001f;

        private static readonly ContactFilter2D SOLID_ONLY = new ContactFilter2D { useTriggers = false };

        private readonly List<RaycastHit2D> m_Hits     = new List<RaycastHit2D>(8);
        private readonly List<Collider2D>   m_Overlaps = new List<Collider2D>(16);
        private readonly List<FieldEntity>  m_Pushed   = new List<FieldEntity>();

        private Collider2D[] m_SolidColliders;

        private Rigidbody2D  m_Rigidbody;
        private float        m_Speed;
        private Vector3      m_MoveInput;
        private SpriteFacing m_Facing;
        private ScriptedMove m_ScriptedMove;
        private FieldBridges m_Bridges;
        private Vector3      m_StepFrom;
        private Vector3      m_StepTo;

        public void Init(Rigidbody2D rb, float speed, FieldBridges bridges)
        {
            m_Rigidbody      = rb;
            m_Speed          = speed;
            m_Bridges        = bridges;
            m_Facing         = new SpriteFacing();
            m_SolidColliders = GatherSolidColliders(rb);

            // The body is placed in every frame, so Unity's smoothing would only draw it late.
            rb.interpolation = RigidbodyInterpolation2D.None;
        }

        void IMovementDriver.SetMoveInput(Vector3 worldMove)
        {
            m_MoveInput = worldMove;
        }

        float IMovementDriver.MoveSpeed => m_Speed;

        void IMovementDriver.SetMoveSpeed(float speed)
        {
            m_Speed = speed;
        }

        void IMovementDriver.Tick(float deltaTime)
        {
            m_Pushed.Clear();

            Walk(deltaTime);
            m_Facing.Tick(deltaTime);
        }

        IReadOnlyList<FieldEntity> IMovementDriver.Pushed => m_Pushed;

        void IMovementDriver.SetPosition(Vector3 position)
        {
            PlaceAt(m_Bridges != null ? m_Bridges.Placed(position) : position);
        }

        void IMovementDriver.SetRotation(Quaternion rotation)
        {
            m_Facing.SetRotation(rotation);
        }

        Quaternion IMovementDriver.Rotation => m_Facing.Rotation;

        Vector3 IMovementDriver.Facing => m_Facing.Facing;

        void IMovementDriver.Face(Vector3 direction)
        {
            m_Facing.Face(direction);
        }

        Quaternion IMovementDriver.RotationAlong(Vector3 direction)
        {
            return SpriteFacing.RotationFacing(direction);
        }

        void IMovementDriver.StartRotation(SetEntityRotationAsyncArgs args)
        {
            m_Facing.StartTurn(args);
        }

        void IMovementDriver.ResumeRotation(RotationState rotationState)
        {
            m_Facing.ResumeTurn(rotationState);
        }

        RotationState IMovementDriver.GetRotationState()
        {
            return m_Facing.Turn;
        }

        Vector3 IMovementDriver.CurrentVelocity
        {
            get
            {
                Vector3 heading = m_ScriptedMove.Active ? m_ScriptedMove.Target - (Vector3)m_Rigidbody.position : m_MoveInput;

                Vector3 currentVelocity = heading.sqrMagnitude < MIN_MOVE_INPUT_SQR
                                              ? Vector3.zero
                                              : heading.normalized * m_Speed;

                return currentVelocity;
            }
        }

        void IMovementDriver.MoveTo(Vector3 target, float stopDistance, bool faceTravel)
        {
            m_ScriptedMove = new ScriptedMove
                             {
                                 Active       = true,
                                 Target       = new Vector3(target.x, target.y, 0f),
                                 StopDistance = stopDistance,
                                 FaceTravel   = faceTravel
                             };
        }

        void IMovementDriver.StopMove()
        {
            m_ScriptedMove.Active = false;
        }

        bool IMovementDriver.IsMovingToTarget => m_ScriptedMove.Active;

        // A walk's own places, whose depth is the level it has come to.
        private void Place(Vector2 position)
        {
            Vector3 from = m_Rigidbody.transform.position;
            Vector3 to   = new Vector3(position.x, position.y, from.z);

            if (m_Bridges != null)
            {
                to.z = m_Bridges.DepthAfter(from, to);
            }

            PlaceAt(to);
        }

        private void PlaceAt(Vector3 position)
        {
            m_Rigidbody.position           = position;
            m_Rigidbody.transform.position = position;
        }

        private void Walk(float deltaTime)
        {
            bool  scripted = m_ScriptedMove.Active;
            float seconds  = scripted ? deltaTime : math.min(deltaTime, WalkFrame.LONGEST_BY_HAND);
            int   parts    = WalkFrame.PartsOf(seconds);
            float part     = seconds / parts;

            for (int i = 0; i < parts && m_ScriptedMove.Active == scripted; i++)
            {
                HandleMovement(part);
            }
        }

        private void HandleMovement(float deltaTime)
        {
            if (m_ScriptedMove.Active)
            {
                HandleScriptedMove(deltaTime);

                return;
            }

            if (m_MoveInput.sqrMagnitude < MIN_MOVE_INPUT_SQR)
            {
                return;
            }

            Vector2 motion = new Vector2(m_MoveInput.x, m_MoveInput.y).normalized * (m_Speed * deltaTime);

            BeginStep(motion);

            Vector2 origin = Settle(m_Rigidbody.position);
            Vector2 target = SweepAndSlide(origin, motion);

            Place(Settle(target));
            m_Facing.Face(m_MoveInput);
        }

        private void HandleScriptedMove(float deltaTime)
        {
            BeginStep(m_ScriptedMove.Motion(m_Rigidbody.position, m_Speed * deltaTime));

            Vector2 origin = Settle(m_Rigidbody.position);
            Vector2 motion = m_ScriptedMove.Motion(origin, m_Speed * deltaTime);
            Vector2 target = Settle(SweepAndSlide(origin, motion));

            Place(target);

            if (m_ScriptedMove.FaceTravel)
            {
                // By the way it goes, not how far: at a high frame rate a step is too small to tell a direction by.
                m_Facing.Face(motion.normalized);
            }

            if (m_ScriptedMove.HasArrived(target))
            {
                m_ScriptedMove.Active = false;
            }
        }

        // In a field with a bridge, what is in the way depends on the level a step leaves and the one it comes to.
        private void BeginStep(Vector2 motion)
        {
            if (m_Bridges == null)
            {
                return;
            }

            m_StepFrom = m_Rigidbody.transform.position;
            m_StepTo   = m_StepFrom + (Vector3)motion;
            m_StepTo.z = m_Bridges.DepthAfter(m_StepFrom, m_StepTo);
        }

        private bool IsInTheWay(Collider2D other)
        {
            return m_Bridges == null || m_Bridges.IsInTheWay(other, m_StepFrom, m_StepTo);
        }

        private Vector2 SweepAndSlide(Vector2 origin, Vector2 motion)
        {
            Vector2 position = origin;

            for (int slide = 0; slide < MAX_SLIDES && motion.sqrMagnitude > MIN_MOTION_SQR; slide++)
            {
                m_Rigidbody.position = position;

                float   distance = motion.magnitude;
                Vector2 heading  = motion / distance;

                int hitCount = m_Rigidbody.Cast(heading, SOLID_ONLY, m_Hits, distance + SKIN_WIDTH);

                if (!TryGetNearestHit(hitCount, out RaycastHit2D nearest))
                {
                    position += motion;

                    break;
                }

                FieldEntity.AddOwnerOf(nearest.collider, m_Pushed);

                float travelled = Mathf.Max(nearest.distance - SKIN_WIDTH, 0f);

                position += heading * travelled;

                Vector2 remaining = motion - heading * travelled;

                motion = remaining - Vector2.Dot(remaining, nearest.normal) * nearest.normal;
            }

            return position;
        }

        /// <summary>
        /// Moves a place a skin's width clear of everything solid by it, noting what is nearer. Unity's sweep meets a
        /// shape only once the two are 0.015 inside each other, further than the skin, so a body kept clear by its sweeps
        /// alone sinks in and is pushed out again, shaking against a slanted wall.
        /// </summary>
        private Vector2 Settle(Vector2 position)
        {
            for (int pass = 0; pass < MAX_SETTLES; pass++)
            {
                Vector2 settled = position;

                for (int i = 0; i < m_SolidColliders.Length; i++)
                {
                    settled = SettleCollider(m_SolidColliders[i], settled);
                }

                if (settled == position)
                {
                    break;
                }

                position = settled;
            }

            return position;
        }

        private Vector2 SettleCollider(Collider2D own, Vector2 position)
        {
            m_Rigidbody.position = position;

            Bounds  bounds = own.bounds;
            Vector2 size   = (Vector2)bounds.size + 2f * SKIN_WIDTH * Vector2.one;
            int     count  = Physics2D.OverlapBox(bounds.center, size, 0f, SOLID_ONLY, m_Overlaps);

            for (int i = 0; i < count; i++)
            {
                Collider2D other = m_Overlaps[i];

                if (other.attachedRigidbody == m_Rigidbody || !IsInTheWay(other))
                {
                    continue;
                }

                m_Rigidbody.position = position;

                ColliderDistance2D separation = own.Distance(other);
                float              nearer     = SKIN_WIDTH - separation.distance;

                if (!separation.isValid || nearer <= MIN_SETTLE)
                {
                    continue;
                }

                if (nearer > MIN_PUSH)
                {
                    FieldEntity.AddOwnerOf(other, m_Pushed);
                }

                if (!FieldEntity.Blocks(other))
                {
                    continue;
                }

                // The normal points from the other shape while they are apart, and into it once they overlap.
                Vector2 outward = separation.isOverlapped ? -separation.normal : separation.normal;

                position += outward * nearer;
            }

            return position;
        }

        private static Collider2D[] GatherSolidColliders(Rigidbody2D body)
        {
            Collider2D[] colliders = body.GetComponentsInChildren<Collider2D>(true);
            int          count     = 0;

            for (int i = 0; i < colliders.Length; i++)
            {
                if (IsSolid(colliders[i], body))
                {
                    count++;
                }
            }

            Collider2D[] solid = new Collider2D[count];
            int          next  = 0;

            for (int i = 0; i < colliders.Length; i++)
            {
                if (IsSolid(colliders[i], body))
                {
                    solid[next++] = colliders[i];
                }
            }

            return solid;
        }

        private static bool IsSolid(Collider2D collider, Rigidbody2D body)
        {
            bool isSolid = !collider.isTrigger && collider.attachedRigidbody == body;

            return isSolid;
        }

        private bool TryGetNearestHit(int hitCount, out RaycastHit2D nearest)
        {
            nearest = default;

            bool found = false;

            for (int i = 0; i < hitCount; i++)
            {
                if (!FieldEntity.Blocks(m_Hits[i].collider) || found && m_Hits[i].distance >= nearest.distance || !IsInTheWay(m_Hits[i].collider))
                {
                    continue;
                }

                nearest = m_Hits[i];
                found   = true;
            }

            return found;
        }
    }
}
