using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>SET_LEADER, whose character may be left empty for nobody.</summary>
    internal sealed class WhenALineMayNameNobody
    {
        [TestCase("SET_LEADER \"\"")]
        [TestCase("SET_LEADER")]
        public void ThenNobodyIsZero(string line)
        {
            byte[] compiled = FieldScriptCompiler.Compile(line);

            Assert.AreEqual(0UL, BitConverter.ToUInt64(compiled, sizeof(ushort)));
        }

        [Test]
        public void ThenACharacterThereIsNotIsRefused()
        {
            KeyNotFoundException refused = Assert.Throws<KeyNotFoundException>(() => FieldScriptCompiler.Compile("SET_LEADER NobodyOfThisName"));

            StringAssert.Contains("line 1: no character is named [NobodyOfThisName]", refused.Message);
        }
    }
}
