using System;
using System.Collections.Generic;
using RPGFramework.Core.Editor;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>A codex's entries as a test gives them, each placed or left in no category.</summary>
    internal sealed class FakeCodexNames : ICodexNames
    {
        private readonly List<string>               m_Categories;
        private readonly List<string>               m_Entries;
        private readonly Dictionary<string, string> m_Places;

        internal FakeCodexNames()
        {
            m_Categories = new List<string>();
            m_Entries    = new List<string>();
            m_Places     = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        IReadOnlyList<string> ICodexNames.Categories => m_Categories;

        IReadOnlyList<string> ICodexNames.Entries => m_Entries;

        bool ICodexNames.TryGetPlace(string entry, out string place) => m_Places.TryGetValue(entry, out place);

        internal FakeCodexNames Category(string category)
        {
            m_Categories.Add(category);

            return this;
        }

        internal FakeCodexNames Placed(string entry, string place)
        {
            m_Entries.Add(entry);
            m_Places.Add(entry, place);

            return this;
        }

        internal FakeCodexNames Unplaced(string entry)
        {
            m_Entries.Add(entry);

            return this;
        }
    }
}
