#if UNITY_EDITOR
using UnityEngine;

namespace RPGFramework.Field
{
    internal sealed partial class FieldModule
    {
        private FieldDebugOverlay m_DebugOverlay;

        /// <summary>
        /// White: the player's facing cone, and a line the way each interactable entity faces. Circles: each
        /// interactable entity's range, green if active and grey if not, with the edges of the arc it must face the
        /// player within, unless that is all the way round. Lines to entities in range: green for the one an interaction would pick,
        /// yellow when the player is not facing it, red when it is not facing the player. Boxes: each area's trigger in
        /// cyan and each gateway's in magenta, grey while it is switched off or its entity hidden, and each blocker's
        /// colliders in red while it blocks and grey while it is open.
        /// </summary>
        private void DrawInteractionDebug()
        {
            if (!FieldDebugDrawing.Interaction)
            {
                m_DebugOverlay?.RemoveFromHierarchy();
                m_DebugOverlay = null;

                return;
            }

            if (m_FieldContext.PlayerEntity == null)
            {
                return;
            }

            if (m_DebugOverlay == null)
            {
                m_DebugOverlay = new FieldDebugOverlay();
                m_RootElement.Add(m_DebugOverlay);
            }

            m_DebugOverlay.Begin(m_FieldModuleMonoBehaviour.Camera);

            FieldEntityComponents player    = m_Entities[m_FieldContext.PlayerEntity.EntityId];
            Vector3               up        = m_FieldModuleMonoBehaviour.Up;
            Vector3               playerPos = player.Entity.transform.position;
            Vector3               forward   = Vector3.ProjectOnPlane(FacingOf(player), up).normalized;
            float                 halfCone  = m_FieldModuleMonoBehaviour.PlayerInteractionAngle / 2f;

            m_DebugOverlay.Line(playerPos, playerPos + Quaternion.AngleAxis(-halfCone, up) * forward * 2f, Color.white);
            m_DebugOverlay.Line(playerPos, playerPos + Quaternion.AngleAxis(halfCone,  up) * forward * 2f, Color.white);

            FieldInteractionTrigger best = GetBestInteractionTrigger();

            foreach (FieldEntityComponents entity in m_Entities.Values)
            {
                FieldInteractionTrigger trigger = entity.InteractionTrigger;

                if (trigger == null)
                {
                    continue;
                }

                Vector3 entityPos     = entity.Entity.transform.position;
                Vector3 entityForward = Vector3.ProjectOnPlane(FacingOf(entity), up).normalized;
                Color   rangeColour   = trigger.IsActive ? Color.green : Color.gray;
                Vector3 arcStart      = Quaternion.AngleAxis(-trigger.InteractionAngle / 2f, up) * entityForward;

                m_DebugOverlay.Arc(entityPos, up, entityForward, 360f, trigger.InteractionRange, rangeColour);
                m_DebugOverlay.Line(entityPos, entityPos + entityForward * trigger.InteractionRange, Color.white);

                // All the way round, both edges would meet behind the entity and read as its facing.
                if (trigger.InteractionAngle < 360f)
                {
                    m_DebugOverlay.Line(entityPos, entityPos + arcStart                                           * trigger.InteractionRange,            rangeColour);
                    m_DebugOverlay.Line(entityPos, entityPos + Quaternion.AngleAxis(trigger.InteractionAngle, up) * arcStart * trigger.InteractionRange, rangeColour);
                }

                if (!trigger.IsActive || !CanMeet(player, entity) || !m_InteractionSearch.IsInReach(playerPos, CandidateOf(entity)))
                {
                    continue;
                }

                bool  ahead   = m_InteractionSearch.IsAheadOfPlayer(playerPos, FacingOf(player), entityPos);
                Color outcome = trigger == best ? Color.green
                                : !ahead        ? Color.yellow
                                                : Color.red;

                m_DebugOverlay.Line(playerPos, entityPos, outcome);
            }

            DrawCollisionTriggers();
            DrawBlockers();

            m_DebugOverlay.End();
        }

        private void DrawCollisionTriggers()
        {
            foreach (FieldEntityComponents entity in m_Entities.Values)
            {
                FieldCollisionTrigger trigger = entity.CollisionTrigger;

                if (trigger == null)
                {
                    continue;
                }

                bool  gateway = entity.Entity.TryGetScriptIndex(FieldScriptType.Gateway, out int _);
                Color colour  = !trigger.IsListening ? Color.gray : gateway ? Color.magenta : Color.cyan;

                DrawColliders(trigger.GetComponents<Collider>(), trigger.GetComponents<Collider2D>(), colour, true);
            }
        }

        /// <summary>
        /// An open blocker's GameObject is inactive, and an inactive collider has no bounds, so only its boxes are drawn.
        /// </summary>
        private void DrawBlockers()
        {
            for (int i = 0; i < m_Blockers.Length; i++)
            {
                FieldBlocker blocker = m_Blockers[i];

                bool blocking = blocker.IsBlocking;

                DrawColliders(blocker.GetComponentsInChildren<Collider>(true), blocker.GetComponentsInChildren<Collider2D>(true), blocking ? Color.red : Color.gray, blocking);
            }
        }

        private void DrawColliders(Collider[] colliders, Collider2D[] colliders2D, Color colour, bool hasBounds)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider    collider = colliders[i];
                BoxCollider box      = collider as BoxCollider;

                if (box != null)
                {
                    m_DebugOverlay.Box(box.transform.localToWorldMatrix, box.center, box.size, colour);
                    continue;
                }

                if (hasBounds)
                {
                    m_DebugOverlay.Bounds(collider.bounds, colour);
                }
            }

            for (int i = 0; i < colliders2D.Length; i++)
            {
                Collider2D    collider = colliders2D[i];
                BoxCollider2D box      = collider as BoxCollider2D;

                if (box != null)
                {
                    m_DebugOverlay.Rectangle(box.transform, box.offset, box.size, colour);
                    continue;
                }

                if (hasBounds)
                {
                    m_DebugOverlay.Bounds(collider.bounds, colour);
                }
            }
        }
    }
}
#endif