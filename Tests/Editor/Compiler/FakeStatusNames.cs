using System.Collections.Generic;
using RPGFramework.Core.Editor;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>Poison, which outlasts a battle, and Berserk, which ends with it, as a database's names.</summary>
    internal sealed class FakeStatusNames : IStatusNames
    {
        internal const string POISON  = "Poison";
        internal const string BERSERK = "Berserk";

        IReadOnlyList<string> IStatusNames.Names => new[] { BERSERK, POISON };

        IReadOnlyList<string> IStatusNames.Lasting => new[] { POISON };

        IReadOnlyList<string> IStatusNames.LastingWithoutIcon => new string[0];
    }
}
