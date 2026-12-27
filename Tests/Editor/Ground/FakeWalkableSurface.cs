using UnityEngine;

namespace RPGFramework.Field.Tests.Ground
{
    /// <summary>Ground rising along z by a steepness, or level, with an edge at a place across it that a walk slides along.</summary>
    internal sealed class FakeWalkableSurface : IWalkableSurface
    {
        internal float Steepness;
        internal float Edge = float.MaxValue;

        internal Vector3 At(float x, float z)
        {
            return new Vector3(Mathf.Min(x, Edge), z * Steepness, z);
        }

        Vector3 IWalkableSurface.Walk(Vector3 from, Vector3 step)
        {
            return At(from.x + step.x, from.z + step.z);
        }

        bool IWalkableSurface.TryFindNearest(Vector3 position, float reach, out Vector3 nearest)
        {
            nearest = At(position.x, position.z);

            return Vector3.Distance(position, nearest) <= reach;
        }

        bool IWalkableSurface.IsClear(Vector3 from, Vector3 to)
        {
            return to.x <= Edge;
        }

        bool IWalkableSurface.TryFindWay(Vector3 from, Vector3 to, out Vector3 next)
        {
            next = to;

            return false;
        }
    }
}
