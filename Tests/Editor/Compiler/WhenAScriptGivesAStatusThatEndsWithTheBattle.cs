using System;
using NUnit.Framework;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>SET_CHARACTER_STATUS with Berserk, which the database says ends with the battle.</summary>
    internal sealed class WhenAScriptGivesAStatusThatEndsWithTheBattle
    {
        [Test]
        public void ThenItIsRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => StatusScripts.Compile("SET_CHARACTER_STATUS", "Berserk true"));

            StringAssert.Contains("line 1: Berserk ends with the battle", refused.Message);
        }
    }
}
