using System.Collections.Generic;

namespace RPGFramework.Field
{
    /// <summary>Every field the game has, as export wrote them to their file.</summary>
    internal interface IFieldDatabase
    {
        /// <summary>Every field, in the Field Designer's order.</summary>
        IReadOnlyList<FieldDefinition> Fields { get; }

        /// <summary>The field with this name hash: its bundle, its location name and the sheets it loads.</summary>
        FieldDefinition Get(ulong fieldNameHash);
    }
}
