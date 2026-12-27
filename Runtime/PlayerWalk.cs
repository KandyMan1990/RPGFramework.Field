using Unity.Mathematics;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// How far the player's body really moved each frame, and how long that is at its speed: measured by distance, so
    /// walking at a wall is no walk. Never more than a frame's, so being put somewhere is no long walk.
    /// </summary>
    internal sealed class PlayerWalk
    {
        private Vector3 m_Last;

        internal PlayerWalk()
        {
            m_Last = Vector3.zero;
        }

        internal PlayerWalkArgs Take(Vector3 position, float speed, bool running, float deltaTime)
        {
            float moved = math.distance(m_Last, position);

            m_Last = position;

            float distance = math.min(moved, speed * deltaTime);
            float seconds  = speed > 0f ? distance / speed : 0f;

            return new PlayerWalkArgs(seconds, distance, position, running);
        }
    }
}
