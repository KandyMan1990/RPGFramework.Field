using Unity.Mathematics;

namespace RPGFramework.Field
{
    /// <summary>How a driver that moves a body among colliders shares out a frame's walk.</summary>
    internal static class WalkFrame
    {
        /// <summary>
        /// The most of one frame walked by hand, in seconds. Triggers are seen only on the physics step, so a long hitch
        /// walked whole would carry the player past a doorway unseen.
        /// </summary>
        internal const float LONGEST_BY_HAND = 0.05f;

        private const float LONGEST_PART = 0.02f;

        // A frame that is a whole number of parts but for its rounding is not given one more.
        private const float ROUNDING = 0.001f;

        /// <summary>
        /// How many even parts a walk is made in, so a wall or a corner is met no more coarsely in a long frame than in a
        /// short one.
        /// </summary>
        internal static int PartsOf(float seconds)
        {
            int parts = (int)math.ceil(seconds / LONGEST_PART - ROUNDING);

            return math.max(parts, 1);
        }
    }
}
