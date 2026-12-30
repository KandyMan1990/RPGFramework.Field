using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// The party around the leader, each member walking with its own movement, colliding as any entity does, to a spot of
    /// its own behind the leader, spread to either side by its place. It runs when far behind and stands once within
    /// reach of its spot. Where it cannot walk straight to its spot, it finds its own way round on a 3D field's ground;
    /// anywhere else, or where that way is barred, it walks the leader's path, only ever forward, to the furthest point
    /// along it it can walk straight to, until it can. It is put at its spot once it has fallen too far behind, as after a
    /// script has moved the leader.
    /// </summary>
    public sealed class AroundTheLeaderFollowerDriver : IFollowerDriver
    {
        // Of the distance: how far a spot moves before a member standing at it walks again, how far behind it runs, and
        // how far to the side the first two stand.
        private const float REACH = 0.5f;
        private const float RUN   = 2f;
        private const float SIDE  = 0.75f;

        // How many of the trail's points apart a member on it looks for the furthest it can walk to.
        private const int TRAIL_STEP = 2;

        private readonly float       m_Distance;
        private readonly float       m_CatchUp;
        private readonly LeaderTrail m_Trail;
        private          bool[]      m_Walking;
        private          int[]       m_OnTrail;

        /// <param name="distance">How far behind the leader each member's spot is, in units; the third and fourth twice it.</param>
        /// <param name="catchUpDistance">How far from its spot a member may fall before it is put there.</param>
        public AroundTheLeaderFollowerDriver(float distance, float catchUpDistance)
        {
            m_Distance = distance;
            m_CatchUp  = catchUpDistance;
            m_Trail    = new LeaderTrail(catchUpDistance);
            m_Walking  = new bool[0];
            m_OnTrail  = new int[0];
        }

        bool IFollowerDriver.ShowsFollowers => true;

        void IFollowerDriver.Reset(IFollowerParty party)
        {
            Begin(party);

            for (int i = 0; i < party.Count; i++)
            {
                Vector3 spot = SpotOf(party, i);

                party.Stop(i);
                party.Place(i, party.IsClear(party.LeaderPosition, spot) ? spot : party.LeaderPosition, party.LeaderFacing);
            }
        }

        void IFollowerDriver.Gather(IFollowerParty party)
        {
            Begin(party);
        }

        void IFollowerDriver.Tick(IFollowerParty party, float deltaTime)
        {
            Vector3 leader = party.LeaderPosition;

            m_Trail.Record(leader);

            for (int i = 0; i < m_Walking.Length && i < party.Count; i++)
            {
                Vector3 spot = SpotOf(party, i);
                Vector3 at   = party.PositionOf(i);
                float   far  = Vector3.ProjectOnPlane(spot - at, party.Up).magnitude;

                if (far > m_CatchUp)
                {
                    party.Stop(i);
                    party.Place(i, party.IsClear(leader, spot) ? spot : m_Trail.Behind(m_Distance), party.LeaderFacing);
                    m_Walking[i] = false;
                    m_OnTrail[i] = -1;
                    continue;
                }

                if (!party.CanWalk(i, spot))
                {
                    // Once on the leader's path it stays on it, as the two may round a wall by different ends.
                    if (m_OnTrail[i] < 0 && party.TryFindWay(i, spot, out Vector3 next) && party.CanWalk(i, next))
                    {
                        party.Walk(i, next, true);
                        m_Walking[i] = true;
                        continue;
                    }

                    // A new point only once the last is reached, and never one behind it, so the walk cannot double back.
                    if (m_OnTrail[i] < 0 || !party.IsWalking(i))
                    {
                        m_OnTrail[i] = Furthest(party, i, m_OnTrail[i] < 0 ? m_Trail.NearestTo(at) : m_OnTrail[i]);
                    }

                    party.Walk(i, m_Trail.At(m_OnTrail[i]), true);
                    m_Walking[i] = true;
                    continue;
                }

                m_OnTrail[i] = -1;

                if (m_Walking[i] && !party.IsWalking(i))
                {
                    m_Walking[i] = false;
                }

                if (m_Walking[i] || far > m_Distance * REACH)
                {
                    party.Walk(i, spot, far > m_Distance * RUN);
                    m_Walking[i] = true;
                }
            }
        }

        private void Begin(IFollowerParty party)
        {
            m_Trail.Lay(party.LeaderPosition, party.Is2D);

            if (m_Walking.Length != party.Count)
            {
                m_Walking = new bool[party.Count];
                m_OnTrail = new int[party.Count];
            }

            System.Array.Clear(m_Walking, 0, m_Walking.Length);

            for (int i = 0; i < m_OnTrail.Length; i++)
            {
                m_OnTrail[i] = -1;
            }
        }

        private Vector3 SpotOf(IFollowerParty party, int follower)
        {
            Vector3 back = -Vector3.ProjectOnPlane(party.LeaderFacing, party.Up).normalized;
            Vector3 side = Vector3.Cross(party.Up, back).normalized;
            int     rank = follower / 2 + 1;
            float   sign = follower % 2 == 0 ? 1f : -1f;

            return party.StepFrom(party.LeaderPosition, back * (m_Distance * rank) + side * (sign * m_Distance * SIDE));
        }

        // The furthest point of the leader's path past `from` the member can walk straight to, so it rounds the corner the
        // leader rounded; failing that, the next, as the leader walked from one to the next.
        private int Furthest(IFollowerParty party, int follower, int from)
        {
            for (int point = m_Trail.Newest; point > from; point -= TRAIL_STEP)
            {
                if (party.CanWalk(follower, m_Trail.At(point)))
                {
                    return point;
                }
            }

            return System.Math.Min(from + 1, m_Trail.Newest);
        }
    }
}
