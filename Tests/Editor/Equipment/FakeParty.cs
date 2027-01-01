using System;
using RPGFramework.Core.Store;

namespace RPGFramework.Field.Tests.Equipment
{
    /// <summary>A roster with one character in it, for what only looks for their record.</summary>
    internal sealed class FakeParty : IPartyStore
    {
        private readonly ulong m_Character;
        private readonly int   m_Record;

        internal FakeParty(ulong character, int record)
        {
            m_Character = character;
            m_Record    = record;
        }

        int IPartyStore.PartySize => throw new NotSupportedException();

        int IPartyStore.RosterSize => throw new NotSupportedException();

        int IPartyStore.GetRecordInSlot(int slot) => throw new NotSupportedException();

        ulong IPartyStore.GetCharacter(int record) => throw new NotSupportedException();

        bool IPartyStore.HasJoined(int record) => throw new NotSupportedException();

        bool IPartyStore.IsLocked(int record) => throw new NotSupportedException();

        int IPartyStore.FindRecord(ulong character) => character == m_Character ? m_Record : -1;

        int IPartyStore.FindSlot(ulong character) => throw new NotSupportedException();

        void IPartyStore.AddToParty(ulong character) => throw new NotSupportedException();

        void IPartyStore.RemoveFromParty(ulong character) => throw new NotSupportedException();

        void IPartyStore.SetParty(ulong[] characters) => throw new NotSupportedException();

        int IPartyStore.PartyCount => throw new NotSupportedException();

        int IPartyStore.ActiveParty => throw new NotSupportedException();

        bool IPartyStore.IsSwitchEnabled => throw new NotSupportedException();

        int IPartyStore.GetRecordInSlot(int party, int slot) => throw new NotSupportedException();

        int IPartyStore.GetRecordInLine(int party, int place) => throw new NotSupportedException();

        int IPartyStore.GetPartyOf(int record) => throw new NotSupportedException();

        void IPartyStore.SetParty(int party, ulong[] characters) => throw new NotSupportedException();

        void IPartyStore.PlayParty(int party) => throw new NotSupportedException();

        void IPartyStore.RejoinParties() => throw new NotSupportedException();

        void IPartyStore.SetRecordInSlot(int party, int slot, int record) => throw new NotSupportedException();

        void IPartyStore.SetJoined(ulong character, bool joined) => throw new NotSupportedException();

        void IPartyStore.SetLocked(ulong character, bool locked) => throw new NotSupportedException();

        void IPartyStore.SetLeader(ulong character) => throw new NotSupportedException();
    }
}
