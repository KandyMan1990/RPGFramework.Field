using System.Threading.Tasks;
using RPGFramework.Core.Equipment;

namespace RPGFramework.Field
{
    /// <summary>What a field's scripts do with equipment. Whoever has no roster record has nothing to change.</summary>
    internal interface IFieldEquipment
    {
        /// <summary>Whether anyone is still being dressed, as the equipment database is loaded for it.</summary>
        bool IsOptimising { get; }

        /// <summary>
        /// Gives the party some of a piece to carry, or with a negative count takes some away, those carried and then those
        /// worn by everyone who has joined.
        /// </summary>
        void Add(ulong piece, int count);

        /// <summary>How many of a piece the party carries, with those worn by everyone who has joined where asked.</summary>
        int GetCount(ulong piece, bool worn);

        /// <summary>Takes off everything a character wears, joined or not.</summary>
        void RemoveAll(ulong character);

        /// <summary>
        /// Dresses a character in what the game's <see cref="IEquipmentOptimiser" /> thinks best, over the equipment
        /// database, loaded for it and let go.
        /// </summary>
        Task OptimiseAsync(ulong character);
    }
}
