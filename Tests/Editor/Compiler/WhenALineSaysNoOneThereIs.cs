using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>REST with a character no database has, a slot the party does not have, a variable, or nobody.</summary>
    internal sealed class WhenALineSaysNoOneThereIs
    {
        [Test]
        public void ThenANameThereIsNotIsRefused()
        {
            KeyNotFoundException refused = Assert.Throws<KeyNotFoundException>(() => FieldScriptCompiler.Compile("REST \"No Such Knight\""));

            StringAssert.Contains("line 1: no character is named [No Such Knight]", refused.Message);
        }

        [Test]
        public void ThenASlotPastThePartyIsRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => FieldScriptCompiler.Compile("REST Slot99"));

            StringAssert.Contains("line 1: REST names [Slot99], but the map's Party has slots 0..", refused.Message);
        }

        [Test]
        public void ThenAVariableIsRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => FieldScriptCompiler.Compile("REST $Someone"));

            StringAssert.Contains("line 1: REST's who is always written, never a variable", refused.Message);
        }

        [Test]
        public void ThenALineWithNobodyIsRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => FieldScriptCompiler.Compile("REST"));

            StringAssert.Contains("line 1: REST is missing its who", refused.Message);
        }
    }
}
