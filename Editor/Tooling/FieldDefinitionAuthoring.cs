using System;
using RPGFramework.Localisation.Editor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    [Serializable]
    internal sealed class FieldDefinitionAuthoring
    {
        public GameObject               Prefab;
        public LocalisationSheetAsset[] LocalisationSheets;
        public string                   LocationName;
        public string                   ExitTransition;
        public string                   EntryTransition;

        /// <summary>The shared bundles its own was last built to use, by their names' hashes, which export works out.</summary>
        [HideInInspector]
        public ulong[] SharedBundles;

        internal FieldDefinitionAuthoring()
        {
            Prefab             = null;
            LocalisationSheets = Array.Empty<LocalisationSheetAsset>();
            LocationName       = string.Empty;
            ExitTransition     = string.Empty;
            EntryTransition    = string.Empty;
            SharedBundles      = Array.Empty<ulong>();
        }
    }
}
