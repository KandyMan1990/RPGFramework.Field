using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Scripting;

namespace RPGFramework.Field.Navigation
{
    /// <summary>
    /// Holds a 3D field's characters to the surface the NavMesh Surface beside it bakes: they follow its slopes and slide
    /// along its edges. The field's floor and walls go under this object, and anything that moves or opens outside it.
    /// </summary>
    [Preserve]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshSurface))]
    internal sealed class NavMeshWalkableSurface : MonoBehaviour, IWalkableSurface
    {
        private NavMeshWalker m_Walker;

        private void Awake()
        {
            FieldBlocker[] blockers = GetComponentInParent<FieldEntities>(true).GetComponentsInChildren<FieldBlocker>(true);

            for (int i = 0; i < blockers.Length; i++)
            {
                BlockerCarving.AddTo(blockers[i]);
            }
        }

        private void OnEnable()
        {
            m_Walker = new NavMeshWalker(GetComponent<NavMeshSurface>().agentTypeID);
        }

        private void OnDisable()
        {
            m_Walker.Dispose();
        }

        Vector3 IWalkableSurface.Walk(Vector3 from, Vector3 step)
        {
            return m_Walker.Walk(from, step);
        }

        bool IWalkableSurface.TryFindNearest(Vector3 position, float reach, out Vector3 nearest)
        {
            return m_Walker.TryFindNearest(position, reach, out nearest);
        }

        bool IWalkableSurface.IsClear(Vector3 from, Vector3 to)
        {
            return m_Walker.IsClear(from, to);
        }

        bool IWalkableSurface.TryFindWay(Vector3 from, Vector3 to, out Vector3 next)
        {
            return m_Walker.TryFindWay(from, to, out next);
        }
    }
}
