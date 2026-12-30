using System;
using UnityEngine;

namespace RPGFramework.Field
{
    public sealed class FieldCollisionTrigger : MonoBehaviour
    {
        internal event Action<int, int> OnEntered;
        internal event Action<int, int> OnGatewayEntered;
        internal event Action<int, int> OnLeft;

        [SerializeField]
        [Tooltip("In a 2D field with a bridge, whether the player is noticed on every level, over the bridge and under it. Unticked, only on this trigger's own")]
        private bool m_EveryLevel;

        private FieldEntity  m_Entity;
        private FieldBridges m_Bridges;
        private FieldEntity  m_PlayerInside;
        private bool         m_PlayerOnLevel;
        private bool         m_IsActive;
        private bool         m_IsEntityShown;
        private int          m_PlayerEntityId;

#if UNITY_EDITOR
        internal bool IsListening => m_IsActive && m_IsEntityShown;
#endif

        private void Awake()
        {
            m_Entity         = GetComponentInParent<FieldEntity>();
            m_Bridges        = null;
            m_PlayerInside   = null;
            m_PlayerOnLevel  = false;
            m_IsActive       = true;
            m_IsEntityShown  = true;
            m_PlayerEntityId = FieldEntity.NO_ENTITY;
        }

        private void OnTriggerEnter(Collider other)
        {
            Enter(other);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Enter(other);
        }

        private void OnTriggerExit(Collider other)
        {
            Leave(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            Leave(other);
        }

        /// <summary>Says which bridges the field has, so only the player on this trigger's own level is noticed.</summary>
        internal void SetBridges(FieldBridges bridges)
        {
            m_Bridges = m_EveryLevel ? null : bridges;
        }

        /// <summary>
        /// Enters or leaves for a player who went up or down while inside, as the physics engine, seeing only across the
        /// field, says nothing then.
        /// </summary>
        internal void CheckLevel()
        {
            if (m_PlayerInside == null)
            {
                return;
            }

            bool onLevel = IsOnLevel(m_PlayerInside);

            if (onLevel == m_PlayerOnLevel)
            {
                return;
            }

            m_PlayerOnLevel = onLevel;

            if (onLevel)
            {
                RaiseEntered(m_PlayerInside);
            }
            else
            {
                RaiseLeft(m_PlayerInside);
            }
        }

        private void Enter(Component other)
        {
            if (m_Bridges != null && TryGetPlayer(other, out FieldEntity player))
            {
                m_PlayerInside  = player;
                m_PlayerOnLevel = IsOnLevel(player);

                if (!m_PlayerOnLevel)
                {
                    return;
                }
            }

            RaiseEntered(other);
        }

        private void Leave(Component other)
        {
            if (m_Bridges != null && TryGetPlayer(other, out _))
            {
                bool left = m_PlayerOnLevel;

                m_PlayerInside  = null;
                m_PlayerOnLevel = false;

                if (!left)
                {
                    return;
                }
            }

            RaiseLeft(other);
        }

        private bool IsOnLevel(FieldEntity player)
        {
            return m_Bridges.Meet(player.transform.position, m_Entity.transform.position);
        }

        private void RaiseEntered(Component other)
        {
            if (TryGetPlayerScript(other, FieldScriptType.OnEnter, out int eventId))
            {
                OnEntered?.Invoke(m_Entity.EntityId, eventId);
            }

            if (TryGetPlayerScript(other, FieldScriptType.Gateway, out int gatewayEventId))
            {
                OnGatewayEntered?.Invoke(m_Entity.EntityId, gatewayEventId);
            }
        }

        private void RaiseLeft(Component other)
        {
            if (TryGetPlayerScript(other, FieldScriptType.OnLeave, out int eventId))
            {
                OnLeft?.Invoke(m_Entity.EntityId, eventId);
            }
        }

        private bool TryGetPlayerScript(Component other, FieldScriptType scriptType, out int eventId)
        {
            eventId = -1;

            if (!m_IsActive || !m_IsEntityShown)
            {
                return false;
            }

            return TryGetPlayer(other, out _) && m_Entity.TryGetScriptIndex(scriptType, out eventId);
        }

        private bool TryGetPlayer(Component other, out FieldEntity player)
        {
            player = other.GetComponentInParent<FieldEntity>();

            return player != null && player.EntityId == m_PlayerEntityId;
        }

        internal void SetActive(bool active)
        {
            m_IsActive = active;
        }

        internal void SetEntityShown(bool shown)
        {
            m_IsEntityShown = shown;
        }

        internal void SetPlayerEntityId(int entityId)
        {
            m_PlayerEntityId = entityId;
        }

#if UNITY_EDITOR
        internal bool EveryLevel => m_EveryLevel;

        internal void SetEveryLevel(bool everyLevel)
        {
            m_EveryLevel = everyLevel;
        }
#endif
    }
}