using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using RPGFramework.Hashing;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>RUN_TUTORIAL written with the name of one of the project's tutorials.</summary>
    internal sealed class WhenATutorialIsNamed
    {
        private const int TUTORIAL = sizeof(ushort);

        [Test]
        public void ThenItIsItsNamesHash()
        {
            List<string> tutorials = TutorialNames.Gather();

            Assume.That(tutorials.Count > 0, "the project has no tutorial to name");

            byte[] compiled = FieldScriptCompiler.Compile($"RUN_TUTORIAL {FieldScriptLine.Quote(tutorials[0])}");

            Assert.AreEqual(Fnv1a64.Hash(tutorials[0]), BitConverter.ToUInt64(compiled, TUTORIAL));
        }
    }
}
