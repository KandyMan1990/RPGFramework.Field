using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// The ground a 3D field holds its characters to, as a component on the object everything solid of that ground is
    /// under. A field with none is walked among its colliders. A game can give ground of its own by implementing it.
    /// </summary>
    public interface IWalkableSurface
    {
        /// <summary>
        /// Where a step along the ground ends: held on the surface, sliding along its edge, and as long on a slope as on
        /// the flat. The step's height is ignored.
        /// </summary>
        Vector3 Walk(Vector3 from, Vector3 step);

        /// <summary>
        /// The surface straight above or below a position, on the floor nearest in height, or failing that the nearest
        /// of it; false when there is none within <paramref name="reach" />.
        /// </summary>
        bool TryFindNearest(Vector3 position, float reach, out Vector3 nearest);

        /// <summary>Whether a straight walk from one point of the surface to another stays on it.</summary>
        bool IsClear(Vector3 from, Vector3 to);

        /// <summary>
        /// The first place to walk straight to on the shortest way round from one point of the surface to another; false
        /// when no way leads there, or when this surface finds none.
        /// </summary>
        bool TryFindWay(Vector3 from, Vector3 to, out Vector3 next);
    }
}
