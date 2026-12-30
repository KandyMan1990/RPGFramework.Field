using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// A point a script has sent an entity to. The drivers that go straight to it step toward it in place of the
    /// player's input, so the arithmetic of approaching and arriving lives here rather than in each; the tile driver
    /// walks to it a tile at a time.
    /// </summary>
    internal struct ScriptedMove
    {
        private const float ARRIVAL_DISTANCE = 0.001f;

        internal bool    Active;
        internal Vector3 Target;
        internal float   StopDistance;
        internal bool    FaceTravel;

        /// <summary>
        /// Whether the way is measured along the ground, for a body that walks: a target written at slightly the wrong height
        /// is still reached.
        /// </summary>
        internal bool AlongGround;

        /// <summary>
        /// How far to move toward the target this step, going no further than <paramref name="maxDistance" /> and
        /// stopping <see cref="StopDistance" /> short of it.
        /// </summary>
        internal readonly Vector3 Motion(Vector3 position, float maxDistance)
        {
            Vector3 toTarget = ToTarget(position);
            float   distance = toTarget.magnitude;
            float   travel   = Mathf.Min(distance - StopDistance, maxDistance);

            Vector3 motion = travel > 0f ? toTarget / distance * travel : Vector3.zero;

            return motion;
        }

        /// <summary>
        /// The part of the height still to go that belongs to a <paramref name="motion" /> along the ground, so the height
        /// and the way end together.
        /// </summary>
        internal readonly float Climb(Vector3 position, Vector3 motion)
        {
            float distance = ToTarget(position).magnitude;

            return distance > 0f ? (Target.y - position.y) * motion.magnitude / distance : 0f;
        }

        /// <summary>
        /// Judged from where the body ended up rather than where it was sent, so one blocked short of the target is
        /// still travelling and keeps trying.
        /// </summary>
        internal readonly bool HasArrived(Vector3 position)
        {
            bool hasArrived = ToTarget(position).magnitude <= StopDistance + ARRIVAL_DISTANCE;

            return hasArrived;
        }

        private readonly Vector3 ToTarget(Vector3 position)
        {
            Vector3 toTarget = Target - position;

            return AlongGround ? Vector3.ProjectOnPlane(toTarget, Vector3.up) : toTarget;
        }
    }
}
