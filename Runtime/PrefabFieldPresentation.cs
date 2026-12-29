using System;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RPGFramework.Field
{
    internal sealed class PrefabFieldPresentation : IFieldPresentation
    {
        private readonly ISharedFieldBundles m_SharedBundles;

        private GameObject  m_Instance;
        private AssetBundle m_AssetBundle;

        public PrefabFieldPresentation(ISharedFieldBundles sharedBundles)
        {
            m_SharedBundles = sharedBundles;
        }

        async Task<GameObject> IFieldPresentation.LoadAsync(FieldDefinition asset)
        {
            // Before the field's own, whose prefab is put together from them.
            await m_SharedBundles.HoldAsync(asset.SharedBundles);

            AssetBundleCreateRequest bundleRequest = AssetBundle.LoadFromFileAsync(asset.BundlePath);
            await bundleRequest;

            // The prefab is all its bundle was built to hold.
            AssetBundleRequest prefabRequest = bundleRequest.assetBundle.LoadAllAssetsAsync<GameObject>();
            await prefabRequest;

            m_AssetBundle = bundleRequest.assetBundle;

            GameObject prefab = (GameObject)prefabRequest.allAssets[0];

            GameObject[] op = await Object.InstantiateAsync(prefab);
            m_Instance = op[0];

            return m_Instance;
        }

        async Task IFieldPresentation.Unload()
        {
            Object.Destroy(m_Instance);
            AssetBundleUnloadOperation op = m_AssetBundle.UnloadAsync(true);

            await op;
        }

        Task IFieldPresentation.UnloadShared()
        {
            return m_SharedBundles.HoldAsync(Array.Empty<ulong>());
        }
    }
}
