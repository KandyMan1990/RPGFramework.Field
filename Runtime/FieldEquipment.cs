using System.Threading.Tasks;
using RPGFramework.Core.Databases;
using RPGFramework.Core.Equipment;
using RPGFramework.Core.Store;
using Unity.Mathematics;

namespace RPGFramework.Field
{
    /// <summary>Over Core's rules and stores, its inventory the party's.</summary>
    internal sealed class FieldEquipment : IFieldEquipment
    {
        private readonly IPartyStore              m_Party;
        private readonly IEquipmentInventoryStore m_Inventory;
        private readonly IEquipService            m_Equip;
        private readonly IEquipmentOptimiser      m_Optimiser;
        private readonly IEquipmentDatabaseLoader m_Loader;

        private int m_Optimising;

        internal FieldEquipment(IPartyStore              party,
                                IEquipmentInventoryStore inventory,
                                IEquipService            equip,
                                IEquipmentOptimiser      optimiser,
                                IEquipmentDatabaseLoader loader)
        {
            m_Party      = party;
            m_Inventory  = inventory;
            m_Equip      = equip;
            m_Optimiser  = optimiser;
            m_Loader     = loader;
            m_Optimising = 0;
        }

        bool IFieldEquipment.IsOptimising => m_Optimising > 0;

        void IFieldEquipment.Add(ulong piece, int count)
        {
            if (count < 0)
            {
                m_Equip.TakeAway(piece, -math.max(count, -int.MaxValue));
                return;
            }

            m_Inventory.AddItem(piece, count);
        }

        int IFieldEquipment.GetCount(ulong piece, bool worn)
        {
            int carried = m_Inventory.GetItemCount(piece);

            // As much as a script's variable holds.
            return worn ? math.min(carried + m_Equip.CountWorn(piece), ushort.MaxValue) : carried;
        }

        void IFieldEquipment.RemoveAll(ulong character)
        {
            int record = m_Party.FindRecord(character);

            if (record >= 0)
            {
                m_Equip.TakeOffEverything(record);
            }
        }

        async Task IFieldEquipment.OptimiseAsync(ulong character)
        {
            int record = m_Party.FindRecord(character);

            if (record < 0)
            {
                return;
            }

            m_Optimising++;

            try
            {
                using (IEquipmentDatabase equipment = await m_Loader.LoadAsync())
                {
                    m_Optimiser.Optimise(equipment, record);
                }
            }
            finally
            {
                m_Optimising--;
            }
        }
    }
}
