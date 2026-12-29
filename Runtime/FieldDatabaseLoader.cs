using System.Threading.Tasks;
using RPGFramework.Core.StreamingAssets;
#if UNITY_EDITOR
using System.IO;
#endif

namespace RPGFramework.Field
{
    /// <summary>Reads the field file afresh for every caller, keeping nothing.</summary>
    internal sealed class FieldDatabaseLoader : IFieldDatabaseLoader
    {
        private readonly IStreamingAssetLoader m_StreamingAssets;

        internal FieldDatabaseLoader(IStreamingAssetLoader streamingAssets)
        {
            m_StreamingAssets = streamingAssets;
        }

        async Task<IFieldDatabase> IFieldDatabaseLoader.LoadAsync()
        {
            byte[] file = await m_StreamingAssets.LoadAsync(FieldFile.Location);

#if UNITY_EDITOR
            if (file == null)
            {
                throw new FileNotFoundException($"No field file at {FieldFile.Location}. Export the fields from the Game Data window's Fields tab");
            }
#endif

            return FieldFile.Read(file);
        }
    }
}
