using RPGFramework.Core.Store;

namespace RPGFramework.Field
{
    /// <summary>
    /// Who an <see cref="ArgumentType.Members" /> means, as its eight bytes hold it: a character's name's hash, or one of a
    /// few small numbers, which no name's hash is.
    /// </summary>
    internal static class ScriptMembers
    {
        /// <summary>Everyone in the party now.</summary>
        internal const ulong PARTY = 1;

        /// <summary>Everyone who has joined, in the party or not.</summary>
        internal const ulong EVERYONE = 2;

        /// <summary>Whoever is in slot 0, the leader; each slot after it is the next number, up to a byte's worth.</summary>
        internal const ulong FIRST_SLOT = 0x100;

        private const ulong LAST_SLOT = FIRST_SLOT + byte.MaxValue;

        /// <summary>
        /// Puts the roster records meant in <paramref name="records" />, which holds as many as the roster has, and returns
        /// how many there are: none for an empty slot, or a character no record names.
        /// </summary>
        internal static int Find(IPartyStore party, ulong who, int[] records)
        {
            if (who == PARTY)
            {
                return FindParty(party, records);
            }

            if (who == EVERYONE)
            {
                return FindJoined(party, records);
            }

            bool isSlot = who >= FIRST_SLOT && who <= LAST_SLOT;
            int  record = isSlot ? party.GetRecordInLine(party.ActiveParty, (int)(who - FIRST_SLOT)) : party.FindRecord(who);

            if (record < 0)
            {
                return 0;
            }

            records[0] = record;

            return 1;
        }

        private static int FindParty(IPartyStore party, int[] records)
        {
            int count = 0;

            for (int slot = 0; slot < party.PartySize; slot++)
            {
                int record = party.GetRecordInSlot(slot);

                if (record >= 0)
                {
                    records[count] = record;
                    count++;
                }
            }

            return count;
        }

        private static int FindJoined(IPartyStore party, int[] records)
        {
            int count = 0;

            for (int record = 0; record < party.RosterSize; record++)
            {
                if (party.HasJoined(record))
                {
                    records[count] = record;
                    count++;
                }
            }

            return count;
        }
    }
}
