#if ENABLE_RPG_FRAMEWORK_DEBUG
using System.Collections.Generic;
using System.Threading.Tasks;
using RPGFramework.Core.StreamingAssets;
using RPGFramework.Field.SharedTypes;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>Reads every field's name from its prefab, as the file listing the fields holds only its hash.</summary>
    public sealed class DebugFieldNameLoader : IDebugFieldNameLoader
    {
        private readonly IFieldDatabaseLoader m_DatabaseLoader;

        internal DebugFieldNameLoader(IStreamingAssetLoader streamingAssets)
        {
            m_DatabaseLoader = new FieldDatabaseLoader(streamingAssets);
        }

        async Task<IReadOnlyList<string>> IDebugFieldNameLoader.LoadAsync()
        {
            IFieldDatabase                 database = await m_DatabaseLoader.LoadAsync();
            IReadOnlyList<FieldDefinition> fields   = database.Fields;
            string[]                       names    = new string[fields.Count];

            for (int i = 0; i < names.Length; i++)
            {
                names[i] = await ReadNameAsync(fields[i].BundlePath);
            }

            return names;
        }

        private static async Task<string> ReadNameAsync(string bundlePath)
        {
            AssetBundleCreateRequest bundleRequest = AssetBundle.LoadFromFileAsync(bundlePath);

            await bundleRequest;

            AssetBundle        bundle        = bundleRequest.assetBundle;
            AssetBundleRequest prefabRequest = bundle.LoadAllAssetsAsync<GameObject>();

            await prefabRequest;

            string name = prefabRequest.allAssets[0].name;

            await bundle.UnloadAsync(true);

            return name;
        }
    }
}
#endif
