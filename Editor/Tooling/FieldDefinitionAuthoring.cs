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

        internal FieldDefinitionAuthoring()
        {
            Prefab             = null;
            LocalisationSheets = Array.Empty<LocalisationSheetAsset>();
            LocationName       = string.Empty;
            ExitTransition     = string.Empty;
            EntryTransition    = string.Empty;
        }
    }
}
