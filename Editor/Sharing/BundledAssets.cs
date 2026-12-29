namespace RPGFramework.Field.Editor
{
    /// <summary>The assets, by GUID, that go into one field's bundle or one shared bundle.</summary>
    internal sealed class BundledAssets
    {
        /// <summary>The field's name, or the shared bundle's.</summary>
        internal string Name { get; }

        /// <summary>Every asset it needs, whichever bundle holds each.</summary>
        internal string[] Uses { get; }

        /// <summary>Those its own bundle holds: a field's are what it needs that no shared bundle gives it.</summary>
        internal string[] Holds { get; }

        internal BundledAssets(string name, string[] uses, string[] holds)
        {
            Name  = name;
            Uses  = uses;
            Holds = holds;
        }
    }
}
