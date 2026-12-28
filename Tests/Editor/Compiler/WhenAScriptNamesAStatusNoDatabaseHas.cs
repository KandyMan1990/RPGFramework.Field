using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>SET_CHARACTER_STATUS with a status there is not, or with none.</summary>
    internal sealed class WhenAScriptNamesAStatusNoDatabaseHas
    {
        [Test]
        public void ThenItIsRefused()
        {
            KeyNotFoundException refused = Assert.Throws<KeyNotFoundException>(() => StatusScripts.Compile("SET_CHARACTER_STATUS", "Poisen true"));

            StringAssert.Contains("line 1: no status is named [Poisen]", refused.Message);
        }

        [Test]
        public void ThenALineWithoutOneIsRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => StatusScripts.Compile("SET_CHARACTER_STATUS", string.Empty));

            StringAssert.Contains("line 1: SET_CHARACTER_STATUS is missing its status", refused.Message);
        }
    }
}
