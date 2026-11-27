using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// The party on the leader's path, each member a gap behind the one before, placed on it so it passes through
    /// everything. The members start on the leader's spot as a field is entered and spread out behind it as it goes.
    /// </summary>
    public sealed class PathFollowerDriver : IFollowerDriver
    {
        private readonly float  m_Gap;
        private FollowerPath[]  m_Paths;

        /// <param name="gap">How far behind the one before each member walks, in units.</param>
        public PathFollowerDriver(float gap)
        {
            m_Gap   = gap;
            m_Paths = new FollowerPath[0];
        }

        bool IFollowerDriver.ShowsFollowers => true;

        void IFollowerDriver.Reset(IFollowerParty party)
        {
            Resize(party.Count);

            for (int i = 0; i < m_Paths.Length; i++)
            {
                party.Place(i, party.LeaderPosition, party.LeaderFacing);
                m_Paths[i].Lay(party.LeaderPosition, party.LeaderPosition);
            }
        }

        void IFollowerDriver.Gather(IFollowerParty party)
        {
            Resize(party.Count);

            for (int i = 0; i < m_Paths.Length; i++)
            {
                m_Paths[i].Lay(party.PositionOf(i), party.LeaderPosition);
            }
        }

        void IFollowerDriver.Tick(IFollowerParty party, float deltaTime)
        {
            Vector3 leader = party.LeaderPosition;

            for (int i = 0; i < m_Paths.Length && i < party.Count; i++)
            {
                FollowerPath path = m_Paths[i];

                path.Record(leader);

                Vector3 from = party.PositionOf(i);
                Vector3 to   = path.PointBehind(leader, path.Behind);

                if ((to - from).sqrMagnitude > 0.000001f)
                {
                    party.Place(i, to, to - from);
                }
            }
        }

        private void Resize(int count)
        {
            if (m_Paths.Length == count)
            {
                return;
            }

            m_Paths = new FollowerPath[count];

            for (int i = 0; i < count; i++)
            {
                m_Paths[i] = new FollowerPath(m_Gap * (i + 1));
            }
        }
    }
}
