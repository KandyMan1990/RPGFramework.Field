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
        private const float MIN_MOVE_INPUT_SQR = 0.0001f;

        // The ground's own pieces are among what a body overlaps, and stairs can be many.
        private const int MAX_OVERLAPS = 64;

        // On the ground a body rests this far into what stops it, so what it leans on is still met in the next frame.
        private const float CONTACT = 0.001f;

        // Something met almost from above has no way out along the ground.
        private const float MIN_WAY_OUT = 0.2f;

        private readonly Collider[]        m_Overlaps = new Collider[MAX_OVERLAPS];
        private readonly List<FieldEntity> m_Pushed   = new List<FieldEntity>();

        private Collider[] m_SolidColliders;

        private Rigidbody     m_Rigidbody;
        private FieldGround   m_Ground;
        private float         m_Speed;
        private Vector3       m_MoveInput;
        private RotationState m_RotationState;
        private ScriptedMove  m_ScriptedMove;

        /// <summary>
        /// The body is held to the ground, or walks level among the field's colliders where that is null, whatever they
        /// lean like: nothing would bring it down again.
        /// </summary>
        internal void Init(Rigidbody rb, float speed, FieldGround ground)
        {
            m_Rigidbody      = rb;
            m_Ground         = ground;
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
            // A slide, the one move that does not turn, carries a character: it goes straight to its point, off the ground
            // if that is where it is.
            bool alongGround = faceTravel;

            m_ScriptedMove = new ScriptedMove
                             {
                                 Active       = true,
                                 Target       = alongGround && m_Ground != null ? m_Ground.NearestTo(target) : target,
                                 StopDistance = stopDistance,
                                 FaceTravel   = faceTravel,
                                 AlongGround  = alongGround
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
            float   length    = m_Speed * deltaTime;
            Vector3 motion    = direction * length;
            Vector3 target    = m_Ground != null
                                    ? StepOnGround(m_Rigidbody.position, motion, length)
                                    : SweepAndSlide(Depenetrate(m_Rigidbody.position), motion, true);

            Place(target);
            Turn(Quaternion.LookRotation(direction));
        }

        private void HandleScriptedMove(float deltaTime)
        {
            bool    isHeld = m_ScriptedMove.AlongGround && m_Ground != null;
            float   length = m_Speed * deltaTime;
            Vector3 origin = isHeld ? m_Rigidbody.position : Depenetrate(m_Rigidbody.position);
            Vector3 motion = m_ScriptedMove.Motion(origin, length);
            Vector3 target = isHeld ? StepOnGround(origin, motion, length) : SweepAndSlide(origin, motion, false);

            if (m_ScriptedMove.AlongGround && !isHeld)
            {
                target = RiseTo(target, origin.y + m_ScriptedMove.Climb(origin, motion));
            }

            Place(target);

            // By the way it goes, not how far: at a high frame rate a step is too small to tell a direction by.
            Vector3 facing = Vector3.ProjectOnPlane(motion.normalized, Vector3.up);

            if (m_ScriptedMove.FaceTravel && facing.sqrMagnitude > MIN_FACING_SQR)
            {
                Turn(Quaternion.LookRotation(facing));
            }

            // Over its point but still coming down to the ground, it has not arrived.
            if (m_ScriptedMove.HasArrived(target) && (!isHeld || FieldGround.IsOn(target, m_Ground.NearestTo(target))))
            {
                m_ScriptedMove.Active = false;
            }
        }

        /// <summary>
        /// A step held to the ground, and out of whatever is solid that is not part of it. It does not sweep, as a sweep
        /// along the ground keeps hitting the slope or the stairs it is on. A body off the ground goes to the nearest of
        /// it first, <paramref name="length" /> at a time.
        /// </summary>
        private Vector3 StepOnGround(Vector3 origin, Vector3 motion, float length)
        {
            if (!m_Ground.TryFindNearest(origin, out Vector3 nearest))
            {
                return SweepAndSlide(Depenetrate(origin), motion, !m_ScriptedMove.Active);
            }

            if (!FieldGround.IsOn(origin, nearest))
            {
                Vector3 landing = Vector3.MoveTowards(origin, nearest, length);

                return FieldGround.IsOn(landing, nearest) ? nearest : landing;
            }

            Vector3 walked   = m_Ground.Walk(origin, motion);
            Vector3 position = walked;

            for (int slide = 0; slide < MAX_SLIDES; slide++)
            {
                Vector3 clear = PushOutAlongGround(position, motion, out bool wasInside);

                if (!wasInside)
                {
                    return position;
                }

                position = m_Ground.Walk(position, clear - position);
            }

            PushOutAlongGround(position, motion, out bool isInside);

            if (!isInside)
            {
                return position;
            }

            // Wedged between something and the ground's edge, it stays where it was; but if that is inside something too,
            // as when a blocker closes on it, it can still walk out.
            PushOutAlongGround(origin, Vector3.zero, out bool wasAlreadyInside);

            return wasAlreadyInside ? walked : origin;
        }

        /// <summary>
        /// Where a body at a position would stand clear of everything solid that is not part of the ground, moved along
        /// the ground alone.
        /// </summary>
        private Vector3 PushOutAlongGround(Vector3 position, Vector3 motion, out bool wasInside)
        {
            wasInside = false;

            for (int j = 0; j < m_SolidColliders.Length; j++)
            {
                Collider own   = m_SolidColliders[j];
                int      count = FindOverlaps(own, position);

                for (int i = 0; i < count; i++)
                {
                    Collider other = m_Overlaps[i];

                    if (m_Ground.Owns(other) || !TryFindWayOut(own, position, other, out Vector3 outward, out float depth))
                    {
                        continue;
                    }

                    if (!FieldEntity.Blocks(other))
                    {
                        FieldEntity.AddOwnerOf(other, m_Pushed);

                        continue;
                    }

                    if (Vector3.Dot(outward, motion) < 0f)
                    {
                        FieldEntity.AddOwnerOf(other, m_Pushed);
                    }

                    if (depth <= 2f * CONTACT)
                    {
                        continue;
                    }

                    wasInside = true;

                    position += AlongGround(outward, depth - CONTACT);
                }
            }

            return position;
        }

        /// <summary>
        /// The way out of something along the ground alone: further than the depth where the way out leans up or down, as
        /// only its part along the ground is gone, and nowhere where it is almost straight up.
        /// </summary>
        private static Vector3 AlongGround(Vector3 outward, float depth)
        {
            Vector3 flat = Vector3.ProjectOnPlane(outward, Vector3.up);
            float   size = flat.magnitude;

            return size > MIN_WAY_OUT ? flat * (depth / (size * size)) : Vector3.zero;
        }

        /// <summary>
        /// Straight up or down from a position to a height, or until something solid is in the way.
        /// </summary>
        private Vector3 RiseTo(Vector3 position, float height)
        {
            float rise = height - position.y;

            if (rise * rise < MIN_MOTION_SQR)
            {
                return position;
            }

            m_Rigidbody.position = position;

            Vector3 heading  = rise > 0f ? Vector3.up : Vector3.down;
            float   distance = math.abs(rise);

            if (TrySweep(heading, distance + SKIN_WIDTH, out RaycastHit hit))
            {
                distance = math.max(hit.distance - SKIN_WIDTH, 0f);
            }

            return position + heading * distance;
        }

        /// <summary>
        /// A step stopped by what is solid, going on along it. Where it <paramref name="staysLevel" />, what leans is slid
        /// along as though it stood upright, so nothing low or sloping lifts the body.
        /// </summary>
        private Vector3 SweepAndSlide(Vector3 origin, Vector3 motion, bool staysLevel)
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

                Vector3 wall = staysLevel ? Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized : hit.normal;

                position += heading * travelled;
                motion   =  Vector3.ProjectOnPlane(motion - heading * travelled, wall);
            }

            return position;
        }

        /// <summary>
        /// The nearest thing the body would hit. The single-hit sweep cannot skip a collider, so only when it lands on
        /// an entity others may walk through, or on the ground a slide leaves, is every hit asked for — rare enough that
        /// its allocation is not paid in every frame.
        /// </summary>
        private bool TrySweep(Vector3 heading, float distance, out RaycastHit nearest)
        {
            if (!m_Rigidbody.SweepTest(heading, out nearest, distance, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            if (Stops(nearest.collider))
            {
                return true;
            }

            bool found = false;

            RaycastHit[] hits = m_Rigidbody.SweepTestAll(heading, distance, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];

                if (!Stops(hit.collider) || found && hit.distance >= nearest.distance)
                {
                    continue;
                }

                nearest = hit;
                found   = true;
            }

            return found;
        }

        /// <summary>
        /// Out of whatever solid it is inside, as it may be when put there. Out of somebody, along the ground alone, so nobody
        /// put where another stands is lifted onto them: one with no way out but up walks off.
        /// </summary>
        private Vector3 Depenetrate(Vector3 position)
        {
            for (int j = 0; j < m_SolidColliders.Length; j++)
            {
                Collider own   = m_SolidColliders[j];
                int      count = FindOverlaps(own, m_Rigidbody.position);

                for (int i = 0; i < count; i++)
                {
                    Collider other = m_Overlaps[i];

                    if (!TryFindWayOut(own, position, other, out Vector3 outward, out float depth))
                    {
                        continue;
                    }

                    FieldEntity.AddOwnerOf(other, m_Pushed);

                    if (!Stops(other))
                    {
                        continue;
                    }

                    position += FieldEntity.IsPartOfOne(other) ? AlongGround(outward, depth + SKIN_WIDTH) : outward * (depth + SKIN_WIDTH);
                }
            }

            return position;
        }

        /// <summary>What is around one of the body's colliders, were the body at a position; read from m_Overlaps.</summary>
        private int FindOverlaps(Collider own, Vector3 position)
        {
            Bounds  bounds = own.bounds;
            Vector3 centre = bounds.center + (position - m_Rigidbody.position);

            return Physics.OverlapBoxNonAlloc(centre, bounds.extents, m_Overlaps, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>The shortest way out of another collider for one of the body's, were the body at a position.</summary>
        private bool TryFindWayOut(Collider own, Vector3 position, Collider other, out Vector3 outward, out float depth)
        {
            outward = Vector3.zero;
            depth   = 0f;

            if (other.attachedRigidbody == m_Rigidbody)
            {
                return false;
            }

            Transform ownTransform   = own.transform;
            Transform otherTransform = other.transform;
            Vector3   ownPosition    = position + (ownTransform.position - m_Rigidbody.position);

            return Physics.ComputePenetration(own, ownPosition, ownTransform.rotation, other, otherTransform.position, otherTransform.rotation, out outward, out depth);
        }

        /// <summary>Whether a collider stops this body: solid, and not part of the ground it is held to.</summary>
        private bool Stops(Component collider)
        {
            return FieldEntity.Blocks(collider) && (m_Ground == null || !m_Ground.Owns(collider));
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
