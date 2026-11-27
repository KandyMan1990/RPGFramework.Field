using System;
using UnityEngine;

namespace RPGFramework.Field.Tests.Followers
{
    /// <summary>
    /// A leader and its followers as plain positions, placed where a driver says. A walk is only noted, its target and
    /// whether it runs, until a test has the member arrive; what is clear between two points is the test's to say.
    /// </summary>
    internal sealed class FakeFollowerParty : IFollowerParty
    {
        internal Vector3                     Leader;
        internal Vector3                     Facing;
        internal Vector3[]                   Positions;
        internal Vector3[]                   Targets;
        internal bool[]                      Walking;
        internal bool[]                      Running;
        internal int                         Placings;
        internal Func<Vector3, Vector3, bool> Clear;

        internal FakeFollowerParty(int followers)
        {
            Leader    = Vector3.zero;
            Facing    = Vector3.forward;
            Positions = new Vector3[followers];
            Targets   = new Vector3[followers];
            Walking   = new bool[followers];
            Running   = new bool[followers];
            Placings  = 0;
            Clear     = Open;
        }

        /// <summary>The member walking reaches where it was sent.</summary>
        internal void Arrive(int follower)
        {
            Positions[follower] = Targets[follower];
            Walking[follower]   = false;
        }

        Vector3 IFollowerParty.LeaderPosition => Leader;

        Vector3 IFollowerParty.LeaderFacing => Facing;

        int IFollowerParty.Count => Positions.Length;

        Vector3 IFollowerParty.Up => Vector3.up;

        Vector3 IFollowerParty.PositionOf(int follower) => Positions[follower];

        void IFollowerParty.Place(int follower, Vector3 position, Vector3 facing)
        {
            Positions[follower] = position;
            Placings++;
        }

        void IFollowerParty.Walk(int follower, Vector3 to, bool running)
        {
            Targets[follower] = to;
            Walking[follower] = true;
            Running[follower] = running;
        }

        void IFollowerParty.Stop(int follower)
        {
            Walking[follower] = false;
        }

        bool IFollowerParty.IsWalking(int follower) => Walking[follower];

        bool IFollowerParty.IsClear(Vector3 from, Vector3 to) => Clear(from, to);

        bool IFollowerParty.CanWalk(int follower, Vector3 to) => Clear(Positions[follower], to);

        private static bool Open(Vector3 from, Vector3 to) => true;
    }
}
