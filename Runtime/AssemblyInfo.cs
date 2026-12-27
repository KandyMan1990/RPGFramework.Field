using System.Runtime.CompilerServices;

// The editor builds, validates and migrates the entity records, which the game never needs to see.
[assembly: InternalsVisibleTo("RPGFramework.Field.Editor")]
[assembly: InternalsVisibleTo("RPGFramework.Field.Tests")]
[assembly: InternalsVisibleTo("RPGFramework.Field.Navigation.Tests")]