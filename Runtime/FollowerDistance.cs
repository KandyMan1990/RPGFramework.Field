using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// How far it is between two points of a leader's way. In 2D a bridge is another depth, and going up onto one is no way
    /// at all; in 3D a slope or a stair is.
    /// </summary>
    internal static class FollowerDistance
    {
        internal static float Between(Vector3 from, Vector3 to, bool is2D)
        {
            return is2D ? Vector2.Distance(from, to) : Vector3.Distance(from, to);
        }
    }
}
