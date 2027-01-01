using System;
using RPGFramework.Core.Store;

namespace RPGFramework.Field.Tests.Parties
{
    /// <summary>Parties by who leads each, as a roster record or -1 for one with nobody in it, and which is being played.</summary>
    internal sealed class FakeParties : IPartyStore
    {
        private readonly int   m_Active;
        private readonly int[] m_Leaders;

        internal FakeParties(int active, params int[] leaders)
        {
            m_Active  = active;
            m_Leaders = leaders;
        }

        int IPartyStore.PartySize => throw new NotSupportedException();

        int IPartyStore.RosterSize => throw new NotSupportedException();

        int IPartyStore.PartyCount => m_Leaders.Length;

        int IPartyStore.ActiveParty => m_Active;

        bool IPartyStore.IsSwitchEnabled => throw new NotSupportedException();

        int IPartyStore.GetRecordInSlot(int slot) => throw new NotSupportedException();

        int IPartyStore.GetRecordInSlot(int party, int slot) => slot == 0 ? m_Leaders[party] : throw new NotSupportedException();

        int IPartyStore.GetRecordInLine(int party, int place) => throw new NotSupportedException();

        int IPartyStore.GetPartyOf(int record) => throw new NotSupportedException();

        ulong IPartyStore.GetCharacter(int record) => throw new NotSupportedException();

        bool IPartyStore.HasJoined(int record) => throw new NotSupportedException();

        bool IPartyStore.IsLocked(int record) => throw new NotSupportedException();

        int IPartyStore.FindRecord(ulong character) => throw new NotSupportedException();

        int IPartyStore.FindSlot(ulong character) => throw new NotSupportedException();

        void IPartyStore.AddToParty(ulong character) => throw new NotSupportedException();

        void IPartyStore.RemoveFromParty(ulong character) => throw new NotSupportedException();

        void IPartyStore.SetParty(ulong[] characters) => throw new NotSupportedException();

        void IPartyStore.SetParty(int party, ulong[] characters) => throw new NotSupportedException();

        void IPartyStore.PlayParty(int party) => throw new NotSupportedException();

        void IPartyStore.RejoinParties() => throw new NotSupportedException();

        void IPartyStore.SetRecordInSlot(int party, int slot, int record) => throw new NotSupportedException();

        void IPartyStore.SetJoined(ulong character, bool joined) => throw new NotSupportedException();

        void IPartyStore.SetLocked(ulong character, bool locked) => throw new NotSupportedException();

        void IPartyStore.SetLeader(ulong character) => throw new NotSupportedException();
    }
}
