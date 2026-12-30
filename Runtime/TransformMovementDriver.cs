using System.Collections.Generic;
using RPGFramework.Field.FieldVmArgs;
using RPGFramework.Field.Utils;
using Unity.Mathematics;
using UnityEngine;

namespace RPGFramework.Field
{
    internal sealed class TransformMovementDriver : MonoBehaviour, IMovementDriver
    {
        private const float MIN_MOVE_INPUT_SQR = 0.0001f;

        private Transform     m_Transform;
        private float         m_Speed;
        private Vector3       m_MoveInput;
        private RotationState m_RotationState;
        private ScriptedMove  m_ScriptedMove;
        private SpriteFacing  m_SpriteFacing;
        private FieldBridges  m_Bridges;

        public void Init(Transform entityTransform, float speed, FieldDimension dimension, FieldBridges bridges)
        {
            m_Transform     = entityTransform;
            m_Bridges       = bridges;
            m_Speed         = speed;
            m_RotationState = default;
            m_SpriteFacing  = dimension == FieldDimension.TwoD ? new SpriteFacing() : null;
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
            HandleMovement(deltaTime);

            if (m_SpriteFacing != null)
            {
                m_SpriteFacing.Tick(deltaTime);
            }
            else
            {
                HandleRotation(deltaTime);
            }
        }

        void IMovementDriver.SetPosition(Vector3 position)
        {
            m_Transform.position = m_Bridges != null ? m_Bridges.Placed(position) : position;
        }

        void IMovementDriver.SetRotation(Quaternion rotation)
        {
            if (m_SpriteFacing != null)
            {
                m_SpriteFacing.SetRotation(rotation);
                return;
            }

            m_Transform.rotation = rotation;
        }

        Quaternion IMovementDriver.Rotation => m_SpriteFacing != null ? m_SpriteFacing.Rotation : m_Transform.rotation;

        Vector3 IMovementDriver.Facing => m_SpriteFacing != null ? m_SpriteFacing.Facing : Vector3.ProjectOnPlane(m_Transform.forward, Vector3.up).normalized;

        void IMovementDriver.Face(Vector3 direction)
        {
            FaceAlong(direction);
        }

        Quaternion IMovementDriver.RotationAlong(Vector3 direction)
        {
            return m_SpriteFacing != null ? SpriteFacing.RotationFacing(direction) : Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Vector3.up));
        }

        void IMovementDriver.StartRotation(SetEntityRotationAsyncArgs args)
        {
            if (m_SpriteFacing != null)
            {
                m_SpriteFacing.StartTurn(args);
                return;
            }

            m_RotationState = new RotationState
                              {
                                      Active        = true,
                                      Start         = m_Transform.rotation,
                                      Target        = RotationUtility.AdjustDirection(m_Transform.rotation, args.Rotation, args.RotationDirection),
                                      Elapsed       = 0f,
                                      Duration      = args.Duration,
                                      Interpolation = args.RotationType
                              };
        }

        void IMovementDriver.ResumeRotation(RotationState rotationState)
        {
            if (m_SpriteFacing != null)
            {
                m_SpriteFacing.ResumeTurn(rotationState);
                return;
            }

            m_RotationState = rotationState;
        }

        RotationState IMovementDriver.GetRotationState()
        {
            return m_SpriteFacing != null ? m_SpriteFacing.Turn : m_RotationState;
        }

        Vector3 IMovementDriver.CurrentVelocity
        {
            get
            {
                Vector3 heading = m_ScriptedMove.Active ? m_ScriptedMove.Target - m_Transform.position : m_MoveInput;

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

            KeepOwnDepth();
        }

        void IMovementDriver.StopMove()
        {
            m_ScriptedMove.Active = false;
        }

        bool IMovementDriver.IsMovingToTarget => m_ScriptedMove.Active;

        IReadOnlyList<FieldEntity> IMovementDriver.Pushed => System.Array.Empty<FieldEntity>();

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

            Move(direction * (m_Speed * deltaTime));

            FaceAlong(direction);
        }

        private void HandleScriptedMove(float deltaTime)
        {
            Vector3 motion = m_ScriptedMove.Motion(m_Transform.position, m_Speed * deltaTime);

            Move(motion);
            KeepOwnDepth();

            if (m_ScriptedMove.FaceTravel)
            {
                // By the way it goes, not how far: at a high frame rate a step is too small to tell a direction by.
                FaceAlong(motion.normalized);
            }

            if (m_ScriptedMove.HasArrived(m_Transform.position))
            {
                m_ScriptedMove.Active = false;
            }
        }

        private void Move(Vector3 motion)
        {
            Vector3 to = m_Transform.position + motion;

            if (m_Bridges != null)
            {
                to.z = m_Bridges.DepthAfter(m_Transform.position, to);
            }

            m_Transform.position = to;
        }

        // In 2D a depth is the level a walk comes to by itself, never part of the way it goes.
        private void KeepOwnDepth()
        {
            if (m_SpriteFacing != null)
            {
                m_ScriptedMove.Target.z = m_Transform.position.z;
            }
        }

        private void FaceAlong(Vector3 direction)
        {
            if (m_SpriteFacing != null)
            {
                m_SpriteFacing.Face(direction);
                return;
            }

            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);

            if (flat.sqrMagnitude > MIN_MOVE_INPUT_SQR)
            {
                m_Transform.forward = flat.normalized;
            }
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

            m_Transform.rotation = Quaternion.Slerp(m_RotationState.Start, m_RotationState.Target, t);

            if (m_RotationState.Elapsed >= m_RotationState.Duration)
            {
                m_Transform.rotation = m_RotationState.Target;

                m_RotationState.Active = false;
            }
        }
    }
}
