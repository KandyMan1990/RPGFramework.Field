using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>ADD_EQUIPMENT with a piece no equipment database has, or with none.</summary>
    internal sealed class WhenAScriptNamesNoPiece
    {
        [Test]
        public void ThenANameThereIsNotIsRefused()
        {
            KeyNotFoundException refused = Assert.Throws<KeyNotFoundException>(() => FieldScriptCompiler.Compile("ADD_EQUIPMENT \"No Such Sword\" 1"));

            StringAssert.Contains("line 1: no piece of equipment is named [No Such Sword]", refused.Message);
        }

        [Test]
        public void ThenALineWithNoNameIsRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => FieldScriptCompiler.Compile("ADD_EQUIPMENT"));

            StringAssert.Contains("line 1: ADD_EQUIPMENT is missing its piece of equipment", refused.Message);
        }
    }
}
