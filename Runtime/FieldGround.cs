using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// A 3D field's walkable surface and the object it is on. What is solid under that object is part of the surface, so
    /// its colliders stop nobody; what is solid outside it stops a character as in any field.
    /// </summary>
    internal sealed class FieldGround
    {
        // Far enough for the steepest slope a party spreads over; only something put well off the ground looks further.
        private const float NEAR = 3f;
        private const float FAR  = 100f;

        // Off the ground by more than this, a character walks back to it rather than being put on it.
        private const float OFF_THE_GROUND = 0.1f;

        private readonly IWalkableSurface m_Surface;
        private readonly Transform        m_Root;

        internal FieldGround(IWalkableSurface surface, Transform root)
        {
            m_Surface = surface;
            m_Root    = root;
        }

        /// <summary>The ground of a field, or null for one walked among its colliders.</summary>
        internal static FieldGround In(GameObject field)
        {
            IWalkableSurface surface   = field.GetComponentInChildren<IWalkableSurface>();
            Component        component = surface as Component;

            return component != null ? new FieldGround(surface, component.transform) : null;
        }

        internal bool Owns(Component collider)
        {
            return collider.transform.IsChildOf(m_Root);
        }

        internal Vector3 Walk(Vector3 from, Vector3 step)
        {
            return m_Surface.Walk(from, step);
        }

        internal bool IsClear(Vector3 from, Vector3 to)
        {
            return m_Surface.IsClear(from, to);
        }

        internal bool TryFindWay(Vector3 from, Vector3 to, out Vector3 next)
        {
            return m_Surface.TryFindWay(from, to, out next);
        }

        internal bool TryFindNearest(Vector3 position, out Vector3 nearest)
        {
            return m_Surface.TryFindNearest(position, NEAR, out nearest) || m_Surface.TryFindNearest(position, FAR, out nearest);
        }

        /// <summary>The ground nearest a position, or the position itself where there is none.</summary>
        internal Vector3 NearestTo(Vector3 position)
        {
            return TryFindNearest(position, out Vector3 nearest) ? nearest : position;
        }

        /// <summary>Whether a position is on the ground, given the ground nearest it.</summary>
        internal static bool IsOn(Vector3 position, Vector3 nearest)
        {
            return (nearest - position).sqrMagnitude <= OFF_THE_GROUND * OFF_THE_GROUND;
        }
    }
}
