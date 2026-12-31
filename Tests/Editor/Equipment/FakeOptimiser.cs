using RPGFramework.Core.Databases;
using RPGFramework.Core.Equipment;

namespace RPGFramework.Field.Tests.Equipment
{
    /// <summary>A game's own measure of best, keeping who it was last asked to dress and over what.</summary>
    internal sealed class FakeOptimiser : IEquipmentOptimiser
    {
        /// <summary>The record last dressed; -1 for none.</summary>
        internal int Dressed { get; private set; }

        internal IEquipmentDatabase Equipment { get; private set; }

        internal FakeOptimiser()
        {
            Dressed   = -1;
            Equipment = null;
        }

        bool IEquipmentOptimiser.Optimise(IEquipmentDatabase equipment, int record)
        {
            Dressed   = record;
            Equipment = equipment;

            return true;
        }
    }
}
