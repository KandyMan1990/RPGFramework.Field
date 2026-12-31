using System;
using RPGFramework.Core.Databases;
using RPGFramework.Core.Equipment;
using RPGFramework.Core.SaveData;

namespace RPGFramework.Field.Tests.Equipment
{
    /// <summary>So many of every piece worn, and what a script asked for kept.</summary>
    internal sealed class FakeEquipService : IEquipService
    {
        private readonly int m_Worn;

        internal ulong TakenPiece { get; private set; }

        internal int TakenCount { get; private set; }

        /// <summary>The record everything was last taken off; -1 for none.</summary>
        internal int Undressed { get; private set; }

        internal FakeEquipService(int worn)
        {
            m_Worn     = worn;
            TakenPiece = 0;
            TakenCount = 0;
            Undressed  = -1;
        }

        void IEquipService.TakeOffEverything(int record)
        {
            Undressed = record;
        }

        int IEquipService.CountWorn(ulong piece) => m_Worn;

        void IEquipService.TakeAway(ulong piece, int count)
        {
            TakenPiece = piece;
            TakenCount = count;
        }

        bool IEquipService.CanWear(IEquipmentDatabase equipment, int record, int slot, ulong piece) => throw new NotSupportedException();

        bool IEquipService.CanEquip(IEquipmentDatabase equipment, int record, int slot, ulong piece) => throw new NotSupportedException();

        bool IEquipService.Equip(IEquipmentDatabase equipment, int record, int slot, ulong piece) => throw new NotSupportedException();

        bool IEquipService.CanRemove(IEquipmentDatabase equipment, int record, int slot) => throw new NotSupportedException();

        bool IEquipService.Remove(IEquipmentDatabase equipment, int record, int slot) => throw new NotSupportedException();

        bool IEquipService.CanRemoveAll(IEquipmentDatabase equipment, int record) => throw new NotSupportedException();

        bool IEquipService.RemoveAll(IEquipmentDatabase equipment, int record) => throw new NotSupportedException();

        SavePreview IEquipService.Preview(int record, int slot, ulong piece) => throw new NotSupportedException();
    }
}
