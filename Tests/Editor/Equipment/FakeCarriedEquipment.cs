using System;
using RPGFramework.Core.Store;

namespace RPGFramework.Field.Tests.Equipment
{
    /// <summary>So many of every piece carried, and what was last added to them kept.</summary>
    internal sealed class FakeCarriedEquipment : IEquipmentInventoryStore
    {
        private readonly int m_Carried;

        internal ulong AddedPiece { get; private set; }

        internal int AddedCount { get; private set; }

        internal FakeCarriedEquipment(int carried)
        {
            m_Carried  = carried;
            AddedPiece = 0;
            AddedCount = 0;
        }

        int IEquipmentInventoryStore.SlotCount => throw new NotSupportedException();

        ulong IEquipmentInventoryStore.GetSlotItem(int slot) => throw new NotSupportedException();

        int IEquipmentInventoryStore.GetSlotCount(int slot) => throw new NotSupportedException();

        int IEquipmentInventoryStore.GetItemCount(ulong piece) => m_Carried;

        void IEquipmentInventoryStore.AddItem(ulong piece, int count)
        {
            AddedPiece = piece;
            AddedCount = count;
        }

        int IEquipmentInventoryStore.GetRoom(ulong piece) => throw new NotSupportedException();
    }
}
