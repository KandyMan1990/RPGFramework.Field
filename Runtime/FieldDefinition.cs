namespace RPGFramework.Field
{
    /// <summary>One field in the game's list of them, which <see cref="IFieldPresentation" /> loads.</summary>
    internal sealed class FieldDefinition
    {
        /// <summary>The hash of its name, which is its prefab's.</summary>
        internal ulong Field { get; }

        /// <summary>Where its bundle is.</summary>
        internal string BundlePath { get; }

        /// <summary>The bundles it shares with other fields, by their names' hashes, which are in memory before its own is loaded.</summary>
        internal ulong[] SharedBundles { get; }

        /// <summary>The sheets its text is in, by their names' hashes.</summary>
        internal ulong[] LocalisationSheets { get; }

        internal ulong LocationName { get; }

        /// <summary>The transition that covers the screen as the player leaves for another field; 0 for the default.</summary>
        internal ulong ExitTransition { get; }

        /// <summary>The transition that reveals this field as the player arrives from another; 0 for the default.</summary>
        internal ulong EntryTransition { get; }

        internal FieldDefinition(ulong   field,
                                 string  bundlePath,
                                 ulong[] sharedBundles,
                                 ulong[] localisationSheets,
                                 ulong   locationName,
                                 ulong   exitTransition,
                                 ulong   entryTransition)
        {
            Field              = field;
            BundlePath         = bundlePath;
            SharedBundles      = sharedBundles;
            LocalisationSheets = localisationSheets;
            LocationName       = locationName;
            ExitTransition     = exitTransition;
            EntryTransition    = entryTransition;
        }
    }
}
