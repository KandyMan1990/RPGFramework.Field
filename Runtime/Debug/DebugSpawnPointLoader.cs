#if ENABLE_RPG_FRAMEWORK_DEBUG
using System.Collections.Generic;
using System.Threading.Tasks;
using RPGFramework.Core.StreamingAssets;
using RPGFramework.Field.SharedTypes;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>Reads a field's spawn points from its bundle, as entering the field reads its prefab.</summary>
    public sealed class DebugSpawnPointLoader : IDebugSpawnPointLoader
    {
        private readonly IFieldDatabaseLoader m_DatabaseLoader;

        internal DebugSpawnPointLoader(IStreamingAssetLoader streamingAssets)
        {
            m_DatabaseLoader = new FieldDatabaseLoader(streamingAssets);
        }

        async Task<IReadOnlyList<DebugSpawnPoint>> IDebugSpawnPointLoader.LoadAsync(ulong fieldNameHash)
        {
            IFieldDatabase           database      = await m_DatabaseLoader.LoadAsync();
            FieldDefinition          field         = database.Get(fieldNameHash);
            AssetBundleCreateRequest bundleRequest = AssetBundle.LoadFromFileAsync(field.BundlePath);

            await bundleRequest;

            AssetBundle        bundle        = bundleRequest.assetBundle;
            AssetBundleRequest prefabRequest = bundle.LoadAllAssetsAsync<GameObject>();

            await prefabRequest;

            SpawnPoint[]      found       = ((GameObject)prefabRequest.allAssets[0]).GetComponentsInChildren<SpawnPoint>(true);
            DebugSpawnPoint[] spawnPoints = new DebugSpawnPoint[found.Length];

            for (int i = 0; i < found.Length; i++)
            {
                spawnPoints[i] = new DebugSpawnPoint(found[i].Id, found[i].name);
            }

            await bundle.UnloadAsync(true);

            return spawnPoints;
        }
    }
}
#endif
