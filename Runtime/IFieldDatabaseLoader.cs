using System.Threading.Tasks;

namespace RPGFramework.Field
{
    /// <summary>Reads the game's fields from their file in StreamingAssets, for whoever asked to hold.</summary>
    internal interface IFieldDatabaseLoader
    {
        /// <summary>The fields as their file holds them now.</summary>
        Task<IFieldDatabase> LoadAsync();
    }
}
