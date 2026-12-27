using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>What in the project can bake a 3D field's ground: Field's own only where AI Navigation is installed.</summary>
    internal sealed class WalkableSurfaceBakers
    {
        private readonly List<IWalkableSurfaceBaker> m_Bakers;

        internal WalkableSurfaceBakers()
        {
            TypeCache.TypeCollection types = TypeCache.GetTypesDerivedFrom<IWalkableSurfaceBaker>();

            m_Bakers = new List<IWalkableSurfaceBaker>(types.Count);

            for (int i = 0; i < types.Count; i++)
            {
                if (!types[i].IsAbstract)
                {
                    m_Bakers.Add((IWalkableSurfaceBaker)Activator.CreateInstance(types[i]));
                }
            }
        }

        /// <summary>The baker a new surface is made with, or null where there is none.</summary>
        internal IWalkableSurfaceBaker First => m_Bakers.Count > 0 ? m_Bakers[0] : null;

        /// <summary>The baker of a surface, or null for a game's own that needs no baking.</summary>
        internal IWalkableSurfaceBaker Of(IWalkableSurface surface)
        {
            for (int i = 0; i < m_Bakers.Count; i++)
            {
                if (m_Bakers[i].Bakes(surface))
                {
                    return m_Bakers[i];
                }
            }

            return null;
        }

        internal void Save(GameObject[] prefabs)
        {
            for (int i = 0; i < m_Bakers.Count; i++)
            {
                m_Bakers[i].Save(prefabs);
            }
        }
    }
}
