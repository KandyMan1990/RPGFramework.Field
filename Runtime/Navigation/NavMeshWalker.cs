using Unity.AI.Navigation.LowLevel;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace RPGFramework.Field.Navigation
{
    /// <summary>
    /// Walks the NavMesh baked for one type of agent. It keeps nothing between calls but its handle on the NavMesh, as a
    /// place on it goes stale when anything near is carved.
    /// </summary>
    internal sealed class NavMeshWalker
    {
        // How far the surface may be from a place said to be on it: its own height is only roughly the ground's, and the
        // floors of a field are further apart than this.
        private const float REACH = 1f;

        // How wide a column counts as straight above or below, so a place on the very edge still finds it.
        private const float COLUMN = 0.05f;

        private const float LONGER = 1.001f;

        // A wall leaves a gap in the surface as wide as a body or more, so steps this long cannot pass over one.
        private const float SIGHT_STEP = 0.25f;
        private const float OFF_THE_LINE = 0.1f;

        private const float SHORTEST_SQR = 1e-12f;

        // A corner nearer than this has been reached, so the way goes on to the next.
        private const float AT_A_CORNER = 0.1f;
        private const int   MAX_CORNERS = 32;

        private readonly int                m_AgentTypeId;
        private readonly NavMeshQueryFilter m_Filter;
        private readonly NavMeshPath        m_Path;
        private readonly Vector3[]          m_Corners;

        private NavWorld m_World;

        internal NavMeshWalker(int agentTypeId)
        {
            m_AgentTypeId = agentTypeId;
            m_Filter      = new NavMeshQueryFilter { agentTypeID = agentTypeId, areaMask = NavMesh.AllAreas };
            m_Path        = new NavMeshPath();
            m_Corners     = new Vector3[MAX_CORNERS];
            m_World       = NavWorld.GetDefaultWorld();
        }

        internal void Dispose()
        {
            m_World.Dispose();
        }

        internal Vector3 Walk(Vector3 from, Vector3 step)
        {
            NavLocation start = m_World.MapLocation(from, Vector3.one * REACH, m_AgentTypeId);

            if (!m_World.IsValid(start))
            {
                return from;
            }

            Vector3 flat = Vector3.ProjectOnPlane(step, Vector3.up);

            if (flat.sqrMagnitude < SHORTEST_SQR)
            {
                return AtGroundHeight(start.position);
            }

            float   length = flat.magnitude;
            Vector3 end    = m_World.MoveLocation(start, start.position + flat).position;
            float   walked = Vector3.Distance(start.position, end);

            // A slope makes the way longer than its length on the flat.
            if (walked > length * LONGER)
            {
                end = m_World.MoveLocation(start, start.position + flat * (length / walked)).position;
            }

            return AtGroundHeight(end);
        }

        internal bool TryFindNearest(Vector3 position, float reach, out Vector3 nearest)
        {
            NavLocation column = m_World.MapLocation(position, new Vector3(COLUMN, reach, COLUMN), m_AgentTypeId);

            if (m_World.IsValid(column))
            {
                nearest = AtGroundHeight(column.position);

                return true;
            }

            bool found = NavMesh.SamplePosition(position, out NavMeshHit hit, reach, m_Filter);

            nearest = found ? hit.position : position;

            return found;
        }

        /// <summary>
        /// Walked rather than cast, as a ray along the NavMesh stops at once when it starts on the edge, where a character
        /// against a wall stands.
        /// </summary>
        internal bool IsClear(Vector3 from, Vector3 to)
        {
            NavLocation at = m_World.MapLocation(from, Vector3.one * REACH, m_AgentTypeId);

            if (!m_World.IsValid(at))
            {
                return false;
            }

            Vector3 start = at.position;
            Vector3 way   = Vector3.ProjectOnPlane(to - start, Vector3.up);
            int     steps = math.max((int)math.ceil(way.magnitude / SIGHT_STEP), 1);

            for (int i = 1; i <= steps; i++)
            {
                Vector3 next = start + way * ((float)i / steps);
                next.y = at.position.y;

                at = m_World.MoveLocation(at, next);

                Vector3 missed = Vector3.ProjectOnPlane(at.position - next, Vector3.up);

                if (missed.sqrMagnitude > OFF_THE_LINE * OFF_THE_LINE)
                {
                    return false;
                }
            }

            // Under it, or over it, is not there.
            return math.abs(at.position.y - to.y) <= REACH;
        }

        internal bool TryFindWay(Vector3 from, Vector3 to, out Vector3 next)
        {
            next = to;

            if (!NavMesh.CalculatePath(from, to, m_Filter, m_Path) || m_Path.status != NavMeshPathStatus.PathComplete)
            {
                return false;
            }

            int count = m_Path.GetCornersNonAlloc(m_Corners);

            for (int i = 1; i < count; i++)
            {
                Vector3 away = Vector3.ProjectOnPlane(m_Corners[i] - from, Vector3.up);

                if (away.sqrMagnitude > AT_A_CORNER * AT_A_CORNER)
                {
                    next = AtGroundHeight(m_Corners[i]);

                    break;
                }
            }

            return true;
        }

        /// <summary>The surface is only roughly at the ground's height; its height mesh, which this reads, is exactly.</summary>
        private Vector3 AtGroundHeight(Vector3 onSurface)
        {
            return NavMesh.SamplePosition(onSurface, out NavMeshHit hit, REACH, m_Filter) ? hit.position : onSurface;
        }
    }
}
