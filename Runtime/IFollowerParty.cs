using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// The leader and the members following it, in party order, as a <see cref="IFollowerDriver" /> sees them; where the
    /// driver places a member, the field puts it.
    /// </summary>
    public interface IFollowerParty
    {
        Vector3 LeaderPosition { get; }

        /// <summary>The way the leader faces, along the ground.</summary>
        Vector3 LeaderFacing { get; }

        /// <summary>How many members are following.</summary>
        int Count { get; }

        Vector3 PositionOf(int follower);

        /// <summary>The field's up, square to its ground.</summary>
        Vector3 Up { get; }

        /// <summary>
        /// Whether the field is a 2D one, where a point's depth says which level it is on, over a bridge or under it, and is
        /// no part of how far away it is.
        /// </summary>
        bool Is2D { get; }

        /// <summary>
        /// Puts a following member at a point, facing along <paramref name="facing" /> unless it is zero; its animation
        /// takes the move as walking.
        /// </summary>
        void Place(int follower, Vector3 position, Vector3 facing);

        /// <summary>
        /// Starts or turns a following member walking to a point with its own movement, colliding as any entity does,
        /// facing the way it goes; running at the player's run speed when <paramref name="running" />.
        /// </summary>
        void Walk(int follower, Vector3 to, bool running);

        /// <summary>Stops a following member's walk where it is.</summary>
        void Stop(int follower);

        /// <summary>Whether a following member is still walking to where it was sent.</summary>
        bool IsWalking(int follower);

        /// <summary>
        /// Where a step from a point ends: in a field that holds its characters to its ground, as a walk that way would,
        /// along its slopes and stopped by its edges, so always somewhere that can be walked to; in any other, simply
        /// that far away.
        /// </summary>
        Vector3 StepFrom(Vector3 position, Vector3 step);

        /// <summary>
        /// Whether nothing but entities stands between two points: no wall, and in a tile field no cell it cannot walk.
        /// </summary>
        bool IsClear(Vector3 from, Vector3 to);

        /// <summary>
        /// Whether a following member could walk straight from where it stands to a point with its own movement: its
        /// body's width counted, nothing but entities in the way, and in a tile field by the cells its walk would take.
        /// </summary>
        bool CanWalk(int follower, Vector3 to);

        /// <summary>
        /// The first place to walk to on a following member's own way round to a point; false where there is none, and in
        /// a field that cannot tell, which is any but a 3D one with ground.
        /// </summary>
        bool TryFindWay(int follower, Vector3 to, out Vector3 next);
    }
}
