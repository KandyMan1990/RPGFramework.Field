using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>RUN_TUTORIAL with a name no tutorial has, or with none.</summary>
    internal sealed class WhenAScriptNamesNoTutorial
    {
        [Test]
        public void ThenANameThereIsNotIsRefused()
        {
            KeyNotFoundException refused = Assert.Throws<KeyNotFoundException>(() => FieldScriptCompiler.Compile("RUN_TUTORIAL \"No Such Tutorial\""));

            StringAssert.Contains("line 1: no tutorial is named [No Such Tutorial]", refused.Message);
        }

        [Test]
        public void ThenALineWithNoNameIsRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => FieldScriptCompiler.Compile("RUN_TUTORIAL"));

            StringAssert.Contains("line 1: RUN_TUTORIAL is missing its tutorial", refused.Message);
        }
    }
}
