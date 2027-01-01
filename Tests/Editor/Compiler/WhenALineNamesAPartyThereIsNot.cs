using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>A line about a party by number, with one the map has no record for, too many in it, or a field there is not.</summary>
    internal sealed class WhenALineNamesAPartyThereIsNot
    {
        [TestCase("SWITCH_PARTY 99",                  "SWITCH_PARTY")]
        [TestCase("FORM_PARTY 99 Someone",            "FORM_PARTY")]
        [TestCase("PLACE_PARTY 99 \"No Such Field\" 0", "PLACE_PARTY")]
        public void ThenItIsRefused(string line, string opCode)
        {
            Exception refused = Assert.Throws<Exception>(() => FieldScriptCompiler.Compile(line));

            StringAssert.Contains($"line 1: {opCode} party [99] is outside the map's Parties, 0..", refused.Message);
        }

        [Test]
        public void ThenMoreThanAPartyHoldsAreRefused()
        {
            string characters = string.Join(" ", Enumerable.Range(0, 100).Select(number => $"Someone{number}"));

            Exception refused = Assert.Throws<Exception>(() => FieldScriptCompiler.Compile($"FORM_PARTY 0 {characters}"));

            StringAssert.Contains("line 1: FORM_PARTY names 100 characters, but the map's Party holds ", refused.Message);
        }

        [Test]
        public void ThenAPartyOfNobodyIsRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => FieldScriptCompiler.Compile("FORM_PARTY 0"));

            StringAssert.Contains("line 1: FORM_PARTY needs at least one character, the leader", refused.Message);
        }

        [Test]
        public void ThenAPlaceInNoFieldIsRefused()
        {
            KeyNotFoundException refused = Assert.Throws<KeyNotFoundException>(() => FieldScriptCompiler.Compile("PLACE_PARTY 0 \"No Such Field\" 0"));

            StringAssert.Contains("line 1: no field is named [No Such Field]", refused.Message);
        }
    }
}
