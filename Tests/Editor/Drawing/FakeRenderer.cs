using UnityEngine;

namespace RPGFramework.Field.Tests.Drawing
{
    /// <summary>A 2D renderer's setting under the names its asset keeps it by, as this assembly has no render pipeline.</summary>
    internal sealed class FakeRenderer : ScriptableObject
    {
        [SerializeField]
        private int m_TransparencySortMode;

        [SerializeField]
        private Vector3 m_TransparencySortAxis;

        internal TransparencySortMode Mode => (TransparencySortMode)m_TransparencySortMode;
        internal Vector3              Axis => m_TransparencySortAxis;

        internal static FakeRenderer Create(TransparencySortMode mode, Vector3 axis)
        {
            FakeRenderer renderer = CreateInstance<FakeRenderer>();

            renderer.m_TransparencySortMode = (int)mode;
            renderer.m_TransparencySortAxis = axis;

            return renderer;
        }
    }
}
