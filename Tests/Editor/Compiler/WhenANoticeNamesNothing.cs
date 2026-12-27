using System;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using RPGFramework.Hashing;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>SHOW_NOTICE with its name left empty, as a line with no {Name} is written, and with one.</summary>
    internal sealed class WhenANoticeNamesNothing
    {
        private const int TEXT = sizeof(ushort);
        private const int NAME = TEXT + sizeof(ulong);

        [Test]
        public void ThenItsNameIsZero()
        {
            byte[] line = FieldScriptCompiler.Compile("SHOW_NOTICE Notices/Saved \"\" 0");

            Assert.AreEqual(Fnv1a64.Hash("Notices/Saved"), BitConverter.ToUInt64(line, TEXT));
            Assert.AreEqual(0UL, BitConverter.ToUInt64(line, NAME));
        }

        [Test]
        public void ThenOneThatNamesSomethingHasItsHash()
        {
            byte[] line = FieldScriptCompiler.Compile("SHOW_NOTICE Notices/Received Items/Potion 3");

            Assert.AreEqual(Fnv1a64.Hash("Items/Potion"), BitConverter.ToUInt64(line, NAME));
        }

        [Test]
        public void ThenOneWithNoTextIsRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => FieldScriptCompiler.Compile("SHOW_NOTICE \"\" Items/Potion 3"));

            StringAssert.Contains("line 1: SHOW_NOTICE has a blank localisation key", refused.Message);
        }
    }
}
