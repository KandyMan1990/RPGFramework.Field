using RPGFramework.Field.Editor;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace RPGFramework.Field.Navigation.Editor
{
    /// <summary>
    /// A field's ground baked into memory and laid far from anything a scene open in the editor holds, as every NavMesh
    /// is in one world.
    /// </summary>
    internal sealed class BakedNavMesh : IBakedSurface
    {
        private static readonly Vector3 m_Away = new Vector3(10000f, 0f, 0f);

        private readonly NavMeshData         m_Data;
        private readonly NavMeshDataInstance m_Instance;
        private readonly NavMeshWalker       m_Walker;
        private readonly int                 m_AgentTypeId;
        private readonly Vector3             m_Centre;
        private readonly float               m_Reach;

        internal BakedNavMesh(NavMeshData data, NavMeshSurface surface)
        {
            Transform placed = surface.transform;
            Bounds    bounds = data.sourceBounds;

            m_Data        = data;
            m_Instance    = NavMesh.AddNavMeshData(data, placed.position + m_Away, placed.rotation);
            m_Walker      = new NavMeshWalker(surface.agentTypeID);
            m_AgentTypeId = surface.agentTypeID;
            m_Centre      = placed.position + m_Away + placed.rotation * bounds.center;
            m_Reach       = bounds.extents.magnitude + 1f;
        }

        /// <summary>Whether there is nowhere on it to stand.</summary>
        internal bool IsEmpty => !NavMesh.SamplePosition(m_Centre, out _, m_Reach, new NavMeshQueryFilter { agentTypeID = m_AgentTypeId, areaMask = NavMesh.AllAreas });

        public void Dispose()
        {
            m_Walker.Dispose();
            m_Instance.Remove();
            Object.DestroyImmediate(m_Data);
        }

        Vector3 IWalkableSurface.Walk(Vector3 from, Vector3 step)
        {
            return m_Walker.Walk(from + m_Away, step) - m_Away;
        }

        bool IWalkableSurface.TryFindNearest(Vector3 position, float reach, out Vector3 nearest)
        {
            bool found = m_Walker.TryFindNearest(position + m_Away, reach, out nearest);

            nearest -= m_Away;

            return found;
        }

        bool IWalkableSurface.IsClear(Vector3 from, Vector3 to)
        {
            return m_Walker.IsClear(from + m_Away, to + m_Away);
        }

        bool IWalkableSurface.TryFindWay(Vector3 from, Vector3 to, out Vector3 next)
        {
            bool found = m_Walker.TryFindWay(from + m_Away, to + m_Away, out next);

            next -= m_Away;

            return found;
        }
    }
}
