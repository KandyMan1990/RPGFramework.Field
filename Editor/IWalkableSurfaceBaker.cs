using System;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Makes, bakes and saves the ground of 3D fields, for one kind of <see cref="IWalkableSurface" />. Found by type, so
    /// it needs a constructor without arguments; export skips the ground no baker bakes.
    /// </summary>
    public interface IWalkableSurfaceBaker
    {
        /// <summary>A new object with a surface set up to be baked from the colliders put under it.</summary>
        GameObject Create();

        /// <summary>Whether this bakes a surface.</summary>
        bool Bakes(IWalkableSurface surface);

        /// <summary>
        /// Bakes a surface of an opened prefab as it is now, saving nothing, to be asked where its ground is; null when it
        /// bakes to nothing.
        /// </summary>
        IBakedSurface Bake(IWalkableSurface surface);

        /// <summary>
        /// Bakes the ground of each prefab that has one of this kind and saves it beside the prefab, into an asset of its
        /// own, where it is not what was saved before.
        /// </summary>
        void Save(GameObject[] prefabs);
    }

    /// <summary>A surface baked only to be asked about, in its field's own coordinates, until it is disposed of.</summary>
    public interface IBakedSurface : IWalkableSurface, IDisposable
    {
    }
}
