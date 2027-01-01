using System;
using System.Collections.Generic;
using RPGFramework.Core.Store;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>
    /// A roster of five and a party of three: the Hero leading, slot 1 empty, the Friend in slot 2, the Reserve joined but
    /// in no slot, the Traveller with a record but not joined, and a record no one wears. Each has 100 HP of 200 and no
    /// status until a test says otherwise.
    /// </summary>
    internal sealed class FakeRoster : IPartyStore, IHitPointStore, IStatusStore
    {
        internal const ulong HERO      = 0x1111_0000_0000;
        internal const ulong FRIEND    = 0x2222_0000_0000;
        internal const ulong RESERVE   = 0x3333_0000_0000;
        internal const ulong TRAVELLER = 0x4444_0000_0000;
        internal const ulong STRANGER  = 0x5555_0000_0000;

        internal const int HERO_RECORD      = 0;
        internal const int FRIEND_RECORD    = 1;
        internal const int RESERVE_RECORD   = 2;
        internal const int TRAVELLER_RECORD = 3;
        internal const int RECORDS          = 5;

        internal const int HP      = 100;
        internal const int MAXIMUM = 200;

        internal int[]            HitPoints { get; }
        internal HashSet<ulong>[] Statuses  { get; }

        /// <summary>The slot whoever leads is in.</summary>
        internal int LeadingSlot { get; set; }

        private readonly ulong[] m_Characters;
        private readonly bool[]  m_Joined;
        private readonly int[]   m_Slots;

        internal FakeRoster()
        {
            HitPoints   = new int[RECORDS];
            Statuses    = new HashSet<ulong>[RECORDS];
            LeadingSlot = 0;

            m_Characters = new[] { HERO, FRIEND, RESERVE, TRAVELLER, 0UL };
            m_Joined     = new[] { true, true, true, false, false };
            m_Slots      = new[] { HERO_RECORD, -1, FRIEND_RECORD };

            for (int i = 0; i < RECORDS; i++)
            {
                HitPoints[i] = HP;
                Statuses[i]  = new HashSet<ulong>();
            }
        }

        int IPartyStore.PartySize => m_Slots.Length;

        int IPartyStore.RosterSize => RECORDS;

        int IPartyStore.GetRecordInSlot(int slot) => m_Slots[slot];

        ulong IPartyStore.GetCharacter(int record) => m_Characters[record];

        bool IPartyStore.HasJoined(int record) => m_Joined[record];

        bool IPartyStore.IsLocked(int record) => throw new NotSupportedException();

        int IPartyStore.FindRecord(ulong character) => Array.IndexOf(m_Characters, character);

        int IPartyStore.FindSlot(ulong character) => throw new NotSupportedException();

        void IPartyStore.AddToParty(ulong character) => throw new NotSupportedException();

        void IPartyStore.RemoveFromParty(ulong character) => throw new NotSupportedException();

        void IPartyStore.SetParty(ulong[] characters) => throw new NotSupportedException();

        int IPartyStore.PartyCount => throw new NotSupportedException();

        int IPartyStore.ActiveParty => 0;

        bool IPartyStore.IsSwitchEnabled => throw new NotSupportedException();

        int IPartyStore.GetRecordInSlot(int party, int slot) => throw new NotSupportedException();

        int IPartyStore.GetRecordInLine(int party, int place)
        {
            int slot = place == 0 ? LeadingSlot : place <= LeadingSlot ? place - 1 : place;

            return m_Slots[slot];
        }

        int IPartyStore.GetPartyOf(int record) => throw new NotSupportedException();

        void IPartyStore.SetParty(int party, ulong[] characters) => throw new NotSupportedException();

        void IPartyStore.PlayParty(int party) => throw new NotSupportedException();

        void IPartyStore.RejoinParties() => throw new NotSupportedException();

        void IPartyStore.SetRecordInSlot(int party, int slot, int record) => throw new NotSupportedException();

        void IPartyStore.SetJoined(ulong character, bool joined) => throw new NotSupportedException();

        void IPartyStore.SetLocked(ulong character, bool locked) => throw new NotSupportedException();

        void IPartyStore.SetLeader(ulong character) => throw new NotSupportedException();

        int IHitPointStore.GetHitPoints(int record) => HitPoints[record];

        int IHitPointStore.GetMaxHitPoints(int record) => MAXIMUM;

        void IHitPointStore.SetHitPoints(int record, int hitPoints) => HitPoints[record] = hitPoints;

        bool IStatusStore.HasStatus(int record, ulong status) => Statuses[record].Contains(status);

        bool IStatusStore.HasAnyStatus(int record) => Statuses[record].Count > 0;

        void IStatusStore.SetStatus(int record, ulong status, bool on)
        {
            if (on)
            {
                Statuses[record].Add(status);
                return;
            }

            Statuses[record].Remove(status);
        }

        void IStatusStore.ClearStatuses(int record) => Statuses[record].Clear();
    }
}
