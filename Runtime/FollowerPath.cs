using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// The way one follower takes: from where it stood as the path was laid, straight to the leader, then wherever the
    /// leader has gone since. Kept only as far back as the follower stands — its gap, or further while it catches up,
    /// laid from further back: it then gains on the leader as the leader goes, at twice its pace, rather than jumping.
    /// </summary>
    internal sealed class FollowerPath
    {
        // How far the leader moves before a point is kept, small beside any gap.
        private const float SPACING = 0.05f;

        private readonly List<Vector3> m_Points;
        private readonly float         m_Keep;
        private readonly bool          m_Is2D;
        private          float         m_Behind;

        /// <param name="keep">How far back along the path the follower stands.</param>
        /// <param name="is2D">Whether the leader walks a 2D field.</param>
        internal FollowerPath(float keep, bool is2D)
        {
            m_Points = new List<Vector3>();
            m_Keep   = keep;
            m_Is2D   = is2D;
            m_Behind = keep;
        }

        /// <summary>How far back along the path the follower stands now.</summary>
        internal float Behind => m_Behind;

        /// <summary>The path laid afresh: from where the follower stands, straight to the leader.</summary>
        internal void Lay(Vector3 from, Vector3 leader)
        {
            m_Points.Clear();
            m_Points.Add(from);

            m_Behind = math.max(m_Keep, FollowerDistance.Between(from, leader, m_Is2D));

            if ((leader - from).sqrMagnitude > SPACING * SPACING)
            {
                m_Points.Add(leader);
            }
        }

        /// <summary>The leader has moved here; the path is kept as far back as the follower stands.</summary>
        internal void Record(Vector3 leader)
        {
            if ((leader - m_Points[m_Points.Count - 1]).sqrMagnitude < SPACING * SPACING)
            {
                return;
            }

            m_Behind = math.max(m_Keep, m_Behind - FollowerDistance.Between(leader, m_Points[m_Points.Count - 1], m_Is2D));

            m_Points.Add(leader);

            float length = 0f;

            for (int i = m_Points.Count - 1; i > 0; i--)
            {
                length += FollowerDistance.Between(m_Points[i], m_Points[i - 1], m_Is2D);

                if (length > m_Behind && i > 1)
                {
                    m_Points.RemoveRange(0, i - 1);
                    return;
                }
            }
        }

        /// <summary>
        /// The point <paramref name="distance" /> back along the path from the leader, or the path's start while it is
        /// shorter, so a follower waits where it stood until the leader has gone far enough.
        /// </summary>
        internal Vector3 PointBehind(Vector3 leader, float distance)
        {
            Vector3 ahead = leader;

            for (int i = m_Points.Count - 1; i >= 0; i--)
            {
                float step = FollowerDistance.Between(ahead, m_Points[i], m_Is2D);

                if (step >= distance)
                {
                    return Vector3.Lerp(ahead, m_Points[i], distance / step);
                }

                distance -= step;
                ahead    =  m_Points[i];
            }

            return m_Points[0];
        }
    }
}
