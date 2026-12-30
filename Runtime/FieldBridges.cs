using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field
{
    /// <summary>
    /// What a 2D field's bridges mean to whoever is in it. A level is a depth: the ground's is 0 and a bridge's is its own,
    /// nearer the camera, so where somebody stands already says which they are on. Only a field with a bridge has one of
    /// these; in any other nobody asks.
    /// </summary>
    internal sealed class FieldBridges
    {
        internal const float GROUND = 0f;

        // How far apart in depth two things may be and still be on one level.
        private const float LEVEL = 0.5f;

        // How far apart a straight way is looked at, short beside any end.
        private const float STEP = 0.25f;

        private readonly FieldBridge[] m_Bridges;

        internal FieldBridges(FieldBridge[] bridges)
        {
            m_Bridges = bridges;

            for (int i = 0; i < bridges.Length; i++)
            {
                bridges[i].Bind();
            }
        }

        /// <summary>The bridges of a 2D field, or null for one with none.</summary>
        internal static FieldBridges In(GameObject field)
        {
            FieldBridge[] bridges = field.GetComponentsInChildren<FieldBridge>(true);

            return bridges.Length > 0 ? new FieldBridges(bridges) : null;
        }

        internal static bool IsSameLevel(float depth, float other)
        {
            return math.abs(depth - other) < LEVEL;
        }

        /// <summary>
        /// Where a point puts somebody: on the level nearest it, and on the bridge where it is in one of its ends. A point on
        /// a bridge's level with no deck under it is left there, as one passed in a jump is.
        /// </summary>
        internal Vector3 Placed(Vector3 point)
        {
            point.z = NearestLevel(point.z);

            if (TryGetEnd(point, out FieldBridge raised))
            {
                point.z = raised.Depth;
            }

            return point;
        }

        /// <summary>
        /// The depth somebody walking is at after a step: up on a bridge once in one of its ends, and down from one once off
        /// its deck. The point stepped to may be at any depth.
        /// </summary>
        internal float DepthAfter(Vector3 from, Vector3 to)
        {
            to.z = from.z;

            if (TryGetEnd(to, out FieldBridge raised))
            {
                return raised.Depth;
            }

            bool onBridge = false;

            for (int i = 0; i < m_Bridges.Length; i++)
            {
                FieldBridge bridge = m_Bridges[i];

                if (!IsSameLevel(from.z, bridge.Depth))
                {
                    continue;
                }

                if (bridge.HasDeckAt(to))
                {
                    return bridge.Depth;
                }

                onBridge = true;
            }

            return onBridge ? Below(to, from.z) : from.z;
        }

        /// <summary>
        /// Whether a step has somewhere to stand at its end, and how deep that is. A bridge is left only from one of its
        /// ends; <paramref name="ground" /> is a tile field's, whose tiles are all there is to stand on, or null.
        /// </summary>
        internal bool TryStep(Vector3 from, Vector3 to, Tilemap ground, out float depth)
        {
            depth = DepthAfter(from, to);

            bool comesDown = depth > from.z && !IsSameLevel(depth, from.z);

            if (comesDown && !TryGetEnd(from, out _))
            {
                return false;
            }

            return ground == null || !IsSameLevel(depth, GROUND) || HasTileAt(ground, to);
        }

        /// <summary>
        /// Goes straight towards a point for as long as that is on one level, or by the one short step that leads to another,
        /// and says where it has reached. False at a bridge's side, which nobody goes off.
        /// </summary>
        internal bool TryWalkOneLevel(Vector3 from, Vector3 to, out Vector3 reached)
        {
            reached = from;

            while ((Vector2)reached != (Vector2)to)
            {
                Vector3 next = Vector2.MoveTowards(reached, to, STEP);

                if (!TryStep(reached, next, null, out float depth))
                {
                    return false;
                }

                bool isOnAnother = !IsSameLevel(depth, reached.z);

                if (isOnAnother && (Vector2)reached != (Vector2)from)
                {
                    break;
                }

                reached = new Vector3(next.x, next.y, depth);

                if (isOnAnother)
                {
                    break;
                }
            }

            return true;
        }

        /// <summary>How far somebody gets going straight on by a distance, stopped at a bridge's side, and on which level.</summary>
        internal Vector3 Walk(Vector3 from, Vector3 distance)
        {
            Vector3 to = from + distance;
            Vector3 at = from;

            while ((Vector2)at != (Vector2)to && TryWalkOneLevel(at, to, out at))
            {
            }

            return at;
        }

        /// <summary>
        /// Whether two can meet, to talk or touch or stand in each other's way: on one level, or either of them in an end,
        /// which belongs to the bridge and to what it stands on.
        /// </summary>
        internal bool Meet(Vector3 one, Vector3 other)
        {
            return IsSameLevel(one.z, other.z) || Reaches(one, other.z) || Reaches(other, one.z);
        }

        /// <summary>
        /// Whether something solid is in the way of a step: an entity where the two would meet, and a wall on the level
        /// stepped from or the one stepped to.
        /// </summary>
        internal bool IsInTheWay(Component solid, Vector3 from, Vector3 to)
        {
            FieldEntity entity = solid.GetComponentInParent<FieldEntity>();

            return entity != null ? Meet(to, entity.transform.position) : IsWallBetween(solid, from.z, to.z);
        }

        /// <summary>Whether a wall stands on one of two levels, or on any between them.</summary>
        internal static bool IsWallBetween(Component wall, float depth, float other)
        {
            float at = wall.transform.position.z;

            return at > math.min(depth, other) - LEVEL && at < math.max(depth, other) + LEVEL;
        }

        /// <summary>The bridge somebody is under, the lowest drawn where there are two; false for one standing in an end.</summary>
        internal bool TryGetBridgeOver(Vector3 position, out FieldBridge over)
        {
            over = null;

            if (TryGetEnd(position, out _))
            {
                return false;
            }

            for (int i = 0; i < m_Bridges.Length; i++)
            {
                FieldBridge bridge = m_Bridges[i];

                bool isOver = bridge.Depth < position.z && !IsSameLevel(bridge.Depth, position.z) && bridge.HasDeckAt(position);

                if (isOver && (over == null || bridge.OrderBeneath < over.OrderBeneath))
                {
                    over = bridge;
                }
            }

            return over != null;
        }

        private bool Reaches(Vector3 point, float depth)
        {
            return TryGetEnd(point, out FieldBridge bridge) && (IsSameLevel(depth, bridge.Depth) || IsSameLevel(depth, Below(point, bridge.Depth)));
        }

        // An end is only its own bridge's and what that stands on: nobody passing under both is lifted onto the upper of two.
        private bool TryGetEnd(Vector3 point, out FieldBridge bridge)
        {
            for (int i = 0; i < m_Bridges.Length; i++)
            {
                bridge = m_Bridges[i];

                if (bridge.HasEndAt(point) && (IsSameLevel(point.z, bridge.Depth) || IsSameLevel(point.z, Below(point, bridge.Depth))))
                {
                    return true;
                }
            }

            bridge = null;

            return false;
        }

        /// <summary>The level next under a depth with something to stand on at a point: a lower bridge's, or the ground's.</summary>
        private float Below(Vector3 point, float depth)
        {
            float below = GROUND;

            for (int i = 0; i < m_Bridges.Length; i++)
            {
                FieldBridge bridge = m_Bridges[i];

                if (bridge.Depth > depth && !IsSameLevel(bridge.Depth, depth) && bridge.Depth < below && bridge.HasDeckAt(point))
                {
                    below = bridge.Depth;
                }
            }

            return below;
        }

        // A member placed along the leader's path is between two levels as it goes from one to the other.
        private float NearestLevel(float depth)
        {
            for (int i = 0; i < m_Bridges.Length; i++)
            {
                if (IsSameLevel(depth, m_Bridges[i].Depth))
                {
                    return m_Bridges[i].Depth;
                }
            }

            return IsSameLevel(depth, GROUND) ? GROUND : depth;
        }

        private static bool HasTileAt(Tilemap ground, Vector3 point)
        {
            point.z = ground.transform.position.z;

            return ground.HasTile(ground.WorldToCell(point));
        }
    }
}
