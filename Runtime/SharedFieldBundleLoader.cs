using System.Threading.Tasks;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>Loads a bundle fields share from the fields' folder.</summary>
    internal interface ISharedFieldBundleLoader
    {
        Task<ILoadedSharedBundle> LoadAsync(ulong bundle);
    }

    /// <summary>A bundle fields share, loaded.</summary>
    internal interface ILoadedSharedBundle
    {
        /// <summary>Unloads it and everything loaded from it.</summary>
        Task UnloadAsync();
    }

    internal sealed class SharedFieldBundleLoader : ISharedFieldBundleLoader
    {
        async Task<ILoadedSharedBundle> ISharedFieldBundleLoader.LoadAsync(ulong bundle)
        {
            AssetBundleCreateRequest request = AssetBundle.LoadFromFileAsync(FieldFile.SharedBundlePath(bundle));

            await request;

            return new LoadedSharedBundle(request.assetBundle);
        }

        private sealed class LoadedSharedBundle : ILoadedSharedBundle
        {
            private readonly AssetBundle m_Bundle;

            internal LoadedSharedBundle(AssetBundle bundle)
            {
                m_Bundle = bundle;
            }

            async Task ILoadedSharedBundle.UnloadAsync()
            {
                await m_Bundle.UnloadAsync(true);
            }
        }
    }
}
