using System;
using System.Collections.Generic;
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

        private FieldEntity       m_Entity;
        private FieldBridges      m_Bridges;
        private List<FieldEntity> m_Inside;
        private bool              m_PlayerNoticed;
        private bool              m_PlayerChanged;
        private bool              m_IsActive;
        private bool              m_IsEntityShown;
        private int               m_PlayerEntityId;

#if UNITY_EDITOR
        internal bool IsListening => m_IsActive && m_IsEntityShown;
#endif

        private void Awake()
        {
            m_Entity         = GetComponentInParent<FieldEntity>();
            m_Bridges        = null;
            m_Inside         = new List<FieldEntity>();
            m_PlayerNoticed  = false;
            m_PlayerChanged  = false;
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
            CheckPlayer(true);
        }

        /// <summary>
        /// Enters or leaves for an entity that has become the player, once the physics engine has said who is inside. A
        /// gateway is not entered so: nobody leaves the field because somebody else leads.
        /// </summary>
        internal void CheckNewPlayer()
        {
            if (!m_PlayerChanged)
            {
                return;
            }

            m_PlayerChanged = false;

            CheckPlayer(false);
        }

        private void Enter(Component other)
        {
            FieldEntity entity = other.GetComponentInParent<FieldEntity>();

            if (entity == null)
            {
                return;
            }

            // Once for each of its colliders, as each leaves by itself.
            m_Inside.Add(entity);

            CheckPlayer(true);
        }

        private void Leave(Component other)
        {
            m_Inside.Remove(other.GetComponentInParent<FieldEntity>());

            CheckPlayer(true);
        }

        private void CheckPlayer(bool movedIn)
        {
            if (m_PlayerChanged)
            {
                return;
            }

            bool inside = IsPlayerInside();

            if (inside == m_PlayerNoticed)
            {
                return;
            }

            m_PlayerNoticed = inside;

            if (!inside)
            {
                Raise(OnLeft, FieldScriptType.OnLeave);

                return;
            }

            Raise(OnEntered, FieldScriptType.OnEnter);

            if (movedIn)
            {
                Raise(OnGatewayEntered, FieldScriptType.Gateway);
            }
        }

        private bool IsPlayerInside()
        {
            for (int i = 0; i < m_Inside.Count; i++)
            {
                if (m_Inside[i].EntityId == m_PlayerEntityId)
                {
                    return m_Bridges == null || m_Bridges.Meet(m_Inside[i].transform.position, m_Entity.transform.position);
                }
            }

            return false;
        }

        private void Raise(Action<int, int> raised, FieldScriptType scriptType)
        {
            if (m_IsActive && m_IsEntityShown && m_Entity.TryGetScriptIndex(scriptType, out int eventId))
            {
                raised?.Invoke(m_Entity.EntityId, eventId);
            }
        }

        internal void SetActive(bool active)
        {
            m_IsActive = active;
        }

        internal void SetEntityShown(bool shown)
        {
            m_IsEntityShown = shown;
        }

        /// <summary>
        /// Says which entity is the player. As one takes over from another, nothing is entered or left until
        /// <see cref="CheckNewPlayer" />, as the new one may yet be put where the old one stood.
        /// </summary>
        internal void SetPlayerEntityId(int entityId)
        {
            m_PlayerChanged |= m_PlayerEntityId != FieldEntity.NO_ENTITY && entityId != m_PlayerEntityId;
            m_PlayerEntityId =  entityId;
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
