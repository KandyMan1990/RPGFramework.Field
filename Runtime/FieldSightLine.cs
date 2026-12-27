using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field
{
    /// <summary>
    /// Whether a wall stands between two points of a field: anything solid that is not an entity, and in a tile field a
    /// cell with no walkable tile or one a blocker holds. A field with ground to hold its characters to has its edge for a
    /// wall as well. Entities are left out, as they move aside or are walked round.
    /// </summary>
    internal sealed class FieldSightLine
    {
        // Above the ground, so a ray along it does not graze the floor.
        private const float HEIGHT = 0.5f;

        // Of a cell, how far apart a tile field's line is sampled.
        private const float TILE_STEP = 0.25f;

        private readonly FieldDimension  m_Dimension;
        private readonly Tilemap         m_Walkable;
        private readonly FieldGround     m_Ground;
        private readonly FieldBlocker[]  m_Blockers;
        private readonly Vector3         m_Up;
        private readonly RaycastHit[]    m_Hits;
        private readonly RaycastHit2D[]  m_Hits2D;
        private readonly ContactFilter2D m_SolidOnly;

        internal FieldSightLine(FieldDimension dimension, Tilemap walkable, FieldGround ground, FieldBlocker[] blockers, Vector3 up)
        {
            m_Dimension = dimension;
            m_Walkable  = walkable;
            m_Ground    = ground;
            m_Blockers  = blockers;
            m_Up        = up;
            m_Hits      = new RaycastHit[16];
            m_Hits2D    = new RaycastHit2D[16];
            m_SolidOnly = new ContactFilter2D { useTriggers = false };
        }

        internal bool IsClear(Vector3 from, Vector3 to)
        {
            if (m_Walkable != null)
            {
                return IsClearOnTiles(from, to);
            }

            Vector3 delta    = to - from;
            float   distance = delta.magnitude;

            if (distance < 0.0001f)
            {
                return true;
            }

            Vector3 direction = delta / distance;

            if (m_Dimension == FieldDimension.TwoD)
            {
                int count2D = Physics2D.Raycast(from, direction, m_SolidOnly, m_Hits2D, distance);

                for (int i = 0; i < count2D; i++)
                {
                    if (IsWall(m_Hits2D[i].collider))
                    {
                        return false;
                    }
                }

                return true;
            }

            if (m_Ground != null && !m_Ground.IsClear(from, to))
            {
                return false;
            }

            int count = Physics.RaycastNonAlloc(from + m_Up * HEIGHT, direction, m_Hits, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                if (IsWall(m_Hits[i].collider))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Whether a body could walk straight from where it stands to a point, as its own movement would: a free field's
        /// rigidbody cast along the way, nothing but entities in it; a tile field's cells taken as its walk takes them,
        /// across the grid first, then along it.
        /// </summary>
        internal bool CanWalk(Component body, Vector3 from, Vector3 to)
        {
            if (m_Walkable != null)
            {
                return CanWalkOnTiles(from, to);
            }

            Vector3 delta    = to - from;
            float   distance = delta.magnitude;

            if (distance < 0.0001f)
            {
                return true;
            }

            Vector3     direction = delta / distance;
            Rigidbody2D body2D    = body as Rigidbody2D;
            Rigidbody   body3D    = body as Rigidbody;

            if (body2D != null)
            {
                int count = body2D.Cast(direction, m_SolidOnly, m_Hits2D, distance);

                for (int i = 0; i < count; i++)
                {
                    if (IsWall(m_Hits2D[i].collider))
                    {
                        return false;
                    }
                }

                return true;
            }

            if (body3D != null)
            {
                return (m_Ground == null || m_Ground.IsClear(from, to)) && IsBodyClear(body3D, direction, distance);
            }

            return IsClear(from, to);
        }

        private bool IsBodyClear(Rigidbody body, Vector3 direction, float distance)
        {
            if (!body.SweepTest(direction, out RaycastHit first, distance, QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            // The first thing in the way alone: an entity there is walked round, as it moves.
            if (m_Ground == null || !m_Ground.Owns(first.collider))
            {
                return !IsWall(first.collider);
            }

            // The ground itself, as at the foot of a slope. Only then is every hit asked for, as that allocates.
            RaycastHit[] hits = body.SweepTestAll(direction, distance, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
            {
                if (IsWall(hits[i].collider))
                {
                    return false;
                }
            }

            return true;
        }

        private bool CanWalkOnTiles(Vector3 from, Vector3 to)
        {
            Vector3Int cell = m_Walkable.WorldToCell(from);
            Vector3Int goal = m_Walkable.WorldToCell(to);

            goal.z = cell.z;

            while (cell != goal)
            {
                cell += cell.x != goal.x
                            ? new Vector3Int(System.Math.Sign(goal.x - cell.x), 0, 0)
                            : new Vector3Int(0, System.Math.Sign(goal.y - cell.y), 0);

                if (!m_Walkable.HasTile(cell) || IsBlocked(m_Walkable.GetCellCenterWorld(cell)))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsClearOnTiles(Vector3 from, Vector3 to)
        {
            float step  = Mathf.Min(m_Walkable.layoutGrid.cellSize.x, m_Walkable.layoutGrid.cellSize.y) * TILE_STEP;
            int   steps = Mathf.CeilToInt(Vector3.Distance(from, to) / step);

            for (int i = 0; i <= steps; i++)
            {
                Vector3Int cell = m_Walkable.WorldToCell(Vector3.Lerp(from, to, steps == 0 ? 1f : (float)i / steps));

                if (!m_Walkable.HasTile(cell) || IsBlocked(m_Walkable.GetCellCenterWorld(cell)))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsBlocked(Vector3 centre)
        {
            for (int i = 0; i < m_Blockers.Length; i++)
            {
                if (m_Blockers[i].BlocksCell(centre))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsWall(Component collider)
        {
            return collider.GetComponentInParent<FieldEntity>() == null && (m_Ground == null || !m_Ground.Owns(collider));
        }
    }
}
