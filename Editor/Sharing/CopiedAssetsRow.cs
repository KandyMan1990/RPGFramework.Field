namespace RPGFramework.Field.Editor
{
    /// <summary>Assets copied into exactly the same bundles, so always in memory together and shared as one.</summary>
    internal sealed class CopiedAssetsRow
    {
        /// <summary>Their GUIDs, the largest first.</summary>
        internal string[] Assets { get; }

        /// <summary>How many fields' bundles hold a copy.</summary>
        internal int Fields { get; }

        /// <summary>The shared bundles holding a copy too, by name, as an asset in one needs it.</summary>
        internal string[] SharedBundles { get; }

        /// <summary>The bytes sharing them saves, before compression: every copy but one.</summary>
        internal long Saving { get; }

        internal CopiedAssetsRow(string[] assets, int fields, string[] sharedBundles, long saving)
        {
            Assets        = assets;
            Fields        = fields;
            SharedBundles = sharedBundles;
            Saving        = saving;
        }
    }
}
