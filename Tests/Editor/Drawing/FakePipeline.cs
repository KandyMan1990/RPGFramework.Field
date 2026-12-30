using UnityEngine;

namespace RPGFramework.Field.Tests.Drawing
{
    /// <summary>A render pipeline's list of renderers under the name its asset keeps it by.</summary>
    internal sealed class FakePipeline : ScriptableObject
    {
        [SerializeField]
        private ScriptableObject[] m_RendererDataList;

        internal static FakePipeline Create(params ScriptableObject[] renderers)
        {
            FakePipeline pipeline = CreateInstance<FakePipeline>();

            pipeline.m_RendererDataList = renderers;

            return pipeline;
        }
    }
}
