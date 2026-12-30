using System.Collections.Generic;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// The leader's path as points a little apart, each numbered as it is kept, so a member walking it can go only
    /// forward. Kept only as far back as its length.
    /// </summary>
    internal sealed class LeaderTrail
    {
        // How far the leader moves before a point is kept: under half a tile, so each point is a tile's step from the last.
        private const float SPACING = 0.25f;

        private readonly List<Vector3> m_Points;
        private readonly float         m_Length;
        private          int           m_First;
        private          bool          m_Is2D;

        internal LeaderTrail(float length)
        {
            m_Points = new List<Vector3>();
            m_Length = length;
            m_First  = 0;
            m_Is2D   = false;
        }

        /// <summary>The newest point's number.</summary>
        internal int Newest => m_First + m_Points.Count - 1;

        /// <summary>The trail begun again on the leader's spot, its numbers from nought.</summary>
        internal void Lay(Vector3 leader, bool is2D)
        {
            m_Points.Clear();
            m_Points.Add(leader);
            m_First = 0;
            m_Is2D  = is2D;
        }

        /// <summary>The leader has moved here; the trail is kept as far back as its length.</summary>
        internal void Record(Vector3 leader)
        {
            if ((leader - m_Points[m_Points.Count - 1]).sqrMagnitude < SPACING * SPACING)
            {
                return;
            }

            m_Points.Add(leader);

            float length = 0f;

            for (int i = m_Points.Count - 1; i > 0; i--)
            {
                length += FollowerDistance.Between(m_Points[i], m_Points[i - 1], m_Is2D);

                if (length > m_Length)
                {
                    m_Points.RemoveRange(0, i - 1);
                    m_First += i - 1;

                    return;
                }
            }
        }

        /// <summary>A point by its number; one no longer kept is the oldest that is.</summary>
        internal Vector3 At(int number)
        {
            return m_Points[Mathf.Clamp(number - m_First, 0, m_Points.Count - 1)];
        }

        /// <summary>The number of the point nearest a position.</summary>
        internal int NearestTo(Vector3 position)
        {
            int   nearest = 0;
            float best    = float.MaxValue;

            for (int i = 0; i < m_Points.Count; i++)
            {
                float distance = (m_Points[i] - position).sqrMagnitude;

                if (distance < best)
                {
                    best    = distance;
                    nearest = i;
                }
            }

            return m_First + nearest;
        }

        /// <summary>The newest point at least <paramref name="distance" /> back along the trail, or the oldest.</summary>
        internal Vector3 Behind(float distance)
        {
            float travelled = 0f;

            for (int i = m_Points.Count - 1; i > 0; i--)
            {
                travelled += FollowerDistance.Between(m_Points[i], m_Points[i - 1], m_Is2D);

                if (travelled >= distance)
                {
                    return m_Points[i - 1];
                }
            }

            return m_Points[0];
        }
    }
}
