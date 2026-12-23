using System;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Compiler
{
    internal sealed class WhenAMarkIsNotNamed
    {
        [TestCase("WAIT_FOR_DIALOGUE_MARK 0")]
        [TestCase("WAIT_FOR_DIALOGUE_MARK 0 \"\"")]
        public void ThenTheScriptIsRefusedSayingSo(string line)
        {
            Exception problem = Assert.Throws<Exception>(() => FieldScriptCompiler.Compile(line));

            StringAssert.Contains("needs a mark's name", problem.Message);
        }
    }
}
