using System.Collections.Generic;
using RPGFramework.Field.FieldVmArgs;
using RPGFramework.Field.Utils;
using Unity.Mathematics;
using UnityEngine;

namespace RPGFramework.Field
{
    internal sealed class Rigidbody3DMovementDriver : MonoBehaviour, IMovementDriver
    {
        private const float SKIN_WIDTH         = 0.01f;
        private const int   MAX_SLIDES         = 3;
        private const float MIN_MOTION_SQR     = 1e-10f;
        private const float MIN_FACING_SQR     = 0.000001f;
        private const int   MAX_OVERLAPS       = 16;
        private const float MIN_MOVE_INPUT_SQR = 0.0001f;

        private readonly Collider[]        m_Overlaps = new Collider[MAX_OVERLAPS];
        private readonly List<FieldEntity> m_Pushed   = new List<FieldEntity>();

        private Collider[] m_SolidColliders;

        private Rigidbody     m_Rigidbody;
        private float         m_Speed;
        private Vector3       m_MoveInput;
        private RotationState m_RotationState;
        private ScriptedMove  m_ScriptedMove;

        public void Init(Rigidbody rb, float speed)
        {
            m_Rigidbody      = rb;
            m_Speed          = speed;
            m_RotationState  = default;
            m_SolidColliders = GatherSolidColliders(rb);

            // The body is placed in every frame, so Unity's smoothing would only draw it late.
            rb.interpolation = RigidbodyInterpolation.None;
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
            HandleRotation(deltaTime);
        }
        IReadOnlyList<FieldEntity> IMovementDriver.Pushed => m_Pushed;

        void IMovementDriver.SetPosition(Vector3 position)
        {
            Place(position);
        }

        void IMovementDriver.SetRotation(Quaternion rotation)
        {
            Turn(rotation);
        }

        Quaternion IMovementDriver.Rotation => m_Rigidbody.rotation;

        Vector3 IMovementDriver.Facing => Vector3.ProjectOnPlane(m_Rigidbody.rotation * Vector3.forward, Vector3.up).normalized;

        void IMovementDriver.Face(Vector3 direction)
        {
            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);

            if (flat.sqrMagnitude < MIN_FACING_SQR)
            {
                return;
            }

            Turn(Quaternion.LookRotation(flat));
        }

        Quaternion IMovementDriver.RotationAlong(Vector3 direction)
        {
            return Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Vector3.up));
        }

        void IMovementDriver.StartRotation(SetEntityRotationAsyncArgs args)
        {
            m_RotationState = new RotationState
                              {
                                  Active        = true,
                                  Start         = m_Rigidbody.rotation,
                                  Target        = RotationUtility.AdjustDirection(m_Rigidbody.rotation, args.Rotation, args.RotationDirection),
                                  Elapsed       = 0f,
                                  Duration      = args.Duration,
                                  Interpolation = args.RotationType
                              };
        }

        void IMovementDriver.ResumeRotation(RotationState rotationState)
        {
            m_RotationState = rotationState;
        }

        RotationState IMovementDriver.GetRotationState()
        {
            return m_RotationState;
        }

        Vector3 IMovementDriver.CurrentVelocity
        {
            get
            {
                Vector3 heading = m_ScriptedMove.Active ? m_ScriptedMove.Target - m_Rigidbody.position : m_MoveInput;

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
                                 Target       = target,
                                 StopDistance = stopDistance,
                                 FaceTravel   = faceTravel
                             };
        }

        void IMovementDriver.StopMove()
        {
            m_ScriptedMove.Active = false;
        }

        bool IMovementDriver.IsMovingToTarget => m_ScriptedMove.Active;

        private void Place(Vector3 position)
        {
            m_Rigidbody.position           = position;
            m_Rigidbody.transform.position = position;
        }

        private void Turn(Quaternion rotation)
        {
            m_Rigidbody.rotation           = rotation;
            m_Rigidbody.transform.rotation = rotation;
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

            Vector3 direction = m_MoveInput.normalized;
            Vector3 origin    = Depenetrate(m_Rigidbody.position);
            Vector3 target    = SweepAndSlide(origin, direction * (m_Speed * deltaTime));

            Place(target);
            Turn(Quaternion.LookRotation(direction));
        }

        private void HandleScriptedMove(float deltaTime)
        {
            Vector3 origin = Depenetrate(m_Rigidbody.position);
            Vector3 motion = m_ScriptedMove.Motion(origin, m_Speed * deltaTime);
            Vector3 target = SweepAndSlide(origin, motion);

            Place(target);

            // By the way it goes, not how far: at a high frame rate a step is too small to tell a direction by.
            Vector3 facing = Vector3.ProjectOnPlane(motion.normalized, Vector3.up);

            if (m_ScriptedMove.FaceTravel && facing.sqrMagnitude > MIN_FACING_SQR)
            {
                Turn(Quaternion.LookRotation(facing));
            }

            if (m_ScriptedMove.HasArrived(target))
            {
                m_ScriptedMove.Active = false;
            }
        }

        private Vector3 SweepAndSlide(Vector3 origin, Vector3 motion)
        {
            Vector3 position = origin;

            for (int slide = 0; slide < MAX_SLIDES && motion.sqrMagnitude > MIN_MOTION_SQR; slide++)
            {
                m_Rigidbody.position = position;

                float   distance = motion.magnitude;
                Vector3 heading  = motion / distance;

                if (!TrySweep(heading, distance + SKIN_WIDTH, out RaycastHit hit))
                {
                    position += motion;

                    break;
                }

                FieldEntity.AddOwnerOf(hit.collider, m_Pushed);

                float travelled = Mathf.Max(hit.distance - SKIN_WIDTH, 0f);

                position += heading * travelled;
                motion   =  Vector3.ProjectOnPlane(motion - heading * travelled, hit.normal);
            }

            return position;
        }

        /// <summary>
        /// The nearest thing the body would hit. The single-hit sweep cannot skip a collider, so only when it lands on
        /// an entity others may walk through is every hit asked for — rare enough that its allocation is not paid in
        /// every frame.
        /// </summary>
        private bool TrySweep(Vector3 heading, float distance, out RaycastHit nearest)
        {
            if (!m_Rigidbody.SweepTest(heading, out nearest, distance, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            if (FieldEntity.Blocks(nearest.collider))
            {
                return true;
            }

            bool found = false;

            RaycastHit[] hits = m_Rigidbody.SweepTestAll(heading, distance, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];

                if (!FieldEntity.Blocks(hit.collider) || found && hit.distance >= nearest.distance)
                {
                    continue;
                }

                nearest = hit;
                found   = true;
            }

            return found;
        }

        private Vector3 Depenetrate(Vector3 position)
        {
            for (int j = 0; j < m_SolidColliders.Length; j++)
            {
                Collider own = m_SolidColliders[j];

                Bounds bounds = own.bounds;

                int count = Physics.OverlapBoxNonAlloc(bounds.center, bounds.extents, m_Overlaps, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);

                Vector3 offset = own.transform.position - m_Rigidbody.position;

                for (int i = 0; i < count; i++)
                {
                    Collider other = m_Overlaps[i];

                    if (other.attachedRigidbody == m_Rigidbody)
                    {
                        continue;
                    }

                    Transform otherTransform = other.transform;

                    if (!Physics.ComputePenetration(own, position + offset, own.transform.rotation, other, otherTransform.position, otherTransform.rotation, out Vector3 outward, out float depth))
                    {
                        continue;
                    }

                    FieldEntity.AddOwnerOf(other, m_Pushed);

                    if (!FieldEntity.Blocks(other))
                    {
                        continue;
                    }

                    position += outward * (depth + SKIN_WIDTH);
                }
            }

            return position;
        }

        private static Collider[] GatherSolidColliders(Rigidbody body)
        {
            Collider[] colliders = body.GetComponentsInChildren<Collider>(true);
            int        count     = 0;

            for (int i = 0; i < colliders.Length; i++)
            {
                if (IsSolid(colliders[i], body))
                {
                    count++;
                }
            }

            Collider[] solid = new Collider[count];
            int        next  = 0;

            for (int i = 0; i < colliders.Length; i++)
            {
                if (IsSolid(colliders[i], body))
                {
                    solid[next++] = colliders[i];
                }
            }

            return solid;
        }

        private static bool IsSolid(Collider collider, Rigidbody body)
        {
            bool isSolid = !collider.isTrigger && collider.attachedRigidbody == body;

            return isSolid;
        }

        private void HandleRotation(float deltaTime)
        {
            if (!m_RotationState.Active)
            {
                return;
            }

            m_RotationState.Elapsed += deltaTime;

            float t = math.clamp(m_RotationState.Elapsed / m_RotationState.Duration, 0f, 1f);
            t = EasingCurve.Apply(t, m_RotationState.Interpolation);

            Quaternion rot = Quaternion.Slerp(m_RotationState.Start, m_RotationState.Target, t);

            Turn(rot);

            if (m_RotationState.Elapsed >= m_RotationState.Duration)
            {
                Turn(m_RotationState.Target);

                m_RotationState.Active = false;
            }
        }
    }
}
