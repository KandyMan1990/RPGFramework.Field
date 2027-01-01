using RPGFramework.Core.Store;

namespace RPGFramework.Field
{
    /// <summary>Whose turn a press of the switch gives: the next party by number with somebody to lead it, from the last back to the first.</summary>
    internal static class PartyTurn
    {
        /// <summary>The next party's number, the one being played where nobody else has one.</summary>
        internal static int Next(IPartyStore parties)
        {
            int active = parties.ActiveParty;

            for (int i = 1; i < parties.PartyCount; i++)
            {
                int party = (active + i) % parties.PartyCount;

                if (parties.GetRecordInSlot(party, 0) >= 0)
                {
                    return party;
                }
            }

            return active;
        }
    }
}
