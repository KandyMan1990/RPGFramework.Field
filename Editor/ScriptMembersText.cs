using System;
using System.Collections.Generic;
using System.Globalization;

namespace RPGFramework.Field.Editor
{
    /// <summary>The words an <see cref="ArgumentType.Members" /> is written with, beside the characters' names.</summary>
    internal static class ScriptMembersText
    {
        private const string PARTY    = "Party";
        private const string EVERYONE = "Everyone";
        private const string SLOT     = "Slot";

        /// <summary>Everything one can be written as: the words, a slot for each the party has, then the characters.</summary>
        internal static List<string> Choices(int partySize, IReadOnlyList<string> characters)
        {
            List<string> choices = new List<string>(2 + partySize + characters.Count) { PARTY, EVERYONE };

            for (int slot = 0; slot < partySize; slot++)
            {
                choices.Add(OfSlot(slot));
            }

            choices.AddRange(characters);

            return choices;
        }

        /// <summary>What a dropdown shows for one, a word saying who it means.</summary>
        internal static string Describe(string written)
        {
            if (written == PARTY)
            {
                return "Party: everyone in it now";
            }

            if (written == EVERYONE)
            {
                return "Everyone: all who have joined";
            }

            return written == OfSlot(0) ? $"{written}: the leader" : written;
        }

        /// <summary>The number for everyone in the party or everyone who has joined; false where neither is written.</summary>
        internal static bool TryParseWord(string written, out ulong who)
        {
            who = written == PARTY ? ScriptMembers.PARTY : ScriptMembers.EVERYONE;

            return written == PARTY || written == EVERYONE;
        }

        /// <summary>The slot written, whether the party has it or not; false where none is.</summary>
        internal static bool TryParseSlot(string written, out int slot)
        {
            slot = 0;

            return written.StartsWith(SLOT, StringComparison.Ordinal) &&
                   int.TryParse(written.Substring(SLOT.Length), NumberStyles.None, CultureInfo.InvariantCulture, out slot);
        }

        private static string OfSlot(int slot)
        {
            return $"{SLOT}{slot.ToString(CultureInfo.InvariantCulture)}";
        }
    }
}
