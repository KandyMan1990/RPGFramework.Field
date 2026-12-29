using System;
using System.Collections.Generic;
using RPGFramework.Hashing;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Assets an author has several fields share: built once, in a bundle of their own, in place of a copy in each field's.
    /// The assets are kept as GUIDs, so listing them loads none.
    /// </summary>
    [Serializable]
    internal sealed class SharedBundle
    {
        public string       Name;
        public List<string> Assets;

        internal SharedBundle(string name, IEnumerable<string> assets)
        {
            Name   = name;
            Assets = new List<string>(assets);
        }

        internal ulong Hash => string.IsNullOrEmpty(Name) ? 0UL : Fnv1a64.Hash(Name);

        internal string FileName => FieldFile.SharedBundleName(Hash);
    }
}
