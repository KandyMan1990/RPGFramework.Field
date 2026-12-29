using System;
using System.Collections.Generic;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>What some made-up fields' bundles hold, each asset called by its file's name.</summary>
    internal sealed class SharingFields
    {
        private readonly List<BundledAssets>      m_Fields;
        private readonly List<BundledAssets>      m_Shared;
        private readonly Dictionary<string, long> m_Sizes;

        internal SharingFields()
        {
            m_Fields = new List<BundledAssets>();
            m_Shared = new List<BundledAssets>();
            m_Sizes  = new Dictionary<string, long>();
        }

        internal CopiedAssets Copied => new CopiedAssets(m_Fields.ToArray(), m_Shared.ToArray(), m_Sizes);

        internal SharingFields Asset(string name, long size)
        {
            m_Sizes.Add(name, size);

            return this;
        }

        /// <summary>A field, holding a copy of everything it uses that no shared bundle added before it holds.</summary>
        internal SharingFields Field(string name, params string[] uses)
        {
            string[] holds = Array.FindAll(uses, asset => !m_Shared.Exists(bundle => Array.IndexOf(bundle.Holds, asset) >= 0));

            m_Fields.Add(new BundledAssets(name, uses, holds));

            return this;
        }

        internal SharingFields SharedBundle(string name, params string[] holds)
        {
            m_Shared.Add(new BundledAssets(name, holds, holds));

            return this;
        }

        internal static string NameOf(string asset) => asset;
    }
}
